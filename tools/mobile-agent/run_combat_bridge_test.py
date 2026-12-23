#!/usr/bin/env python3
"""Small host-side client for the development-only Unity TCP automation bridge."""
import json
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


def main():
    try:
        with socket.create_connection((HOST, PORT), timeout=10) as sock:
            sock.settimeout(5)
            initial = command(sock, cmd="state")
            if not initial.get("ready"):
                raise RuntimeError(f"Unity bridge is not ready: {initial}")

            print("SHOUTER_BRIDGE_INITIAL=" + json.dumps(initial, sort_keys=True))
            command(sock, cmd="move", x=0, y=1)
            time.sleep(3.5)
            command(sock, cmd="stop")
            time.sleep(1.0)

            # The initial scene faces the operator down the clear center lane.
            # Apply a small downward correction, then fire in spaced bursts.
            command(sock, cmd="look", x=0, y=-28)
            time.sleep(0.25)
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
            deadline = time.time() + 5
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
