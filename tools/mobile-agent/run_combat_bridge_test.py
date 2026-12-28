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


def wait_for_state(sock, predicate, timeout=10.0, interval=0.25):
    """Poll across real Unity frames; fixed sleeps are unreliable on slow emulators."""
    deadline = time.monotonic() + timeout
    state = command(sock, cmd="state")
    while not predicate(state) and time.monotonic() < deadline:
        time.sleep(interval)
        state = command(sock, cmd="state")
    return state


def main():
    try:
        with connect_bridge() as sock:
            print("SHOUTER_BRIDGE_SOCKET_CONNECTED", flush=True)
            initial = command(sock, cmd="state")
            if not initial.get("ready"):
                raise RuntimeError(f"Unity bridge is not ready: {initial}")
            if initial["health"] <= 0 or initial["magazine"] <= 0:
                raise RuntimeError(f"Player or weapon is not combat-ready: {initial}")

            # All touch probes use the same normalized HUD-to-touchscreen conversion.
            width, height = initial["screenWidth"], initial["screenHeight"]
            def point(ref_x, ref_y):
                # Touchscreen coordinates are bottom-left-origin; TouchHudLayout anchors store y/1080.
                return (width * ref_x / 2400.0, height * ref_y / 1080.0)

            # Six simultaneous virtual contacts are sent through Unity's Input System.
            # The six independent roles are move, fire-drag aim, ADS, sprint and both leans.
            controls = [
                point(300, 300), point(2100, 320), point(2250, 560),
                point(420, 720), point(580, 720), point(624, 300)
            ]
            before_six = command(sock, cmd="state")
            for slot, (x, y) in enumerate(controls):
                command(sock, cmd="touch", phase="Began", slot=slot, touchId=101 + slot, x=x, y=y)
            # Move the left joystick and drag the fire finger while all six owners remain held.
            move_x, move_y = controls[0]
            fire_x, fire_y = controls[1]
            command(sock, cmd="touch", phase="Moved", slot=0, touchId=101, x=move_x, y=move_y + 70, dx=0, dy=70)
            command(sock, cmd="touch", phase="Moved", slot=1, touchId=102, x=fire_x + 18, y=fire_y, dx=18, dy=0)
            six = wait_for_state(sock, lambda state:
                state.get("touchOwners", 0) == 6 and
                state.get("activeAdsTouches", 0) == 1 and
                state.get("activeFireTouches", 0) == 1 and
                state.get("activeSprintTouches", 0) == 1 and
                state.get("activeLeanLeftTouches", 0) == 1 and
                state.get("activeLeanRightTouches", 0) == 1 and
                state.get("moveTouchActive", False) and
                state.get("aiming", False) and
                angle_delta(state.get("cameraYaw", before_six["cameraYaw"]),
                            before_six["cameraYaw"]) >= 0.3)
            print("SHOUTER_BRIDGE_SIX_TOUCHES=" + json.dumps(six, sort_keys=True))
            if (six.get("touchOwners", 0) != 6 or
                    six.get("activeAdsTouches", 0) != 1 or
                    six.get("activeFireTouches", 0) != 1 or
                    six.get("activeSprintTouches", 0) != 1 or
                    six.get("activeLeanLeftTouches", 0) != 1 or
                    six.get("activeLeanRightTouches", 0) != 1 or
                    not six.get("moveTouchActive") or not six.get("aiming") or
                    angle_delta(six.get("cameraYaw", before_six["cameraYaw"]),
                                before_six["cameraYaw"]) < 0.3):
                raise RuntimeError(f"Six simultaneous touch owners or fire-drag aim were not retained independently: {six}")
            for slot, (x, y) in enumerate(controls):
                command(sock, cmd="touch", phase="Ended", slot=slot, touchId=101 + slot, x=x, y=y)
            released = wait_for_state(sock, lambda state:
                state.get("touchOwners", -1) == 0 and
                state.get("activeFireTouches", -1) == 0 and
                state.get("activeAdsTouches", -1) == 0 and
                state.get("activeLeanLeftTouches", -1) == 0 and
                state.get("activeLeanRightTouches", -1) == 0 and
                state.get("activeSprintTouches", -1) == 0 and
                not state.get("moveTouchActive", True))
            if (released.get("touchOwners", -1) != 0 or
                    released.get("activeSprintTouches", -1) != 0):
                raise RuntimeError(f"Touch owners or sprint state were not released cleanly: {released}")

            command(sock, cmd="layout_toggle")
            editor = wait_for_state(sock, lambda state: state.get("layoutEditorOpen"))
            if not editor.get("layoutEditorOpen"):
                raise RuntimeError(f"Touch layout editor did not open: {editor}")

            # Per-button size, alpha and normalized placement: test the Fire control itself.
            command(sock, cmd="layout_select", control="Fire")
            fire_before = command(sock, cmd="state")
            command(sock, cmd="layout_adjust", sizeDelta=0.1, opacityDelta=-0.1)
            fire_adjusted = command(sock, cmd="state")
            if (fire_adjusted.get("layoutSelectedSize", 0) <= fire_before.get("layoutSelectedSize", 0) or
                    fire_adjusted.get("layoutSelectedOpacity", 1) >= fire_before.get("layoutSelectedOpacity", 1) or
                    fire_adjusted.get("layoutSelectedAlpha", 1) >= fire_before.get("layoutSelectedAlpha", 1)):
                raise RuntimeError(f"Fire button size/alpha controls did not update: before={fire_before} after={fire_adjusted}")
            command(sock, cmd="layout_move", x=8.0 / width, y=8.0 / height)
            fire_moved = command(sock, cmd="state")
            if (abs(fire_moved.get("layoutAnchorX", 0) - fire_adjusted.get("layoutAnchorX", 0)) < 0.0001 and
                    abs(fire_moved.get("layoutAnchorY", 0) - fire_adjusted.get("layoutAnchorY", 0)) < 0.0001):
                raise RuntimeError(f"Normalized Fire button position did not change: {fire_moved}")

            # Joystick ring AND knob now use the joystick's own alpha, not only global opacity.
            command(sock, cmd="layout_select", control="Joystick")
            joystick_before = command(sock, cmd="state")
            command(sock, cmd="layout_adjust", sizeDelta=0.1, opacityDelta=-0.2)
            joystick_after = command(sock, cmd="state")
            if (joystick_after.get("layoutSelectedSize", 0) <= joystick_before.get("layoutSelectedSize", 0) or
                    joystick_after.get("layoutSelectedOpacity", 1) >= joystick_before.get("layoutSelectedOpacity", 1) or
                    joystick_after.get("layoutSelectedAlpha", 1) >= joystick_before.get("layoutSelectedAlpha", 1)):
                raise RuntimeError(f"Joystick-specific size/alpha controls did not update: before={joystick_before} after={joystick_after}")

            # Close/reopen to prove the normalized JSON settings survive editor lifecycle.
            command(sock, cmd="layout_toggle")
            wait_for_state(sock, lambda state: not state.get("layoutEditorOpen"))
            command(sock, cmd="layout_toggle")
            persisted = wait_for_state(sock, lambda state: state.get("layoutEditorOpen"))
            if (persisted.get("layoutSelectedControl") != "Joystick" or
                    abs(persisted.get("layoutSelectedSize", 0) - joystick_after.get("layoutSelectedSize", 0)) > 0.001 or
                    abs(persisted.get("layoutSelectedOpacity", 0) - joystick_after.get("layoutSelectedOpacity", 0)) > 0.001):
                raise RuntimeError(f"Joystick size/opacity/selection did not persist after editor reopen: {persisted}")

            # Test -> Range -> Return must preserve both button profiles and selected values.
            command(sock, cmd="range_begin")
            range_state = command(sock, cmd="state")
            if not range_state.get("rangeActive") or range_state.get("rangeTargetCount") != 12:
                raise RuntimeError(f"Range did not create 8 static + 4 moving targets: {range_state}")
            command(sock, cmd="range_return")
            returned = wait_for_state(sock, lambda state: state.get("layoutEditorOpen"))
            if returned.get("rangeActive") or not returned.get("layoutEditorOpen"):
                raise RuntimeError(f"Range did not return to the layout editor: {returned}")
            if (returned.get("layoutSelectedControl") != "Joystick" or
                    abs(returned.get("layoutSelectedSize", 0) - joystick_after.get("layoutSelectedSize", 0)) > 0.001 or
                    abs(returned.get("layoutSelectedOpacity", 0) - joystick_after.get("layoutSelectedOpacity", 0)) > 0.001 or
                    abs(returned.get("layoutAnchorX", 0) - joystick_after.get("layoutAnchorX", 0)) > 0.0001):
                raise RuntimeError(f"Range round-trip did not preserve Joystick edits: {returned}")

            command(sock, cmd="layout_select", control="Fire")
            after_fire_restore = command(sock, cmd="state")
            if (abs(after_fire_restore.get("layoutSelectedSize", 0) - fire_moved.get("layoutSelectedSize", 0)) > 0.001 or
                    abs(after_fire_restore.get("layoutSelectedOpacity", 0) - fire_moved.get("layoutSelectedOpacity", 0)) > 0.001 or
                    abs(after_fire_restore.get("layoutAnchorX", 0) - fire_moved.get("layoutAnchorX", 0)) > 0.0001):
                raise RuntimeError(f"Range round-trip did not preserve Fire edits: {after_fire_restore}")
            command(sock, cmd="layout_toggle")

            print("SHOUTER_BRIDGE_HUD_SIX_FINGER_ACCEPTANCE=PASS", flush=True)

            # Lean buttons must drive both bodycam roll and shoulder translation.
            lean_left = point(420, 720)
            command(sock, cmd="touch", phase="Began", slot=6, touchId=206, x=lean_left[0], y=lean_left[1])
            leaned_left = wait_for_state(sock, lambda state: state.get("leanAmount", 0.0) <= -0.55)
            if leaned_left.get("cameraMotionLocalRoll", 0.0) >= -2.0:
                raise RuntimeError(f"Left lean did not roll the bodycam: {leaned_left}")
            command(sock, cmd="touch", phase="Ended", slot=6, touchId=206, x=lean_left[0], y=lean_left[1])
            wait_for_state(sock, lambda state: abs(state.get("leanAmount", 1.0)) <= 0.2)

            lean_right = point(580, 720)
            command(sock, cmd="touch", phase="Began", slot=6, touchId=207, x=lean_right[0], y=lean_right[1])
            leaned_right = wait_for_state(sock, lambda state: state.get("leanAmount", 0.0) >= 0.55)
            if leaned_right.get("cameraMotionLocalRoll", 0.0) <= 2.0:
                raise RuntimeError(f"Right lean did not roll the bodycam: {leaned_right}")
            command(sock, cmd="touch", phase="Ended", slot=6, touchId=207, x=lean_right[0], y=lean_right[1])
            wait_for_state(sock, lambda state: abs(state.get("leanAmount", 1.0)) <= 0.2)

            # Crouch is a toggle; verify the chest camera moves down and rises again.
            standing_height = command(sock, cmd="state").get("cameraHeight", 1.4)
            crouch = point(2250, 140)
            command(sock, cmd="touch", phase="Began", slot=6, touchId=208, x=crouch[0], y=crouch[1])
            crouched = wait_for_state(sock,
                lambda state: state.get("cameraHeight", standing_height) < standing_height - 0.2)
            command(sock, cmd="touch", phase="Ended", slot=6, touchId=208, x=crouch[0], y=crouch[1])
            if crouched.get("cameraHeight", standing_height) >= standing_height - 0.2:
                raise RuntimeError(f"Crouch did not lower the bodycam mount: {crouched}")
            command(sock, cmd="touch", phase="Began", slot=6, touchId=209, x=crouch[0], y=crouch[1])
            stood = wait_for_state(sock,
                lambda state: state.get("cameraHeight", 0.0) >= standing_height - 0.12)
            command(sock, cmd="touch", phase="Ended", slot=6, touchId=209, x=crouch[0], y=crouch[1])
            if stood.get("cameraHeight", 0.0) < standing_height - 0.12:
                raise RuntimeError(f"Camera did not return to standing height after crouch: {stood}")


            print("SHOUTER_BRIDGE_INITIAL=" + json.dumps(initial, sort_keys=True))
            if not initial.get("cameraChestMounted"):
                raise RuntimeError(f"Camera is not bound to the Humanoid chest bone: {initial}")
            if initial.get("chestFollowError", 999) > 0.06:
                raise RuntimeError(f"Chest camera spring is not settled on its 1.40m mount (60mm gate): {initial}")
            if not initial.get("weaponPivotSibling"):
                raise RuntimeError(f"WeaponPivot is not a sibling of CameraMotion under BodyMount: {initial}")
            if not initial.get("bodycamLensReady"):
                raise RuntimeError(f"Bodycam lens driver is not active on the player camera: {initial}")

            # Verify ADS before the enemy can damage the player during movement.
            if abs(initial.get("cameraFov", 0.0) - 70.0) > 0.5:
                raise RuntimeError(f"Bodycam hip FOV must start at 70 degrees: {initial}")
            if abs(initial.get("cameraNearClip", 0.0) - 0.03) > 0.001:
                raise RuntimeError(f"Bodycam near clip must be 0.03m: {initial}")
            if not initial.get("hasSightAlignmentPoint"):
                raise RuntimeError(f"The user M4 has no valid SightAlign/Aim_Point helper: {initial}")
            command(sock, cmd="ads", enabled=True)
            after_ads = wait_for_state(sock, lambda state:
                state.get("aiming") and
                initial["cameraFov"] - state.get("cameraFov", initial["cameraFov"]) >= 6.0 and
                state.get("hasSightAlignmentPoint") and
                0.0 <= state.get("sightAlignmentErrorDegrees", -1.0) <= 1.5)
            fov_reduction = initial["cameraFov"] - after_ads["cameraFov"]
            print("SHOUTER_BRIDGE_ADS=" + json.dumps(after_ads, sort_keys=True))
            if not after_ads["aiming"] or fov_reduction < 6.0:
                raise RuntimeError(
                    f"ADS did not enter aiming state and reduce camera FOV enough: {fov_reduction:.3f} degrees"
                )
            if after_ads.get("sightAlignmentErrorDegrees", 999.0) > 1.5:
                raise RuntimeError(f"M4 SightAlign did not settle on the camera line: {after_ads}")
            command(sock, cmd="ads", enabled=False)
            after_ads_release = wait_for_state(sock, lambda state: not state.get("aiming"))
            if after_ads_release["aiming"]:
                raise RuntimeError("ADS state remained active after release")

            # Idle breathing should move the damped bodycam mount, independently of locomotion.
            breathing_samples = []
            for _ in range(12):
                time.sleep(0.35)
                breathing_samples.append(command(sock, cmd="state").get("cameraMotionLocalY", 0.0))
            breathing_range = max(breathing_samples) - min(breathing_samples)
            print(f"SHOUTER_BRIDGE_BREATHING local_y_range={breathing_range:.5f}")
            if breathing_range < 0.001:
                raise RuntimeError(f"Bodycam breathing motion was not measurable while idle: {breathing_range:.5f}m")

            command(sock, cmd="move", x=0, y=1)
            movement_samples = []
            for _ in range(10):
                time.sleep(0.3)
                movement_samples.append(command(sock, cmd="state"))
            command(sock, cmd="stop")
            time.sleep(0.5)
            after_move = command(sock, cmd="state")
            moved = distance(initial, after_move)
            left_heights = [s.get("leftFootHeight", -1.0) for s in movement_samples if s.get("leftFootHeight", -1.0) >= 0]
            right_heights = [s.get("rightFootHeight", -1.0) for s in movement_samples if s.get("rightFootHeight", -1.0) >= 0]
            left_range = max(left_heights) - min(left_heights) if left_heights else 0.0
            right_range = max(right_heights) - min(right_heights) if right_heights else 0.0
            print(f"SHOUTER_BRIDGE_FOOT_DIAGNOSTICS left_height_range={left_range:.4f} right_height_range={right_range:.4f} "
                  f"animator_speed={after_move.get('animatorMoveSpeed', -1):.3f} "
                  f"animator_culling={after_move.get('animatorCullingMode', -1)} "
                  f"bones_ready={after_move.get('footBonesReady', False)} "
                  f"left_vertical={after_move.get('leftFootVerticalSpeed', 0):.3f} "
                  f"right_vertical={after_move.get('rightFootVerticalSpeed', 0):.3f}")
            print(f"SHOUTER_BRIDGE_MOVEMENT distance={moved:.3f} state=" + json.dumps(after_move, sort_keys=True))
            if moved < 0.5:
                raise RuntimeError(f"Movement input did not move the player enough: {moved:.3f}m")
            if after_move.get("chestFollowError", 999) > 0.06:
                raise RuntimeError(f"Chest-mounted camera exceeded 60mm follow error during movement: {after_move}")
            if after_move.get("footContactCount", 0) < 1:
                raise RuntimeError(
                    "Animated foot contacts did not produce camera impulses: "
                    f"leftHeightRange={left_range:.4f}, rightHeightRange={right_range:.4f}, "
                    f"animatorSpeed={after_move.get('animatorMoveSpeed', -1)}, "
                    f"cullingMode={after_move.get('animatorCullingMode', -1)}, state={after_move}"
                )

            command(sock, cmd="look", x=35, y=0)
            after_yaw = wait_for_state(
                sock, lambda state: angle_delta(state["cameraYaw"], after_move["cameraYaw"]) >= 1.0, timeout=10.0)
            yaw_delta = angle_delta(after_yaw["cameraYaw"], after_move["cameraYaw"])
            body_delta = angle_delta(after_yaw["playerYaw"], after_move["playerYaw"])
            print(f"SHOUTER_BRIDGE_YAW camera_delta={yaw_delta:.3f} body_delta={body_delta:.3f}")
            if yaw_delta < 1.0:
                raise RuntimeError(f"Horizontal look did not rotate the camera: {yaw_delta:.3f} degrees")

            command(sock, cmd="look", x=-35, y=0)
            after_yaw_restore = wait_for_state(
                sock, lambda state: angle_delta(state["cameraYaw"], after_move["cameraYaw"]) <= 1.0, timeout=10.0)
            yaw_restore_error = angle_delta(after_yaw_restore["cameraYaw"], after_move["cameraYaw"])
            if yaw_restore_error > 1.0:
                raise RuntimeError(f"Horizontal look did not restore the camera direction: {yaw_restore_error:.3f} degrees")

            command(sock, cmd="look", x=0, y=-40)
            after_look = wait_for_state(
                sock, lambda state: abs(state["cameraPitch"] - after_yaw_restore["cameraPitch"]) >= 0.5, timeout=10.0)
            pitch_delta = abs(after_look["cameraPitch"] - after_yaw_restore["cameraPitch"])
            print(f"SHOUTER_BRIDGE_LOOK pitch_delta={pitch_delta:.3f}")
            if pitch_delta < 0.5:
                raise RuntimeError("Vertical look did not change camera pitch")

            # Fire at the target after movement and verified ADS release.
            for _ in range(5):
                command(sock, cmd="fire")
                time.sleep(0.18)
            time.sleep(1.0)
            after_fire = command(sock, cmd="state")
            print("SHOUTER_BRIDGE_AFTER_FIRE=" + json.dumps(after_fire, sort_keys=True))
            if after_fire["magazine"] >= initial["magazine"]:
                raise RuntimeError("Firing did not consume ammunition")
            if after_fire["enemyHealth"] >= initial["enemyHealth"]:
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
            near_wall = wait_for_state(sock, lambda state: state.get("wallBlend", 0) >= 0.5)
            print("SHOUTER_BRIDGE_WALL_PROBE=" + json.dumps(near_wall, sort_keys=True))
            if near_wall.get("wallBlend", 0) < 0.5:
                raise RuntimeError(f"Weapon did not enter low-ready near the wall: {near_wall}")
            command(sock, cmd="teleport", x=0, y=0, z=-10.5, yaw=0)
            away = wait_for_state(sock, lambda state: state.get("wallBlend", 1) <= 0.2)
            if away.get("wallBlend", 1) > 0.2:
                raise RuntimeError(f"Weapon did not leave low-ready away from the wall: {away}")
            command(sock, cmd="kill_player")
            dead = wait_for_state(sock, lambda state:
                state.get("recordingStopped") and state.get("deathSequenceStarted") and
                state.get("deathCameraDetached") and state.get("deathCameraFallDistance", 0.0) > 0.08,
                timeout=15.0)
            print("SHOUTER_BRIDGE_DEATH_CAMERA=" + json.dumps(dead, sort_keys=True))
            if (not dead.get("recordingStopped") or not dead.get("deathSequenceStarted") or
                    not dead.get("deathCameraDetached") or dead.get("deathCameraFallDistance", 0.0) <= 0.08):
                raise RuntimeError(f"Bodycam death fall/detach/REC STOPPED sequence was not fully verified: {dead}")
            command(sock, cmd="stop")
            print("SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED")
    except Exception as exc:
        print(f"SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=FAILED: {exc}", file=sys.stderr)
        raise


if __name__ == "__main__":
    main()
