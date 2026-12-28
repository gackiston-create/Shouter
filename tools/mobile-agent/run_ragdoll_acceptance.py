#!/usr/bin/env python3
"""Android runtime acceptance for the enemy's death ragdoll and preserved root scale."""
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
            raise RuntimeError("Unity bridge closed during ragdoll test")
        data.extend(chunk)
    result = json.loads(data.decode())
    if result.get("ok") is False:
        raise RuntimeError(result.get("error", "bridge command failed"))
    return result

def wait_state(sock, predicate, timeout=8.0):
    deadline = time.monotonic() + timeout
    last = command(sock, cmd="state")
    while time.monotonic() < deadline:
        if predicate(last):
            return last
        time.sleep(0.1)
        last = command(sock, cmd="state")
    raise RuntimeError("Timed out waiting for ragdoll state: " + json.dumps(last, sort_keys=True))

def main():
    with socket.create_connection((HOST, PORT), timeout=35) as sock:
        sock.settimeout(8)
        before = command(sock, cmd="state")
        assert before.get("ready"), "Game bridge is not ready"
        assert not before.get("enemyDefeated"), "Enemy must be alive at start of ragdoll test"
        assert abs(before.get("enemyRootScaleX", 0) - 1.0) < 0.02
        assert abs(before.get("enemyRootScaleY", 0) - 1.0) < 0.02, before
        assert abs(before.get("enemyRootScaleZ", 0) - 1.0) < 0.02
        assert before.get("enemyRagdollBuilt") and before.get("enemyRagdollBodyCount", 0) >= 10, before
        print("SHOUTER_RAGDOLL_BEFORE=" + json.dumps(before, sort_keys=True), flush=True)

        command(sock, cmd="kill_enemy")
        after = wait_state(sock, lambda q: q.get("enemyDefeated") and q.get("enemyRagdollActive"))
        assert after.get("enemyRagdollBuilt") and after.get("enemyRagdollActive"), after
        assert after.get("enemyRagdollBodyCount", 0) >= 10, after
        assert abs(after.get("enemyRootScaleX", 0) - 1.0) < 0.02, after
        assert abs(after.get("enemyRootScaleY", 0) - 1.0) < 0.02, after
        assert abs(after.get("enemyRootScaleZ", 0) - 1.0) < 0.02, after
        time.sleep(1.0)
        settled = command(sock, cmd="state")
        assert settled.get("enemyRagdollActive"), settled
        assert abs(settled.get("enemyRootScaleY", 0) - 1.0) < 0.02, settled
        print("SHOUTER_RAGDOLL_ACCEPTED=" + json.dumps(settled, sort_keys=True), flush=True)

if __name__ == "__main__":
    main()
