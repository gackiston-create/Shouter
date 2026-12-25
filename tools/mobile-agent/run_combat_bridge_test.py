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

            command(sock, cmd="move", x=0, y=1)
            time.sleep(3.5)
            command(sock, cmd="stop")
            time.sleep(0.5)
            after_move = command(sock, cmd="state")
            moved = distance(initial, after_move)
            print(f"SHOUTER_BRIDGE_MOVEMENT distance={moved:.3f} state=" + json.dumps(after_move, sort_keys=True))
            if moved < 0.5:
                raise RuntimeError(f"Movement input did not move the player enough: {moved:.3f}m")

            command(sock, cmd="look", x=0, y=-28)
            time.sleep(0.25)
            after_look = command(sock, cmd="state")
            pitch_delta = abs(after_look["cameraPitch"] - after_move["cameraPitch"])
            yaw_delta = abs(after_look["playerYaw"] - after_move["playerYaw"])
            print(f"SHOUTER_BRIDGE_LOOK pitch_delta={pitch_delta:.3f} yaw_delta={yaw_delta:.3f}")
            if pitch_delta < 0.5 and yaw_delta < 0.5:
                raise RuntimeError("Look input did not change the camera orientation")

            # Fire at the target after movement and a small downward aim correction.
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
            command(sock, cmd="stop")
            print("SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=PASSED")
    except Exception as exc:
        print(f"SHOUTER_AUTOMATED_COMBAT_BRIDGE_TEST=FAILED: {exc}", file=sys.stderr)
        raise


if __name__ == "__main__":
    main()
