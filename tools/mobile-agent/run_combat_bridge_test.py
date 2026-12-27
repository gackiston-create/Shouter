#!/usr/bin/env python3
"""Host-side gameplay acceptance test for the development-only Unity TCP bridge."""
import json
import math
import socket
import sys
import time

HOST = "127.0.0.1"
PORT = 47621


def command(sock, **payload):
    sock.sendall((json.dumps(payload, separators=(",", ":")) + "\n").encode())
    data = bytearray()
    while not data.endswith(b"\n"):
        chunk = sock.recv(4096)
        if not chunk:
            raise RuntimeError("Unity automation bridge closed the connection")
        data.extend(chunk)
    result = json.loads(data.decode())
    if result.get("ok") is False:
        raise RuntimeError(result.get("error", "bridge command failed"))
    return result


def connect_bridge(timeout=25):
    deadline = time.monotonic() + timeout
    last_error = None
    while time.monotonic() < deadline:
        try:
            sock = socket.create_connection((HOST, PORT), timeout=3)
            sock.settimeout(8)
            return sock
        except (OSError, TimeoutError) as exc:
            last_error = exc
            time.sleep(0.5)
    raise RuntimeError(f"Unity automation bridge did not accept a connection within {timeout}s: {last_error}")


def distance(a, b):
    return math.sqrt(sum((a[k] - b[k]) ** 2 for k in ("playerX", "playerY", "playerZ")))


def angle_delta(a, b):
    return abs((a - b + 180.0) % 360.0 - 180.0)


def wait_for_state(sock, predicate, timeout=5.0, interval=0.05):
    deadline = time.monotonic() + timeout
    last_state = None
    while time.monotonic() < deadline:
        last_state = command(sock, cmd="state")
        if predicate(last_state):
            return last_state
        time.sleep(interval)
    raise RuntimeError(f"Timed out waiting for bridge state; last state: {last_state}")


