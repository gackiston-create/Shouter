#!/usr/bin/env python3
"""Camera/weapon acceptance only; HUD layout and multi-touch are intentionally deferred."""
import json, math, socket, time
HOST, PORT = "127.0.0.1", 47621

def command(sock, **payload):
    sock.sendall((json.dumps(payload, separators=(",", ":")) + "\n").encode())
    data=bytearray()
    while not data.endswith(b"\n"):
        chunk=sock.recv(4096)
        if not chunk: raise RuntimeError("Unity camera bridge closed")
        data.extend(chunk)
    result=json.loads(data.decode())
    if result.get("ok") is False: raise RuntimeError(result.get("error","bridge command failed"))
    return result

def connect_bridge(timeout=35):
    deadline,error=time.monotonic()+timeout,None
    while time.monotonic()<deadline:
        try:
            sock=socket.create_connection((HOST,PORT),timeout=3); sock.settimeout(8); return sock
        except (OSError,TimeoutError) as exc: error=exc; time.sleep(0.5)
    raise RuntimeError(f"Camera bridge did not start: {error}")

def angle(a,b): return abs((a-b+180.0)%360.0-180.0)
def distance(a,b): return math.sqrt(sum((a[k]-b[k])**2 for k in ("playerX","playerY","playerZ")))
def require(ok,msg):
    if not ok: raise RuntimeError(msg)
def wait(sock,predicate,timeout=12,interval=0.12):
    deadline=time.monotonic()+timeout; state=command(sock,cmd="state")
    while not predicate(state) and time.monotonic()<deadline:
        time.sleep(interval); state=command(sock,cmd="state")
    return state
def sample_range(sock,field,count=12,delay=0.35):
    values=[]
    for _ in range(count):
        time.sleep(delay); values.append(float(command(sock,cmd="state").get(field,0)))
    return max(values)-min(values)

