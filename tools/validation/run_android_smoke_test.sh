#!/usr/bin/env bash
set -euo pipefail

mkdir -p artifacts/android-smoke
VIDEO_RECORDING=0
finish_gameplay_recording() {
  if [[ "$VIDEO_RECORDING" == "1" ]]; then
    adb shell 'kill -INT $(pidof screenrecord)' >/dev/null 2>&1 || true
    sleep 2
    wait "$SCREENRECORD_HOST_PID" 2>/dev/null || true
    adb pull /sdcard/shouter-gameplay.mp4 artifacts/android-smoke/gameplay.mp4 >/dev/null 2>&1 || true
    VIDEO_RECORDING=0
  fi
}
capture_failure_diagnostics() {
  local status=$?
  finish_gameplay_recording
  if [ "$status" -ne 0 ]; then
    adb logcat -d -v threadtime > artifacts/android-smoke/logcat-failure.txt 2>&1 || true
    adb shell dumpsys activity activities > artifacts/android-smoke/activities-failure.txt 2>&1 || true
    adb forward --list > artifacts/android-smoke/adb-forwards.txt 2>&1 || true
    adb shell pidof -s com.shouter.exploration > artifacts/android-smoke/game-pid.txt 2>&1 || true
  fi
}
trap capture_failure_diagnostics EXIT
adb wait-for-device
adb shell wm size 1280x720
adb shell wm density 320
adb install -r build/Shouter.apk
adb shell logcat -c
# Mark Android's immersive-mode confirmation as acknowledged before launch.
# This is more reliable than tapping a guessed coordinate on the system dialog.
adb shell settings put secure immersive_mode_confirmations confirmed || true
adb shell monkey -p com.shouter.exploration -c android.intent.category.LAUNCHER 1
sleep 21

PID="$(adb shell pidof -s com.shouter.exploration | tr -d '\r')"
if [ -z "$PID" ]; then
  adb logcat -d -v time > artifacts/android-smoke/logcat-startup-failure.txt
  echo "Shouter process did not remain alive after launch."
  exit 1
fi

adb shell dumpsys activity activities > artifacts/android-smoke/activities.txt
adb exec-out screencap -p > artifacts/android-smoke/startup.png
check_screenshot() {
  python3 - "$1" <<'PY'
import sys
from PIL import Image, ImageStat
image = Image.open(sys.argv[1]).convert("RGB")
width, height = image.size
if width < 640 or height < 360:
    raise SystemExit(f"Screenshot resolution is unexpectedly small: {width}x{height}")
pixels = list(image.getdata())
magenta = sum(1 for r, g, b in pixels if r > 190 and b > 190 and g < 105 and min(r, b) - g > 100)
ratio = magenta / len(pixels)
deviation = sum(ImageStat.Stat(image).stddev) / 3.0
region = image.crop((int(width * 0.15), 0, int(width * 0.85), int(height * 0.5)))
bright_overlay = sum(1 for r, g, b in region.getdata() if min(r, g, b) > 220) / (region.width * region.height)
print(f"SHOUTER_SCREENSHOT width={width} height={height} magenta_ratio={ratio:.4f} channel_stddev={deviation:.2f} bright_overlay={bright_overlay:.4f}")
if ratio > 0.08:
    raise SystemExit("Android render contains a large magenta region; likely shader/pipeline failure.")
if deviation < 9.0:
    raise SystemExit("Android render is nearly uniform; scene may not have rendered.")
if bright_overlay > 0.20:
    raise SystemExit("Android immersive-mode onboarding overlay is still visible; gameplay input would be blocked.")
print("SHOUTER_SCREENSHOT_VALID")
PY
}
check_screenshot artifacts/android-smoke/startup.png

if [[ "${SHOUTER_AUTOMATION:-0}" == "1" ]]; then
  echo "SHOUTER_AUTOMATION_MODE=BRIDGE"
  adb forward --remove tcp:47621 2>/dev/null || true
  adb forward tcp:47621 tcp:47621
  adb forward --list | tee artifacts/android-smoke/adb-forwards-before-test.txt
  adb logcat -d -v threadtime | grep -E "SHOUTER_AUTOMATION_BRIDGE|AndroidRuntime|FATAL EXCEPTION" > artifacts/android-smoke/bridge-startup-log.txt || true
  adb shell rm -f /sdcard/shouter-gameplay.mp4
  adb shell screenrecord --bit-rate 4000000 --time-limit 120 /sdcard/shouter-gameplay.mp4 >/tmp/shouter-screenrecord.log 2>&1 &
  SCREENRECORD_HOST_PID=$!
  VIDEO_RECORDING=1
  sleep 2
  python3 tools/mobile-agent/run_combat_bridge_test.py
  finish_gameplay_recording
  test -s artifacts/android-smoke/gameplay.mp4 || {
    echo "Android gameplay video recording was not produced."
    cat /tmp/shouter-screenrecord.log || true
    exit 1
  }
  echo "SHOUTER_GAMEPLAY_VIDEO_CAPTURED bytes=$(stat -c%s artifacts/android-smoke/gameplay.mp4)"
else
  # Legacy touch-only smoke path remains available for ordinary build workflows.
  sleep 7
  adb shell input swipe 2187 927 2188 927 1500
  sleep 1
  adb shell input tap 2220 859
  sleep 3
  adb shell input swipe 153 927 153 827 700
  adb shell input swipe 1200 540 1260 540 500
  sleep 1
fi

adb exec-out screencap -p > artifacts/android-smoke/post-combat.png
check_screenshot artifacts/android-smoke/post-combat.png
adb logcat -d -v time > artifacts/android-smoke/logcat.txt

if [[ "${SHOUTER_AUTOMATION:-0}" == "1" ]]; then
  grep -q "SHOUTER_AUTOMATION_BRIDGE_READY" artifacts/android-smoke/logcat.txt || {
    echo "Unity gameplay automation bridge did not start."
    exit 1
  }
  if [ -s Assets/M4_Carbine/M4_Carbine.fbx ]; then
    for marker in SHOUTER_USER_M4_CARBINE_VIEWMODEL_READY SHOUTER_M4_RELOAD_ANIMATION_COMPLETE; do
      grep -q "$marker" artifacts/android-smoke/logcat.txt || {
        echo "Custom M4 runtime validation marker is missing: $marker"
        exit 1
      }
    done
    echo "SHOUTER_USER_M4_CARBINE_RUNTIME_VALIDATED"
  fi
else
  for marker in SHOUTER_HOSTILE_ENGAGED SHOUTER_HOSTILE_FIRE SHOUTER_PLAYER_DAMAGED SHOUTER_TARGET_HIT SHOUTER_TARGET_NEUTRALIZED SHOUTER_RELOAD_COMPLETE; do
    if ! grep -q "$marker" artifacts/android-smoke/logcat.txt; then
      echo "Missing runtime combat marker: $marker"
      exit 1
    fi
  done
fi

if grep -Eq "FATAL EXCEPTION|Fatal signal|SIGSEGV|ANR in com\.shouter\.exploration" artifacts/android-smoke/logcat.txt; then
  echo "Android runtime crash detected; inspect logcat artifact."
  exit 1
fi

PID="$(adb shell pidof -s com.shouter.exploration | tr -d '\r')"
if [ -z "$PID" ]; then
  echo "Shouter exited during the combat smoke test."
  exit 1
fi

echo "SHOUTER_ANDROID_EMULATOR_COMBAT_SMOKE_TEST=PASSED"