def main():
    try:
        with connect_bridge() as sock:
            print("SHOUTER_BRIDGE_SOCKET_CONNECTED", flush=True)
            initial = command(sock, cmd="state")
            if not initial.get("ready"):
                raise RuntimeError(f"Unity bridge is not ready: {initial}")
            if initial["health"] <= 0 or initial["magazine"] <= 0:
                raise RuntimeError(f"Player or weapon is not combat-ready: {initial}")
            print("SHOUTER_BRIDGE_INITIAL=" + json.dumps(initial, sort_keys=True))

            # HUD layout and six-finger input are accepted before camera-system gates.
            # Six simultaneous virtual fingers: move, fire-drag, ADS, reload, left lean, right lean.
            width, height = initial["screenWidth"], initial["screenHeight"]
            def point(ref_x, ref_y):
                # Touchscreen coordinates are bottom-left-origin; HUD anchors use top-left normalization.
                return (width * ref_x / 2400.0, height * ref_y / 1080.0)
            controls = [
                point(300, 300),   # Move joystick
                point(2100, 320),  # Fire + drag-to-look
                point(2250, 560),  # ADS
                point(1880, 170),  # Reload
                point(420, 720),   # Lean left
                point(580, 720),   # Lean right
            ]
            magazine_before_reload = initial["magazine"]
            command(sock, cmd="fire")
            spent_round = wait_for_state(sock, lambda state:
                state.get("magazine", magazine_before_reload) < magazine_before_reload, timeout=5.0)
            reload_start_magazine = spent_round["magazine"]
            before_six = command(sock, cmd="state")
            for slot, (x, y) in enumerate(controls):
                command(sock, cmd="touch", phase="Began", slot=slot, touchId=201 + slot, x=x, y=y)
            wait_for_state(sock, lambda state:
                state.get("touchOwners", 0) == 6 and
                state.get("activeMoveTouches", 0) == 1 and
                state.get("activeJoystickTouches", 0) == 1 and
                state.get("activeFireTouches", 0) == 1 and
                state.get("activeReloadTouches", 0) == 1 and
                state.get("activeAdsTouches", 0) == 1 and
                state.get("activeLeanLeftTouches", 0) == 1 and
                state.get("activeLeanRightTouches", 0) == 1)
            move_x, move_y = controls[0]
            fire_x, fire_y = controls[1]
            command(sock, cmd="touch", phase="Moved", slot=0, touchId=201, x=move_x, y=move_y + 70, dx=0, dy=70)
            command(sock, cmd="touch", phase="Moved", slot=1, touchId=202, x=fire_x + 18, y=fire_y, dx=18, dy=0)
            six = wait_for_state(sock, lambda state:
                state.get("touchOwners", 0) == 6 and
                state.get("activeMoveTouches", 0) == 1 and
                state.get("activeReloadTouches", 0) == 1 and
                state.get("activeAdsTouches", 0) == 1 and
                state.get("activeLeanLeftTouches", 0) == 1 and
                state.get("activeLeanRightTouches", 0) == 1 and
                state.get("aiming") and
                angle_delta(state.get("cameraYaw", before_six["cameraYaw"]),
                            before_six["cameraYaw"]) >= 0.3)
            print("SHOUTER_BRIDGE_SIX_TOUCHES=" + json.dumps(six, sort_keys=True))
            if (six.get("touchOwners", 0) != 6 or
                    six.get("activeMoveTouches", 0) != 1 or
                    six.get("activeJoystickTouches", 0) != 1 or
                    six.get("activeFireTouches", 0) != 1 or
                    six.get("activeReloadTouches", 0) != 1 or
                    six.get("activeAdsTouches", 0) != 1 or
                    six.get("activeLeanLeftTouches", 0) != 1 or
                    six.get("activeLeanRightTouches", 0) != 1 or
                    not six.get("aiming")):
                raise RuntimeError(f"Six simultaneous independent touch owners were not retained: {six}")
            # Stop the held fire input after the simultaneous six-finger assertion.
            fire_x, fire_y = controls[1]
            command(sock, cmd="touch", phase="Ended", slot=1, touchId=202, x=fire_x, y=fire_y)
            wait_for_state(sock, lambda state:
                state.get("touchOwners", 0) == 5 and
                state.get("activeFireTouches", 0) == 0)
            reload_complete = wait_for_state(sock, lambda state:
                not state.get("reloading") and state.get("magazine", 0) > reload_start_magazine,
                timeout=8.0)
            print("SHOUTER_BRIDGE_TOUCH_RELOAD=" + json.dumps(reload_complete, sort_keys=True))
            move_response = wait_for_state(sock, lambda state:
                state.get("activeMoveTouches", 0) == 1 and distance(before_six, state) > 0.05)
            print("SHOUTER_BRIDGE_JOYSTICK_RESPONSE=" + json.dumps(move_response, sort_keys=True))
            # Both opposing lean controls must work, not merely own a touch.
            right_x, right_y = controls[5]
            command(sock, cmd="touch", phase="Ended", slot=5, touchId=206, x=right_x, y=right_y)
            left_only = wait_for_state(sock, lambda state:
                state.get("touchOwners", 0) == 4 and
                state.get("activeLeanLeftTouches", 0) == 1 and
                state.get("activeLeanRightTouches", 0) == 0 and
                state.get("leanAmount", 0) < -0.05)
            print("SHOUTER_BRIDGE_LEAN_LEFT=" + json.dumps(left_only, sort_keys=True))
            left_x, left_y = controls[4]
            command(sock, cmd="touch", phase="Ended", slot=4, touchId=205, x=left_x, y=left_y)
            wait_for_state(sock, lambda state: state.get("activeLeanLeftTouches", 0) == 0)
            command(sock, cmd="touch", phase="Began", slot=5, touchId=206, x=right_x, y=right_y)
            right_only = wait_for_state(sock, lambda state:
                state.get("touchOwners", 0) == 4 and
                state.get("activeLeanLeftTouches", 0) == 0 and
                state.get("activeLeanRightTouches", 0) == 1 and
                state.get("leanAmount", 0) > 0.05)
            print("SHOUTER_BRIDGE_LEAN_RIGHT=" + json.dumps(right_only, sort_keys=True))
            for slot in (0, 2, 3, 5):
                x, y = controls[slot]
                command(sock, cmd="touch", phase="Ended", slot=slot, touchId=201 + slot, x=x, y=y)
            released = wait_for_state(sock, lambda state:
                state.get("touchOwners", -1) == 0 and
                state.get("activeMoveTouches", -1) == 0 and
                state.get("activeJoystickTouches", -1) == 0 and
                state.get("activeFireTouches", -1) == 0 and
                state.get("activeReloadTouches", -1) == 0 and
                state.get("activeAdsTouches", -1) == 0 and
                state.get("activeLeanLeftTouches", -1) == 0 and
                state.get("activeLeanRightTouches", -1) == 0)
            if (released.get("touchOwners", -1) != 0 or
                    released.get("activeMoveTouches", -1) != 0 or
                    released.get("activeJoystickTouches", -1) != 0):
                raise RuntimeError(f"Six touch owners did not release cleanly: {released}")

            command(sock, cmd="layout_toggle")
            editor = command(sock, cmd="state")
            if not editor.get("layoutEditorOpen"):
                raise RuntimeError(f"Touch layout editor did not open: {editor}")
            command(sock, cmd="layout_select", control="Fire")
            fire_editor = command(sock, cmd="state")
            command(sock, cmd="layout_adjust", sizeDelta=0.1, opacityDelta=-0.1)
            adjusted = command(sock, cmd="state")
            if (adjusted.get("layoutSelectedSize", 0) <= fire_editor.get("layoutSelectedSize", 0) or
                    adjusted.get("layoutSelectedOpacity", 1) >= fire_editor.get("layoutSelectedOpacity", 1) or
                    adjusted.get("layoutSelectedEffectiveAlpha", 1) >= fire_editor.get("layoutSelectedEffectiveAlpha", 1)):
                raise RuntimeError(f"Fire button size/opacity controls did not update: before={fire_editor} after={adjusted}")
            command(sock, cmd="layout_move", x=8.0 / width, y=8.0 / height)
            moved_layout = command(sock, cmd="state")
            if (abs(moved_layout.get("layoutAnchorX", 0) - adjusted.get("layoutAnchorX", 0)) < 0.0001 and
                    abs(moved_layout.get("layoutAnchorY", 0) - adjusted.get("layoutAnchorY", 0)) < 0.0001):
                raise RuntimeError(f"Normalized button position did not change: {moved_layout}")
            command(sock, cmd="layout_select", control="Joystick")
            joystick_before = command(sock, cmd="state")
            command(sock, cmd="layout_adjust", sizeDelta=0.1, opacityDelta=-0.2)
            joystick_after = command(sock, cmd="state")
            if (joystick_after.get("layoutSelectedSize", 0) <= joystick_before.get("layoutSelectedSize", 0) or
                    joystick_after.get("layoutSelectedOpacity", 1) >= joystick_before.get("layoutSelectedOpacity", 1) or
                    joystick_after.get("layoutSelectedEffectiveAlpha", 1) >= joystick_before.get("layoutSelectedEffectiveAlpha", 1)):
                raise RuntimeError(f"Joystick-specific size/opacity did not update: before={joystick_before} after={joystick_after}")
            command(sock, cmd="layout_toggle")
            wait_for_state(sock, lambda state: not state.get("layoutEditorOpen"))
            command(sock, cmd="layout_toggle")
            reopened = wait_for_state(sock, lambda state: state.get("layoutEditorOpen"))
            if (abs(reopened.get("layoutSelectedSize", 0) - joystick_after.get("layoutSelectedSize", 0)) > 0.001 or
                    abs(reopened.get("layoutSelectedOpacity", 0) - joystick_after.get("layoutSelectedOpacity", 0)) > 0.001 or
                    abs(reopened.get("layoutSelectedEffectiveAlpha", 0) - joystick_after.get("layoutSelectedEffectiveAlpha", 0)) > 0.001):
                raise RuntimeError(f"Joystick settings did not persist after editor reopen: {reopened}")
            command(sock, cmd="layout_select", control="Fire")
            fire_reopened = command(sock, cmd="state")
            if (abs(fire_reopened.get("layoutSelectedSize", 0) - moved_layout.get("layoutSelectedSize", 0)) > 0.001 or
                    abs(fire_reopened.get("layoutSelectedOpacity", 0) - moved_layout.get("layoutSelectedOpacity", 0)) > 0.001 or
                    abs(fire_reopened.get("layoutSelectedEffectiveAlpha", 0) - moved_layout.get("layoutSelectedEffectiveAlpha", 0)) > 0.001 or
                    abs(fire_reopened.get("layoutAnchorX", 0) - moved_layout.get("layoutAnchorX", 0)) > 0.0001 or
                    abs(fire_reopened.get("layoutAnchorY", 0) - moved_layout.get("layoutAnchorY", 0)) > 0.0001):
                raise RuntimeError(f"Fire size/opacity/position did not persist after editor reopen: {fire_reopened}")
            command(sock, cmd="layout_select", control="Joystick")
            command(sock, cmd="range_begin")
            range_state = command(sock, cmd="state")
            if not range_state.get("rangeActive") or range_state.get("rangeTargetCount") != 12:
                raise RuntimeError(f"Range did not create 8 static + 4 moving targets: {range_state}")
            command(sock, cmd="range_return")
            returned = command(sock, cmd="state")
            if returned.get("rangeActive") or not returned.get("layoutEditorOpen"):
                raise RuntimeError(f"Range did not return to the layout editor: {returned}")
            if (abs(returned.get("layoutSelectedSize", 0) - joystick_after.get("layoutSelectedSize", 0)) > 0.001 or
                    abs(returned.get("layoutSelectedOpacity", 0) - joystick_after.get("layoutSelectedOpacity", 0)) > 0.001 or
                    abs(returned.get("layoutSelectedEffectiveAlpha", 0) - joystick_after.get("layoutSelectedEffectiveAlpha", 0)) > 0.001 or
                    abs(returned.get("layoutAnchorX", 0) - joystick_after.get("layoutAnchorX", 0)) > 0.0001 or
                    abs(returned.get("layoutAnchorY", 0) - joystick_after.get("layoutAnchorY", 0)) > 0.0001):
                raise RuntimeError(f"Range round-trip did not preserve Joystick layout edits: {returned}")
            command(sock, cmd="layout_toggle")


            # Verify ADS before the enemy can damage the player during movement.
            if not initial.get("cameraChestMounted"):
                raise RuntimeError(f"Camera is not bound to the Humanoid chest bone: {initial}")
            if initial.get("chestFollowError", 999) > 0.18:
                raise RuntimeError(f"Chest camera spring is not settled on its 1.40m mount: {initial}")
            if not initial.get("weaponPivotSibling"):
                raise RuntimeError(f"WeaponPivot is not a sibling of CameraMotion under BodyMount: {initial}")
            if initial["cameraFov"] <= 0:
                raise RuntimeError(f"Camera FOV was not exposed by the TestDriver: {initial}")
            command(sock, cmd="ads", enabled=True)
            time.sleep(1.5)
            after_ads = command(sock, cmd="state")
            fov_reduction = initial["cameraFov"] - after_ads["cameraFov"]
            print("SHOUTER_BRIDGE_ADS=" + json.dumps(after_ads, sort_keys=True))
            if not after_ads["aiming"] or fov_reduction < 6.0:
                raise RuntimeError(
                    f"ADS did not enter aiming state and reduce camera FOV enough: {fov_reduction:.3f} degrees"
                )
            command(sock, cmd="ads", enabled=False)
            time.sleep(0.5)
            after_ads_release = command(sock, cmd="state")
            if after_ads_release["aiming"]:
                raise RuntimeError("ADS state remained active after release")

            command(sock, cmd="move", x=0, y=1)
            time.sleep(3.5)
            command(sock, cmd="stop")
            time.sleep(0.5)
            after_move = command(sock, cmd="state")
            moved = distance(initial, after_move)
            print(f"SHOUTER_BRIDGE_MOVEMENT distance={moved:.3f} state=" + json.dumps(after_move, sort_keys=True))
            if moved < 0.5:
                raise RuntimeError(f"Movement input did not move the player enough: {moved:.3f}m")
            if after_move.get("footContactCount", 0) < 1:
                raise RuntimeError(f"Animated foot contacts did not produce camera impulses: {after_move}")

            command(sock, cmd="look", x=35, y=0)
            time.sleep(0.35)
            after_yaw = command(sock, cmd="state")
            yaw_delta = angle_delta(after_yaw["cameraYaw"], after_move["cameraYaw"])
            body_delta = angle_delta(after_yaw["playerYaw"], after_move["playerYaw"])
            print(f"SHOUTER_BRIDGE_YAW camera_delta={yaw_delta:.3f} body_delta={body_delta:.3f}")
            if yaw_delta < 1.0:
                raise RuntimeError(f"Horizontal look did not rotate the camera: {yaw_delta:.3f} degrees")

            command(sock, cmd="look", x=-35, y=0)
            time.sleep(0.35)
            after_yaw_restore = command(sock, cmd="state")
            yaw_restore_error = angle_delta(after_yaw_restore["cameraYaw"], after_move["cameraYaw"])
            if yaw_restore_error > 1.0:
                raise RuntimeError(f"Horizontal look did not restore the camera direction: {yaw_restore_error:.3f} degrees")

            command(sock, cmd="look", x=0, y=-40)
            time.sleep(0.3)
            after_look = command(sock, cmd="state")
            pitch_delta = abs(after_look["cameraPitch"] - after_yaw_restore["cameraPitch"])
            print(f"SHOUTER_BRIDGE_LOOK pitch_delta={pitch_delta:.3f}")
            if pitch_delta < 0.5:
                raise RuntimeError("Vertical look did not change camera pitch")

            # Fire at the target after movement and verified ADS release.
            before_fire = command(sock, cmd="state")
            if before_fire["enemyHealth"] <= 0:
                raise RuntimeError(f"Enemy was already defeated before the controlled fire test: {before_fire}")
            for _ in range(5):
                command(sock, cmd="fire")
                time.sleep(0.18)
            time.sleep(1.0)
            after_fire = command(sock, cmd="state")
            print("SHOUTER_BRIDGE_AFTER_FIRE=" + json.dumps(after_fire, sort_keys=True))
            if after_fire["magazine"] >= before_fire["magazine"]:
                raise RuntimeError("Firing did not consume ammunition")
            if after_fire["enemyHealth"] >= before_fire["enemyHealth"]:
                raise RuntimeError("No verified damage reached the enemy")

            command(sock, cmd="reload")
            deadline = time.time() + 6
            reloaded = command(sock, cmd="state")
            while reloaded["reloading"] and time.time() < deadline:
                time.sleep(0.2)
                reloaded = command(sock, cmd="state")
            print("SHOUTER_BRIDGE_AFTER_RELOAD=" + json.dumps(reloaded, sort_keys=True))
            if reloaded["magazine"] <= after_fire["magazine"]:
                raise RuntimeError("Reload did not replenish the magazine")
            if reloaded["health"] <= 0:
                raise RuntimeError("Player was downed during the combat exercise")
            command(sock, cmd="teleport", x=0, y=0, z=13.1, yaw=0)
            time.sleep(0.6)
            near_wall = command(sock, cmd="state")
            print("SHOUTER_BRIDGE_WALL_PROBE=" + json.dumps(near_wall, sort_keys=True))
            if near_wall.get("wallBlend", 0) < 0.5:
                raise RuntimeError(f"Weapon did not enter low-ready near the wall: {near_wall}")
            command(sock, cmd="teleport", x=0, y=0, z=-10.5, yaw=0)
            time.sleep(0.6)
            away = command(sock, cmd="state")
            if away.get("wallBlend", 1) > 0.2:
                raise RuntimeError(f"Weapon did not leave low-ready away from the wall: {away}")
            command(sock, cmd="kill_player")
            time.sleep(2.3)
            dead = command(sock, cmd="state")
            print("SHOUTER_BRIDGE_DEATH_CAMERA=" + json.dumps(dead, sort_keys=True))
            if not dead.get("recordingStopped"):
                raise RuntimeError(f"Bodycam did not stop recording after death: {dead}")
            command(sock, cmd="stop")
            print("SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED")
    except Exception as exc:
        print(f"SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=FAILED: {exc}", file=sys.stderr)
        raise


if __name__ == "__main__":
    main()
