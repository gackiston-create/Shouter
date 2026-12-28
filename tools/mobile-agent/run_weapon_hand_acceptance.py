#!/usr/bin/env python3
"""Android runtime acceptance for hands attached to the M4 during walk and sprint."""
import json
import socket
import time

HOST, PORT = "127.0.0.1", 47621

def command(sock, **payload):
    sock.sendall((json.dumps(payload, separators=(",", ":")) + "\n").encode())
    data = bytearray()
    while not data.endswith(b"\n"):
        chunk = sock.recv(4096)
        if not chunk:
            raise RuntimeError("Unity bridge closed during weapon-hand test")
        data.extend(chunk)
    result = json.loads(data.decode())
    if result.get("ok") is False:
        raise RuntimeError(result.get("error", "bridge command failed"))
    return result

def wait(sock, predicate, timeout=5.0):
    deadline = time.monotonic() + timeout
    current = command(sock, cmd="state")
    while time.monotonic() < deadline:
        if predicate(current):
            return current
        time.sleep(0.08)
        current = command(sock, cmd="state")
    raise RuntimeError("Timed out waiting for weapon-hand state: " + json.dumps(current, sort_keys=True))

def check_hands(state, phase):
    assert state.get("weaponHandIkBound"), phase + ": IK component is not bound"
    assert state.get("weaponHandTargetsReady"), phase + ": M4 grip sockets are missing"
    assert 0 <= state.get("leftHandIkError", -1) <= 0.22, (phase, state)
    assert 0 <= state.get("rightHandIkError", -1) <= 0.22, (phase, state)

def main():
    with socket.create_connection((HOST, PORT), timeout=35) as sock:
        sock.settimeout(8)
        initial = wait(sock, lambda q: q.get("weaponHandIkBound") and q.get("weaponHandTargetsReady"))
        check_hands(initial, "idle")
        print("SHOUTER_WEAPON_HAND_IK_IDLE=" + json.dumps(initial, sort_keys=True), flush=True)

        command(sock, cmd="move", x=0, y=0.45)
        command(sock, cmd="sprint", enabled=False)
        walking = wait(sock, lambda q: q.get("weaponSprintPoseBlend", 1) < 0.1)
        check_hands(walking, "walk")
        assert walking.get("weaponSprintPoseBlend", 1) < 0.1, walking

        command(sock, cmd="sprint", enabled=True)
        sprinting = wait(sock, lambda q: q.get("weaponSprintPoseBlend", 0) > 0.9, timeout=4)
        check_hands(sprinting, "sprint")
        assert sprinting.get("weaponSprintPoseBlend", 0) > 0.9, sprinting
        print("SHOUTER_WEAPON_HAND_IK_SPRINT=" + json.dumps(sprinting, sort_keys=True), flush=True)

        command(sock, cmd="sprint", enabled=False)
        command(sock, cmd="move", x=0, y=0)
        stopped = wait(sock, lambda q: q.get("weaponSprintPoseBlend", 1) < 0.1)
        check_hands(stopped, "stopped")
        command(sock, cmd="teleport", x=0, y=0, z=-10.5, yaw=0)
        print("SHOUTER_WEAPON_HAND_IK_ACCEPTED=" + json.dumps(stopped, sort_keys=True), flush=True)

if __name__ == "__main__":
    main()
