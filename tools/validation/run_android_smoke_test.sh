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
adb exec-out screencap -p > artifacts/android-smoke/startup-before-system-dialog.png

dismiss_pixel_launcher_anr() {
  local attempt=0
  while [ "$attempt" -lt 2 ]; do
    attempt=$((attempt + 1))
    adb shell uiautomator dump --compressed /sdcard/shouter-window.xml >/dev/null 2>&1 || true
    adb pull /sdcard/shouter-window.xml artifacts/android-smoke/window-hierarchy.xml >/dev/null 2>&1 || {
      echo "Unable to retrieve Android accessibility hierarchy; leaving the screenshot gate strict."
      return 0
    }

    local result
    result="$(python3 - artifacts/android-smoke/window-hierarchy.xml artifacts/android-smoke/activities.txt <<'PY'
import re
import sys
import xml.etree.ElementTree as ET

hierarchy_path, activities_path = sys.argv[1:3]
try:
    root = ET.parse(hierarchy_path).getroot()
except (OSError, ET.ParseError):
    print("NO_VALID_HIERARCHY")
    raise SystemExit(0)

values = [(node.get("text") or "").strip() for node in root.iter("node")]
if not any("pixel launcher isn't responding" in value.casefold() for value in values):
    print("NO_PIXEL_LAUNCHER_ANR")
    raise SystemExit(0)

try:
    with open(activities_path, encoding="utf-8", errors="replace") as stream:
        activities = stream.read()
except OSError:
    print("GAME_ACTIVITY_STATUS_UNKNOWN")
    raise SystemExit(0)

if not re.search(r"topResumedActivity=.*com\.shouter\.exploration|mResumedActivity=.*com\.shouter\.exploration", activities):
    print("GAME_NOT_TOP_RESUMED")
    raise SystemExit(0)

for node in root.iter("node"):
    label = ((node.get("text") or "") + " " + (node.get("content-desc") or "")).strip().casefold()
    if label == "wait" and node.get("bounds"):
        numbers = [int(value) for value in re.findall(r"-?\d+", node.get("bounds"))]
        if len(numbers) == 4:
            print(f"WAIT_BUTTON {((numbers[0]+numbers[2])//2)} {((numbers[1]+numbers[3])//2)}")
            raise SystemExit(0)

print("PIXEL_LAUNCHER_ANR_WAIT_BUTTON_NOT_FOUND")
PY
)"
    echo "SHOUTER_SYSTEM_DIALOG_CHECK attempt=$attempt result=$result"
    case "$result" in
      WAIT_BUTTON\ *)
        read -r _ tap_x tap_y <<< "$result"
        adb shell input tap "$tap_x" "$tap_y"
        sleep 5
        adb shell dumpsys activity activities > artifacts/android-smoke/activities-after-system-dialog.txt
        adb exec-out screencap -p > artifacts/android-smoke/startup.png
        ;;
      NO_PIXEL_LAUNCHER_ANR)
        adb exec-out screencap -p > artifacts/android-smoke/startup.png
        return 0
        ;;
      *)
        adb exec-out screencap -p > artifacts/android-smoke/startup.png
        return 0
        ;;
    esac
  done

  if grep -Fqi "Pixel Launcher isn't responding" artifacts/android-smoke/window-hierarchy.xml; then
    # The emulator's Pixel Launcher can remain ANR-blocked while Shouter is
    # already the resumed foreground activity. Dismiss the unrelated launcher
    # process only after proving the game owns the foreground task.
    local foreground_file="artifacts/android-smoke/activities-after-system-dialog.txt"
    [ -s "$foreground_file" ] || foreground_file="artifacts/android-smoke/activities.txt"
    grep -Eq "topResumedActivity=.*com\\.shouter\\.exploration|mResumedActivity=.*com\\.shouter\\.exploration" "$foreground_file" || {
      echo "Pixel Launcher ANR remains and Shouter is not the resumed foreground activity."
      return 1
    }

    echo "SHOUTER_SYSTEM_DIALOG_CHECK result=FORCE_STOP_UNRESPONSIVE_PIXEL_LAUNCHER"
    adb shell am force-stop com.google.android.apps.nexuslauncher || true
    sleep 3
    adb shell dumpsys activity activities > artifacts/android-smoke/activities-after-launcher-stop.txt
    adb shell uiautomator dump --compressed /sdcard/shouter-window.xml >/dev/null 2>&1 || true
    adb pull /sdcard/shouter-window.xml artifacts/android-smoke/window-hierarchy-after-launcher-stop.xml >/dev/null 2>&1 || true

    if grep -Fqi "Pixel Launcher isn't responding" artifacts/android-smoke/window-hierarchy-after-launcher-stop.xml; then
      echo "Pixel Launcher ANR dialog survived the targeted force-stop."
      return 1
    fi
    grep -Eq "topResumedActivity=.*com\\.shouter\\.exploration|mResumedActivity=.*com\\.shouter\\.exploration" artifacts/android-smoke/activities-after-launcher-stop.txt || {
      echo "Shouter lost foreground focus after clearing the unrelated Pixel Launcher ANR."
      return 1
    }
    adb exec-out screencap -p > artifacts/android-smoke/startup.png
  fi
  return 0
}