def main():
  with connect_bridge() as s:
    print("SHOUTER_CAMERA_BRIDGE_CONNECTED",flush=True)
    # The chest mount is spring-damped; wait for its measured world-space offset to settle
    # before asserting the authored 1.40 m / 0.10 m calibration.
    base=wait(s,lambda q: abs(q.get("cameraMountHeight",-1)-1.40)<=0.012 and
        abs(q.get("cameraMountForward",-1)-0.10)<=0.012,timeout=6)
    require(base.get("ready") and base.get("cameraChestMounted") and base.get("bodycamLensReady") and base.get("weaponPivotSibling") and base.get("lensTracksCameraMotion") and base.get("hasMuzzle"),f"Camera rig/lens/muzzle not ready: {base}")
    require(abs(base.get("cameraNearClip",0)-0.03)<=0.003 and abs(base.get("cameraFov",0)-70)<=1,f"Camera clip/FOV incorrect: {base}")
    require(1.35<=base.get("cameraMountHeight",-1)<=1.45 and
        0.08<=base.get("cameraMountForward",-1)<=0.12,f"Standing mount height/forward offset is not 1.40/0.10 m: {base}")
    require(1.75<=base.get("playerModelHeight",-1)<=1.85 and 1.75<=base.get("enemyModelHeight",-1)<=1.85,f"Humanoid scale is not 1.80 m: {base}")
    print("SHOUTER_CAMERA_INITIAL="+json.dumps(base,sort_keys=True),flush=True)

    # Hip yaw: gun leads, body/camera stay still until aim exceeds 5 degrees.
    command(s,cmd="look",x=30,y=0)
    small=wait(s,lambda q:abs(q.get("weaponAimYawOffset",0))>=2.7)
    require(angle(small["cameraYaw"],base["cameraYaw"])<=0.45 and angle(small["playerYaw"],base["playerYaw"])<=0.45 and angle(small["muzzleYaw"],base["muzzleYaw"])>=2.5,f"Hip dead zone did not keep camera still: {small}")
    command(s,cmd="look",x=40,y=0)
    large=wait(s,lambda q:angle(q["cameraYaw"],base["cameraYaw"])>=1.2 and abs(q.get("weaponAimYawOffset",99))<=5.2)
    require(angle(large["playerYaw"],base["playerYaw"])>=1.0 and angle(large["muzzleYaw"],base["muzzleYaw"])>=6.0,f"Camera/body did not follow after dead zone: {large}")
    print("SHOUTER_CAMERA_HIP_DEAD_ZONE="+json.dumps(large,sort_keys=True),flush=True)
    # Returning the gun to the old world aim leaves the camera inside its dead zone.
    command(s,cmd="look",x=-70,y=0)
    settled=wait(s,lambda q:angle(q["muzzleYaw"],base["muzzleYaw"])<0.65 and
        -2.8<=q.get("weaponAimYawOffset",99)<=-1.8 and
        1.2<=angle(q["cameraYaw"],base["cameraYaw"])<=3.3)
    require(-2.8<=settled.get("weaponAimYawOffset",99)<=-1.8,f"Camera did not retain the intended dead-zone lag: {settled}")
    command(s,cmd="look",x=-48,y=0)
    wait(s,lambda q:angle(q["cameraYaw"],base["cameraYaw"])<0.55 and q.get("weaponAimYawOffset",-99)<-4.7)
    command(s,cmd="look",x=48,y=0)
    wait(s,lambda q:abs(q.get("weaponAimYawOffset",99))<0.25 and angle(q["cameraYaw"],base["cameraYaw"])<0.55)

    # Hip pitch ±3 degrees, then ADS ±1 degree.
    command(s,cmd="look",x=0,y=-30)
    ps=wait(s,lambda q:abs(q.get("weaponAimPitchOffset",0))>=2.6)
    require(abs(ps.get("cameraPitch",99))<=0.5 and abs(ps.get("muzzleCameraAlignmentDegrees",0))>=2.4,f"Hip pitch dead zone failed: {ps}")
    command(s,cmd="look",x=0,y=-40)
    pl=wait(s,lambda q:q.get("cameraPitch",0)>=3.5)
    require(3.5<=pl.get("cameraPitch",0)<=5.8 and abs(pl.get("weaponAimPitchOffset",99))<=3.2,f"Pitch camera follow failed: {pl}")
    command(s,cmd="look",x=0,y=70)
    wait(s,lambda q:abs(q.get("cameraPitch",99))<0.5 and abs(q.get("weaponAimPitchOffset",99))<0.25)
    command(s,cmd="ads",enabled=True)
    ads=wait(s,lambda q:q.get("aiming") and q.get("cameraFov",70)<=61.5 and q.get("hasSightAlignmentPoint") and 0<=q.get("sightAlignmentErrorDegrees",-1)<=1.5)
    require(ads.get("aiming") and ads.get("sightAlignmentErrorDegrees",99)<=1.5,f"ADS/sight alignment failed: {ads}")
    command(s,cmd="look",x=10,y=0)
    ads_small=wait(s,lambda q:abs(q.get("weaponAimYawOffset",0))>=0.8 and angle(q["playerYaw"],ads["playerYaw"])>=0.015)
    require(abs(ads_small.get("weaponAimYawOffset",99))<=1.1,f"ADS 1-degree dead zone failed: {ads_small}")
    command(s,cmd="look",x=-10,y=0); wait(s,lambda q:abs(q.get("weaponAimYawOffset",99))<0.2)
    command(s,cmd="ads",enabled=False); wait(s,lambda q:not q.get("aiming") and q.get("cameraFov",0)>=68)

    command(s,cmd="comfort",x=0); zero=sample_range(s,"cameraMotionLocalY")
    require(zero<=0.0015,f"Comfort 0 did not suppress breathing: {zero:.5f}")
    command(s,cmd="comfort",x=1); full=sample_range(s,"cameraMotionLocalY")
    require(full>=0.001,f"Comfort 1 did not restore breathing: {full:.5f}")
    print(f"SHOUTER_CAMERA_COMFORT zero={zero:.5f} full={full:.5f}",flush=True)

    deltas={}
    for fps in (30,60):
        command(s,cmd="target_fps",x=fps); state=wait(s,lambda q:q.get("targetFrameRate")==fps)
        before=state["muzzleYaw"]; command(s,cmd="look",x=20,y=0)
        moved=wait(s,lambda q:abs(q.get("weaponAimYawOffset",0))>=1.8); deltas[fps]=angle(moved["muzzleYaw"],before)
        command(s,cmd="look",x=-20,y=0); wait(s,lambda q:abs(q.get("weaponAimYawOffset",99))<0.2)
    require(abs(deltas[30]-deltas[60])<=0.55,f"30/60 FPS aim differs: {deltas}")
    print("SHOUTER_CAMERA_FRAME_RATE_AIM="+json.dumps(deltas),flush=True)

    start=command(s,cmd="state"); command(s,cmd="move",x=0,y=1)
    movement_samples=[]
    for _ in range(12):
        time.sleep(0.25); movement_samples.append(command(s,cmd="state"))
    command(s,cmd="stop"); moved=wait(s,lambda q:distance(start,q)>=1 and
        q.get("chestFollowError",99)<=0.06 and q.get("chestRotationErrorDegrees",99)<=3.0,timeout=10)
    ys=[q.get("cameraMotionLocalY",0) for q in movement_samples]
    xs=[q.get("cameraMotionLocalX",0) for q in movement_samples]
    rolls=[abs(q.get("cameraMotionLocalRoll",0)) for q in movement_samples]
    require(moved.get("footBonesReady") and moved.get("footContactCount",0)>=1 and
        moved.get("chestFollowError",99)<=0.06 and moved.get("chestRotationErrorDegrees",99)<=3.0 and
        1.35<=moved.get("cameraMountHeight",-1)<=1.45,
        f"Foot contacts/chest mount failed: {moved}")
    require(max(ys)-min(ys)>=0.01 and max(xs)-min(xs)>=0.004 and max(rolls)>=0.2,
        f"Real foot-contact camera impulses were not visible: y={max(ys)-min(ys):.4f}, x={max(xs)-min(xs):.4f}, roll={max(rolls):.3f}")
    print("SHOUTER_CAMERA_FOOT_CONTACTS="+json.dumps({"state":moved,"yRange":max(ys)-min(ys),
        "xRange":max(xs)-min(xs),"rollPeak":max(rolls)},sort_keys=True),flush=True)

    # Strafe roll is deliberately subtle and capped at two degrees.
    command(s,cmd="move",x=1,y=0); strafe_samples=[]
    for _ in range(8):
        time.sleep(0.1); strafe_samples.append(command(s,cmd="state"))
    command(s,cmd="stop")
    strafe_roll=max(abs(q.get("cameraMotionLocalRoll",0)) for q in strafe_samples)
    require(0.5<=strafe_roll<=3.0,f"Strafe camera roll outside the v7 subtle range: {strafe_roll:.3f} degrees")

    landing_base=command(s,cmd="state"); command(s,cmd="teleport",x=0,y=1.15,z=-10.5,yaw=0)
    samples=[]; deadline=time.monotonic()+2.5
    while time.monotonic()<deadline: samples.append(command(s,cmd="state")); time.sleep(0.015)
    dip=min((q.get("cameraMotionLocalY",0) for q in samples),default=0)-landing_base.get("cameraMotionLocalY",0)
    require(dip<=-0.04,f"Landing camera dip too small for the 6 cm impulse: {dip:.4f} m")
    print(f"SHOUTER_CAMERA_LANDING_DIP={dip:.4f}",flush=True)

    command(s,cmd="crouch",enabled=True); crouch=wait(s,lambda q:0.92<=q.get("cameraMountHeight",-1)<=1.08)
    require(0.92<=crouch.get("cameraMountHeight",-1)<=1.08 and
        crouch.get("chestFollowError",99)<=0.06 and crouch.get("chestRotationErrorDegrees",99)<=3.0,
        f"Crouch mount must stay chest-bound at 1.00 m: {crouch}")
    command(s,cmd="crouch",enabled=False); wait(s,lambda q:1.35<=q.get("cameraMountHeight",-1)<=1.45)
    lean_base=command(s,cmd="state").get("cameraMotionLocalX",0)
    command(s,cmd="lean",x=1); right=wait(s,lambda q:q.get("leanAmount",0)>=0.85 and
        abs(q.get("cameraMotionLocalRoll",0))>=9 and q.get("cameraMotionLocalX",0)-lean_base>=0.18)
    command(s,cmd="lean",x=-1); left=wait(s,lambda q:q.get("leanAmount",0)<=-0.85 and
        abs(q.get("cameraMotionLocalRoll",0))>=9 and q.get("cameraMotionLocalX",0)-lean_base<=-0.18)
    require(right.get("leanAmount",0)>=0.85 and left.get("leanAmount",0)<=-0.85 and
        right.get("cameraMotionLocalX",0)-lean_base>=0.18 and left.get("cameraMotionLocalX",0)-lean_base<=-0.18,
        f"Lean ±15 degrees/0.25 m failed: {right}, {left}")
    command(s,cmd="lean",x=0); wait(s,lambda q:abs(q.get("leanAmount",99))<0.1)
    command(s,cmd="teleport",x=13.5,y=0,z=-10.5,yaw=0); command(s,cmd="lean",x=1)
    blocked_values=[]
    for _ in range(8): time.sleep(0.1); blocked_values.append(command(s,cmd="state").get("leanAmount",99))
    require(max(abs(v) for v in blocked_values)<0.2,f"Wall did not block lean: {blocked_values}")
    command(s,cmd="lean",x=0); command(s,cmd="teleport",x=0,y=0,z=-10.5,yaw=0)

    def fire_and_measure(fps):
        command(s,cmd="target_fps",x=fps)
        before=command(s,cmd="state"); command(s,cmd="fire")
        shot=wait(s,lambda q:q.get("magazine",before["magazine"])<before["magazine"],timeout=4,interval=0.01)
        require(shot.get("lastShotMuzzleOriginError",99)<=0.001 and
            0<=shot.get("lastShotMuzzleDirectionErrorDegrees",99)<=0.5,f"{fps} FPS shot was not muzzle-directed: {shot}")
        require(shot.get("enemyHealth",before["enemyHealth"])<before["enemyHealth"],f"{fps} FPS muzzle shot missed: {shot}")
        samples=[shot]; deadline=time.monotonic()+0.6
        while time.monotonic()<deadline and samples[-1].get("timeSinceLastShot",0)<0.15:
            time.sleep(0.005); samples.append(command(s,cmd="state"))
        require(samples[-1].get("timeSinceLastShot",0)>=0.15 and not samples[-1].get("cameraKickPending",True),
            f"{fps} FPS delayed camera kick did not complete: {samples[-1]}")
        pitch_peak=max(abs(q.get("weaponRecoilPitch",0)) for q in samples)
        position_peak=max(abs(q.get("weaponRecoilPositionZ",0)) for q in samples)
        camera_peak=max(abs(q.get("cameraKickPitch",0)) for q in samples)
        require(2.4<=pitch_peak<=3.5 and 0.025<=position_peak<=0.04 and 0.7<=camera_peak<=1.6,
            f"{fps} FPS recoil impulse outside the 3 degree/3 cm/1.2 degree target: pitch={pitch_peak:.3f}, position={position_peak:.4f}, camera={camera_peak:.3f}")
        return {"fps":fps,"pitchPeak":pitch_peak,"positionPeak":position_peak,
            "cameraKickPeak":camera_peak,"final":samples[-1]}

    recoil30=fire_and_measure(30)
    command(s,cmd="reload"); wait(s,lambda q:not q.get("reloading") and q.get("magazine",0)==30,timeout=8)
    recoil60=fire_and_measure(60)
    require(abs(recoil30["pitchPeak"]-recoil60["pitchPeak"])<=0.55 and
        abs(recoil30["positionPeak"]-recoil60["positionPeak"])<=0.006 and
        abs(recoil30["cameraKickPeak"]-recoil60["cameraKickPeak"])<=0.25,
        f"Rifle recoil changed between 30/60 FPS: {recoil30}, {recoil60}")
    print("SHOUTER_CAMERA_MUZZLE_RECOIL="+json.dumps({"30fps":recoil30,"60fps":recoil60},sort_keys=True),flush=True)

    command(s,cmd="teleport",x=0,y=0,z=13.1,yaw=0); near=wait(s,lambda q:q.get("wallBlend",0)>=0.5)
    require(near.get("wallBlend",0)>=0.5,f"Wall low-ready failed: {near}")
    command(s,cmd="teleport",x=0,y=0,z=-10.5,yaw=0); wait(s,lambda q:q.get("wallBlend",1)<=0.2)
    command(s,cmd="kill_player")
    dead=wait(s,lambda q:q.get("recordingStopped") and q.get("deathSequenceStarted") and q.get("deathCameraDetached") and q.get("deathCameraFallDistance",0)>0.08,timeout=16)
    require(dead.get("recordingStopped") and dead.get("deathCameraDetached") and
        dead.get("deathCameraStatic") and abs(dead.get("deathCameraMass",-1)-1.0)<=0.05 and
        dead.get("deathSequenceElapsed",0)>=2.0 and dead.get("deathCameraFallDistance",0)>0.08,
        f"Death camera 1 kg fall/2 s hold/static/REC STOPPED failed: {dead}")
    print("SHOUTER_CAMERA_DEATH="+json.dumps(dead,sort_keys=True),flush=True)
    print("SHOUTER_CAMERA_ACCEPTANCE=PASSED",flush=True)

if __name__=="__main__": main()
