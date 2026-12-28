#!/usr/bin/env python3
"""Android touch acceptance for the owner-designed HUD settings panel."""
import json
import socket
import time

HOST, PORT = "127.0.0.1", 47621
WIDTH, HEIGHT = 1280, 720

def command(sock, **payload):
    sock.sendall((json.dumps(payload, separators=(",", ":")) + "\n").encode())
    data = bytearray()
    while not data.endswith(b"\n"):
        chunk = sock.recv(4096)
        if not chunk:
            raise RuntimeError("Unity bridge closed during HUD settings test")
        data.extend(chunk)
    result = json.loads(data.decode())
    if result.get("ok") is False:
        raise RuntimeError(result.get("error", "bridge command failed"))
    return result

def state(sock):
    return command(sock, cmd="state")

def wait(sock, predicate, timeout=5.0):
    deadline = time.monotonic() + timeout
    current = state(sock)
    while time.monotonic() < deadline:
        if predicate(current):
            return current
        time.sleep(0.08)
        current = state(sock)
    raise RuntimeError("Timed out waiting for HUD state: " + json.dumps(current, sort_keys=True))

def touch(sock, slot, touch_id, phase, x, y):
    command(sock, cmd="touch", slot=slot, touchId=touch_id, phase=phase, x=x, y=y)
    time.sleep(0.16)

def tap(sock, slot, touch_id, x, y):
    touch(sock, slot, touch_id, "Began", x, y)
    touch(sock, slot, touch_id, "Ended", x, y)

def drag(sock, slot, touch_id, x1, y1, x2, y2):
    touch(sock, slot, touch_id, "Began", x1, y1)
    touch(sock, slot, touch_id, "Moved", x2, y2)
    touch(sock, slot, touch_id, "Ended", x2, y2)

def near(a, b, eps=0.025):
    return abs(float(a) - float(b)) <= eps

def main():
    with socket.create_connection((HOST, PORT), timeout=35) as sock:
        sock.settimeout(8)
        before = state(sock)
        assert before.get("ready"), before
        assert not before.get("layoutEditorOpen"), before
        original = {
            "size": before["layoutSelectedSize"],
            "opacity": before["layoutSelectedOpacity"],
            "sensitivity": before["layoutSelectedSensitivity"],
            "x": before["layoutAnchorX"],
            "y": before["layoutAnchorY"],
        }
        print("SHOUTER_HUD_SETTINGS_BEFORE=" + json.dumps(before, sort_keys=True), flush=True)

        # The square gear button must open the settings panel.
        tap(sock, 0, 801, 1210, 654)
        opened = wait(sock, lambda q: q.get("layoutEditorOpen"))
        assert opened["layoutEditorOpen"], opened

        # Select Fire, reposition it, and adjust all three sliders, then cancel.
        tap(sock, 0, 802, 1120, 506)
        selected = wait(sock, lambda q: q.get("layoutSelectedControl") == "Fire")
        drag(sock, 0, 803, 1120, 506, 1160, 526)

        # Panel center is derived from the fixed 1280x720 Android acceptance display.
        # Slider tracks: size y=430 bottom-left, opacity y=374, sensitivity y=318.
        tap(sock, 0, 804, 740, 430)
        tap(sock, 0, 805, 700, 374)
        tap(sock, 0, 806, 800, 318)
        edited = state(sock)
        assert edited.get("layoutEditorOpen"), edited
        assert edited.get("layoutSelectedSize", 0) > original["size"] + 0.05, edited
        assert edited.get("layoutSelectedOpacity", 0) > original["opacity"] + 0.05, edited
        assert edited.get("layoutSelectedSensitivity", 0) > original["sensitivity"] + 0.02, edited
        assert abs(edited["layoutAnchorX"] - original["x"]) > 0.01, edited

        # Cancel is a real touchscreen action and must roll back every live preview.
        tap(sock, 0, 807, 750, 210)
        cancelled = wait(sock, lambda q: not q.get("layoutEditorOpen"))
        assert near(cancelled["layoutSelectedSize"], original["size"]), cancelled
        assert near(cancelled["layoutSelectedOpacity"], original["opacity"]), cancelled
        assert near(cancelled["layoutSelectedSensitivity"], original["sensitivity"]), cancelled
        assert near(cancelled["layoutAnchorX"], original["x"]), cancelled
        assert near(cancelled["layoutAnchorY"], original["y"]), cancelled
        print("SHOUTER_HUD_CANCEL_ACCEPTED=" + json.dumps(cancelled, sort_keys=True), flush=True)

        # Repeat with new values and commit through the visible Save button.
        tap(sock, 0, 808, 1210, 654)
        wait(sock, lambda q: q.get("layoutEditorOpen"))
        tap(sock, 0, 809, 1120, 506)
        drag(sock, 0, 810, 1120, 506, 1150, 520)
        tap(sock, 0, 811, 720, 430)
        tap(sock, 0, 812, 650, 374)
        tap(sock, 0, 813, 760, 318)
        tap(sock, 0, 814, 530, 210)
        saved = wait(sock, lambda q: not q.get("layoutEditorOpen"))
        expected = {
            "size": saved["layoutSelectedSize"],
            "opacity": saved["layoutSelectedOpacity"],
            "sensitivity": saved["layoutSelectedSensitivity"],
            "x": saved["layoutAnchorX"],
            "y": saved["layoutAnchorY"],
        }
        assert not near(expected["size"], original["size"]), saved
        assert not near(expected["x"], original["x"]), saved

        # Force the settings singleton to reload from PlayerPrefs, proving persistence.
        command(sock, cmd="layout_reload")
        reloaded = state(sock)
        assert near(reloaded["layoutSelectedSize"], expected["size"]), reloaded
        assert near(reloaded["layoutSelectedOpacity"], expected["opacity"]), reloaded
        assert near(reloaded["layoutSelectedSensitivity"], expected["sensitivity"]), reloaded
        assert near(reloaded["layoutAnchorX"], expected["x"]), reloaded
        assert near(reloaded["layoutAnchorY"], expected["y"]), reloaded
        print("SHOUTER_HUD_SAVE_PERSISTENCE_ACCEPTED=" + json.dumps(reloaded, sort_keys=True), flush=True)

if __name__ == "__main__":
    main()