dismiss_pixel_launcher_anr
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
    raise SystemExit("A bright system/UI overlay remains after targeted dialog handling; gameplay input cannot be accepted.")
print("SHOUTER_SCREENSHOT_VALID")
PY
}

capture_valid_screenshot() {
  local path="$1"
  local attempts="${2:-8}"
  local delay="${3:-2}"
  local attempt
  for ((attempt = 1; attempt <= attempts; attempt++)); do
    adb exec-out screencap -p > "$path"
    if check_screenshot "$path"; then
      echo "SHOUTER_SCREENSHOT_CAPTURE_ACCEPTED path=$path attempt=$attempt"
      return 0
    fi
    echo "SHOUTER_SCREENSHOT_RETRY path=$path attempt=$attempt/$attempts"
    sleep "$delay"
  done
  echo "SHOUTER_SCREENSHOT_CAPTURE_FAILED path=$path attempts=$attempts"
  return 1
}

if ! capture_valid_screenshot artifacts/android-smoke/startup.png 10 2; then
  if [[ "${SHOUTER_AUTOMATION:-0}" == "1" ]]; then
    # Keep the acceptance gate strict: run the bridge only to diagnose whether
    # the scene is merely late to render. The post-gameplay capture must pass.
    echo "SHOUTER_INITIAL_RENDER_NOT_READY; automation will continue, post-gameplay image remains mandatory."
  else
    exit 1
  fi
fi
activity_file="artifacts/android-smoke/activities.txt"
if [ -f artifacts/android-smoke/activities-after-system-dialog.txt ]; then
  activity_file="artifacts/android-smoke/activities-after-system-dialog.txt"
fi
grep -Eq "topResumedActivity=.*com\.shouter\.exploration|mResumedActivity=.*com\.shouter\.exploration" "$activity_file" || {
  echo "Shouter is not the top resumed Android activity after startup overlay handling."
  exit 1
}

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

capture_valid_screenshot artifacts/android-smoke/post-combat.png 10 2

# Open the mobile HUD layout editor, inspect it, and verify direct finger dragging.
adb shell input tap 1185 50
sleep 1
capture_valid_screenshot artifacts/android-smoke/hud-layout-editor.png 8 2
adb shell input swipe 1120 507 1060 447 450
sleep 1
capture_valid_screenshot artifacts/android-smoke/hud-layout-editor-dragged.png 8 2
python3 - artifacts/android-smoke/post-combat.png artifacts/android-smoke/hud-layout-editor.png artifacts/android-smoke/hud-layout-editor-dragged.png <<'PY'
import sys
from PIL import Image, ImageChops, ImageStat
base, opened, dragged = [Image.open(path).convert("RGB") for path in sys.argv[1:]]
open_diff = sum(ImageStat.Stat(ImageChops.difference(base, opened)).mean) / 3.0
drag_diff = sum(ImageStat.Stat(ImageChops.difference(opened, dragged)).mean) / 3.0
print(f"SHOUTER_HUD_EDITOR_IMAGE_DIFF open={open_diff:.2f} drag={drag_diff:.2f}")
if open_diff < 1.0:
    raise SystemExit("HUD layout editor did not visibly open after its touch button was pressed.")
if drag_diff < 0.15:
    raise SystemExit("HUD layout editor did not visibly respond to the drag gesture.")
print("SHOUTER_HUD_LAYOUT_EDITOR_SMOKE=PASSED")
PY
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
