#!/usr/bin/env bash
set -euo pipefail
OUT="artifacts/android-smoke"; mkdir -p "$OUT"; RECORDING=0
finish_recording() {
  if [[ "$RECORDING" == "1" ]]; then
    adb shell 'kill -INT $(pidof screenrecord)' >/dev/null 2>&1 || true
    sleep 2; wait "$SCREENRECORD_HOST_PID" 2>/dev/null || true
    adb pull /sdcard/shouter-camera.mp4 "$OUT/camera-acceptance.mp4" >/dev/null 2>&1 || true
    RECORDING=0
  fi
}
on_exit() {
  local status=$?; finish_recording
  if [[ "$status" -ne 0 ]]; then
    adb logcat -d -v threadtime > "$OUT/logcat-failure.txt" 2>&1 || true
    adb shell dumpsys activity activities > "$OUT/activities-failure.txt" 2>&1 || true
    adb exec-out screencap -p > "$OUT/failure.png" 2>/dev/null || true
  fi
}
trap on_exit EXIT
check_screenshot() {
  python3 - "$1" <<'PY'
import sys
from PIL import Image, ImageStat
im=Image.open(sys.argv[1]).convert("RGB"); w,h=im.size
if w<640 or h<360: raise SystemExit(f"Screenshot too small: {w}x{h}")
p=list(im.getdata()); mag=sum(1 for r,g,b in p if r>190 and b>190 and g<105 and min(r,b)-g>100)/len(p)
std=sum(ImageStat.Stat(im).stddev)/3
print(f"SHOUTER_CAMERA_SCREENSHOT {w}x{h} magenta={mag:.4f} std={std:.2f}")
if mag>0.08 or std<9: raise SystemExit("Render screenshot failed visual gate.")
PY
}
capture() {
  local path="$1"
  for attempt in $(seq 1 10); do
    adb exec-out screencap -p > "$path"
    if check_screenshot "$path"; then echo "SHOUTER_CAMERA_SCREENSHOT_ACCEPTED=$path"; return 0; fi
    sleep 2
  done
  return 1
}
adb wait-for-device; adb shell wm size 1280x720; adb shell wm density 320
adb shell settings put secure immersive_mode_confirmations confirmed || true
adb install -r build/Shouter.apk; adb shell logcat -c
adb shell monkey -p com.shouter.exploration -c android.intent.category.LAUNCHER 1
sleep 18; PID="$(adb shell pidof -s com.shouter.exploration | tr -d '\r')"
test -n "$PID" || { echo "Development camera APK did not remain alive."; exit 1; }
adb shell dumpsys activity activities > "$OUT/development-activities.txt"
capture "$OUT/development-startup.png"
adb forward --remove tcp:47621 2>/dev/null || true; adb forward tcp:47621 tcp:47621
adb shell rm -f /sdcard/shouter-camera.mp4
adb shell screenrecord --bit-rate 5000000 --time-limit 180 /sdcard/shouter-camera.mp4 >/tmp/shouter-camera-screenrecord.log 2>&1 &
SCREENRECORD_HOST_PID=$!; RECORDING=1; sleep 2
python3 tools/mobile-agent/run_weapon_hand_acceptance.py
python3 tools/mobile-agent/run_camera_acceptance.py
python3 tools/mobile-agent/run_ragdoll_acceptance.py
python3 tools/mobile-agent/run_hud_settings_acceptance.py
finish_recording; test -s "$OUT/camera-acceptance.mp4"
capture "$OUT/development-camera-accepted.png"
adb logcat -d -v threadtime > "$OUT/development-logcat.txt"
for marker in SHOUTER_AUTOMATION_BRIDGE_READY SHOUTER_BODYCAM_LENS_DRIVER_READY SHOUTER_BODYCAM_CAMERA_READY SHOUTER_BODYCAM_REC_STOPPED; do
  grep -q "$marker" "$OUT/development-logcat.txt" || { echo "Missing marker $marker"; exit 1; }
done
if grep -Eq "FATAL EXCEPTION|Fatal signal|SIGSEGV|ANR in com\.shouter\.exploration" "$OUT/development-logcat.txt"; then exit 1; fi
echo "SHOUTER_ANDROID_CAMERA_AUTOMATION=PASSED"
adb shell am force-stop com.shouter.exploration; adb install -r build/Shouter-Release.apk
adb shell logcat -c; adb shell monkey -p com.shouter.exploration -c android.intent.category.LAUNCHER 1
sleep 18; PID="$(adb shell pidof -s com.shouter.exploration | tr -d '\r')"
test -n "$PID" || { echo "Clean ARM64 release APK did not remain alive."; exit 1; }
adb shell dumpsys activity activities > "$OUT/release-activities.txt"
capture "$OUT/release-camera-smoke.png"
adb logcat -d -v threadtime > "$OUT/release-logcat.txt"
for marker in SHOUTER_BODYCAM_LENS_DRIVER_READY SHOUTER_BODYCAM_CAMERA_READY; do
  grep -q "$marker" "$OUT/release-logcat.txt" || { echo "Missing release marker $marker"; exit 1; }
done
if grep -Eq "SHOUTER_AUTOMATION_BRIDGE_READY|FATAL EXCEPTION|Fatal signal|SIGSEGV|ANR in com\.shouter\.exploration" "$OUT/release-logcat.txt"; then exit 1; fi
echo "SHOUTER_ANDROID_RELEASE_CAMERA_SMOKE=PASSED"
