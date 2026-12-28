#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class ShouterTestBridge : MonoBehaviour
    {
        private const int Port = 47621;
        private readonly ConcurrentQueue<BridgeRequest> requests = new ConcurrentQueue<BridgeRequest>();
        private TcpListener listener;
        private Thread serverThread;
        private volatile bool stopping;
        private FirstPersonExplorer player;
        private PlayerVitals vitals;
        private WeaponController weapon;
        private Camera playerCamera;
        private BodycamCameraEffects cameraEffects;
        private BodycamLensDriver lensDriver;
        private TouchInputBridge touchInput;
        private ShootingRangeSession rangeSession;
        private Touchscreen virtualTouchscreen;
        private CombatTarget enemy;
        private Transform playerModel;
        private Transform enemyModel;
        private Renderer[] playerModelRenderers = Array.Empty<Renderer>();
        private Renderer[] enemyModelRenderers = Array.Empty<Renderer>();
        private bool hasAutomationAimOverride;
        private bool automationAimOverride;

        public bool HasAutomationAimOverride => hasAutomationAimOverride;

        [Serializable] private sealed class BridgeCommand
        {
            public string cmd;
            public float x;
            public float y;
            public float z;
            public float yaw;
            public int touchId;
            public int slot;
            public string phase;
            public string control;
            public float dx;
            public float dy;
            public float sizeDelta;
            public float opacityDelta;
            public bool enabled;
        }

        [Serializable] private sealed class BridgeState
        {
            public bool ready;
            public float playerX, playerY, playerZ;
            public float playerYaw, cameraYaw, cameraYawOffset, cameraPitch;
            public float weaponAimYawOffset, weaponAimPitchOffset;
            public float muzzleYaw, muzzlePitch, muzzleCameraAlignmentDegrees;
            public float lastShotMuzzleDirectionErrorDegrees, lastShotMuzzleOriginError, timeSinceLastShot;
            public float weaponRecoilPitch, weaponRecoilPositionZ, cameraKickPitch;
            public float cameraFov;
            public float cameraNearClip;
            public float sightAlignmentErrorDegrees;
            public bool hasSightAlignmentPoint;
            public float cameraHeight, cameraMountHeight, cameraMountForward, cameraShakeComfort;
            public float leanAmount;
            public float playerModelHeight, enemyModelHeight, playerModelScale, enemyModelScale;
            public bool isGrounded;
            public int targetFrameRate;
            public float cameraMotionLocalX;
            public float cameraMotionLocalY;
            public float cameraMotionLocalRoll;
            public bool cameraChestMounted;
            public bool bodycamLensReady;
            public bool lensTracksCameraMotion, hasMuzzle, cameraKickPending;
            public float lensYawRate;
            public bool deathSequenceStarted;
            public bool deathCameraDetached;
            public float deathCameraFallDistance, deathCameraMass, deathSequenceElapsed;
            public bool deathCameraStatic;
            public float chestRotationErrorDegrees;
            public float chestFollowError;
            public int footContactCount;
            public bool footBonesReady;
            public bool animatorIsHuman;
            public float animatorMoveSpeed;
            public int animatorCullingMode;
            public float leftFootHeight, rightFootHeight;
            public float leftFootVerticalSpeed, rightFootVerticalSpeed;
            public bool leftFootGrounded, rightFootGrounded;
            public bool weaponPivotSibling;
            public float wallBlend;
            public bool recordingStopped;
            public int touchOwners;
            public int activeFireTouches;
            public int activeAdsTouches;
            public bool moveTouchActive;
            public int activeSprintTouches;
            public int activeLeanLeftTouches;
            public int activeLeanRightTouches;
            public bool rangeActive;
            public int rangeTargetCount;
            public bool layoutEditorOpen;
            public float layoutSelectedSize;
            public float layoutSelectedOpacity;
            public float layoutSelectedSensitivity;
            public float layoutSelectedAlpha;
            public string layoutSelectedControl;
            public float layoutAnchorX;
            public float layoutAnchorY;
            public int screenWidth;
            public int screenHeight;
            public bool aiming;
            public float health, maxHealth;
            public int magazine, reserveAmmo;
            public bool reloading;
            public float enemyHealth;
            public bool enemyDefeated;
            public bool enemyRagdollBuilt, enemyRagdollActive;
            public bool weaponHandIkBound, weaponHandTargetsReady;
            public float leftHandIkError, rightHandIkError, weaponSprintPoseBlend;
            public int enemyRagdollBodyCount;
            public float enemyRootScaleX, enemyRootScaleY, enemyRootScaleZ;
            public float fps;
        }

        private sealed class BridgeRequest
        {
            public string command;
            public string response;
            public readonly ManualResetEventSlim completed = new ManualResetEventSlim(false);
        }

        private void Awake()
        {
            player = GetComponent<FirstPersonExplorer>();
            vitals = GetComponent<PlayerVitals>();
            playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera) weapon = playerCamera.GetComponent<WeaponController>();
            cameraEffects = playerCamera ? playerCamera.GetComponent<BodycamCameraEffects>() : null;
            lensDriver = playerCamera ? playerCamera.GetComponent<BodycamLensDriver>() : null;
            touchInput = GetComponent<TouchInputBridge>();
            rangeSession = GetComponent<ShootingRangeSession>();
            if (vitals) vitals.SetAutomationInvulnerable(true);
            playerModel = player.transform.Find("Player Field Operator Model");
            if (playerModel) playerModelRenderers = playerModel.GetComponentsInChildren<Renderer>(true);
            enemy = FindFirstObjectByType<CombatTarget>();
            if (enemy)
            {
                enemyModel = enemy.transform.Find("Field Operator Model");
                if (enemyModel) enemyModelRenderers = enemyModel.GetComponentsInChildren<Renderer>(true);
            }
            listener = new TcpListener(IPAddress.Loopback, Port);
            listener.Start(1);
            serverThread = new Thread(ServerLoop) { IsBackground = true, Name = "Shouter automation bridge" };
            serverThread.Start();
            Debug.Log("SHOUTER_AUTOMATION_BRIDGE_READY port=" + Port);
        }

        private void Update()
        {
            while (requests.TryDequeue(out BridgeRequest request))
            {
                try { request.response = Execute(request.command); }
                catch (Exception exception)
                {
                    request.response = "{\"ok\":false,\"error\":" + Quote(exception.Message) + "}";
                }
                finally { request.completed.Set(); }
            }
        }

        private void ServerLoop()
        {
            while (!stopping)
            {
                try
                {
                    using (TcpClient client = listener.AcceptTcpClient())
                    using (NetworkStream stream = client.GetStream())
                    using (var reader = new StreamReader(stream))
                    using (var writer = new StreamWriter(stream) { AutoFlush = true })
                    {
                        client.ReceiveTimeout = 5000;
                        client.SendTimeout = 5000;
                        string line;
                        while (!stopping && (line = reader.ReadLine()) != null)
                        {
                            var request = new BridgeRequest { command = line };
                            requests.Enqueue(request);
                            if (!request.completed.Wait(3000))
                                writer.WriteLine("{\"ok\":false,\"error\":\"main-thread-timeout\"}");
                            else
                                writer.WriteLine(request.response);
                        }
                    }
                }
                catch (SocketException) { if (!stopping) Thread.Sleep(100); }
                catch (IOException) { if (!stopping) Thread.Sleep(50); }
                catch (ObjectDisposedException) { break; }
            }
        }

        private string Execute(string json)
        {
            BridgeCommand command = JsonUtility.FromJson<BridgeCommand>(json);
            if (command == null || string.IsNullOrWhiteSpace(command.cmd))
                return "{\"ok\":false,\"error\":\"invalid-command\"}";

            switch (command.cmd)
            {
                case "state":
                    return JsonUtility.ToJson(CaptureState());
                case "move":
                    player.SetMoveInput(new Vector2(command.x, command.y));
                    return "{\"ok\":true}";
                case "look":
                    player.AddLookInput(new Vector2(command.x, command.y));
                    return "{\"ok\":true}";
                case "crouch":
                    player.SetCrouchInput(command.enabled);
                    return "{\"ok\":true}";
                case "sprint":
                    player.SetSprintInput(command.enabled);
                    return "{\"ok\":true}";
                case "lean":
                    player.SetLeanInput(command.x);
                    return "{\"ok\":true}";
                case "comfort":
                    cameraEffects.SetCameraShakeComfort(command.x);
                    return "{\"ok\":true}";
                case "target_fps":
                    Application.targetFrameRate = Mathf.Clamp(Mathf.RoundToInt(command.x), 15, 120);
                    QualitySettings.vSyncCount = 0;
                    return "{\"ok\":true}";
                case "ads":
                    automationAimOverride = command.enabled;
                    hasAutomationAimOverride = command.enabled;
                    weapon.SetAimingInput(automationAimOverride);
                    return "{\"ok\":true}";
                case "fire":
                    weapon.RequestFire();
                    return "{\"ok\":true}";
                case "reload":
                    weapon.RequestReload();
                    return "{\"ok\":true}";
                case "teleport":
                    player.transform.SetPositionAndRotation(new Vector3(command.x, command.y, command.z),
                        Quaternion.Euler(0f, command.yaw, 0f));
                    player.SetMoveInput(Vector2.zero);
                    player.SetSprintInput(false);
                    player.SetCrouchInput(false);
                    player.SetLeanInput(0f);
                    return "{\"ok\":true}";
                case "kill_player":
                    vitals.SetAutomationInvulnerable(false);
                    vitals.ApplyDamage(vitals.MaximumHealth);
                    return "{\"ok\":true}";
                case "kill_enemy":
                    if (enemy) enemy.ApplyDamage(1000f, enemy.transform.position + Vector3.up * 1.1f, enemy.transform.forward);
                    return "{\"ok\":true}";
                case "layout_adjust":
                    TouchHudLayout.AdjustSelectedForTest(command.sizeDelta, command.opacityDelta);
                    return "{\"ok\":true}";
                case "layout_select":
                    TouchHudLayout.SelectForTest((TouchHudLayout.ControlId)Enum.Parse(
                        typeof(TouchHudLayout.ControlId), command.control, true));
                    return "{\"ok\":true}";
                case "layout_move":
                    TouchHudLayout.MoveSelectedForTest(new Vector2(command.x, command.y));
                    return "{\"ok\":true}";
                case "layout_toggle":
                    TouchHudLayout.ToggleEditor();
                    return "{\"ok\":true}";
                case "layout_save":
                    TouchHudLayout.SaveEditor();
                    return "{\"ok\":true}";
                case "layout_cancel":
                    TouchHudLayout.CancelEditor();
                    return "{\"ok\":true}";
                case "layout_sensitivity":
                    TouchHudLayout.SetSensitivity(command.x);
                    return "{\"ok\":true}";
                case "layout_reload":
                    TouchHudLayout.ReloadForTest();
                    return "{\"ok\":true}";
                case "range_begin":
                    rangeSession.Begin();
                    return "{\"ok\":true}";
                case "range_return":
                    rangeSession.ReturnToEditor();
                    return "{\"ok\":true}";
                case "touch":
                    QueueVirtualTouch(command);
                    return "{\"ok\":true}";
                case "stop":
                    player.SetMoveInput(Vector2.zero);
                    player.SetSprintInput(false);
                    player.SetCrouchInput(false);
                    player.SetLeanInput(0f);
                    return "{\"ok\":true}";
                default:
                    return "{\"ok\":false,\"error\":\"unknown-command\"}";
            }
        }

        private void QueueVirtualTouch(BridgeCommand command)
        {
            if (virtualTouchscreen == null || !virtualTouchscreen.added)
                virtualTouchscreen = InputSystem.AddDevice<Touchscreen>("ShouterTestVirtualTouchscreen");
            if (command.slot < 0 || command.slot >= virtualTouchscreen.touches.Count)
                throw new ArgumentOutOfRangeException(nameof(command.slot), "Virtual touch slot is outside the touchscreen range.");
            if (string.IsNullOrWhiteSpace(command.phase))
                throw new ArgumentException("A virtual touch phase is required.");
            UnityEngine.InputSystem.TouchPhase phase = (UnityEngine.InputSystem.TouchPhase)Enum.Parse(typeof(UnityEngine.InputSystem.TouchPhase), command.phase, true);
            var control = virtualTouchscreen.touches[command.slot];
            InputSystem.QueueDeltaStateEvent(control.touchId, command.touchId);
            InputSystem.QueueDeltaStateEvent(control.position, new Vector2(command.x, command.y));
            InputSystem.QueueDeltaStateEvent(control.delta, new Vector2(command.dx, command.dy));
            InputSystem.QueueDeltaStateEvent(control.phase, (byte)phase);
            InputSystem.QueueDeltaStateEvent(control.press,
                phase == UnityEngine.InputSystem.TouchPhase.Ended || phase == UnityEngine.InputSystem.TouchPhase.Canceled ? 0f : 1f);
        }

        private BridgeState CaptureState()
        {
            if (!enemy) enemy = FindFirstObjectByType<CombatTarget>();
            if (enemy && !enemyModel)
            {
                enemyModel = enemy.transform.Find("Field Operator Model");
                if (enemyModel) enemyModelRenderers = enemyModel.GetComponentsInChildren<Renderer>(true);
            }
            return new BridgeState
            {
                ready = player && vitals && weapon && enemy && playerCamera,
                playerX = player.transform.position.x,
                playerY = player.transform.position.y,
                playerZ = player.transform.position.z,
                playerYaw = player.transform.eulerAngles.y,
                cameraYaw = playerCamera ? playerCamera.transform.eulerAngles.y : 0f,
                cameraYawOffset = player.CameraYawOffset,
                cameraPitch = player.CameraPitch,
                weaponAimYawOffset = player.WeaponAimYawOffset,
                weaponAimPitchOffset = player.WeaponAimPitchOffset,
                muzzleYaw = weapon ? weapon.MuzzleYaw : 0f,
                muzzlePitch = weapon ? weapon.MuzzlePitch : 0f,
                muzzleCameraAlignmentDegrees = weapon ? weapon.MuzzleCameraAlignmentDegrees : -1f,
                lastShotMuzzleDirectionErrorDegrees = weapon ? weapon.LastShotMuzzleDirectionErrorDegrees : -1f,
                lastShotMuzzleOriginError = weapon ? weapon.LastShotMuzzleOriginError : -1f,
                timeSinceLastShot = weapon ? weapon.TimeSinceLastShot : -1f,
                weaponRecoilPitch = weapon ? weapon.WeaponRecoilPitch : 0f,
                weaponRecoilPositionZ = weapon ? weapon.WeaponRecoilPositionZ : 0f,
                cameraKickPitch = weapon ? weapon.CameraKickPitch : 0f,
                cameraKickPending = weapon && weapon.CameraKickPending,
                cameraFov = playerCamera ? playerCamera.fieldOfView : 0f,
                cameraNearClip = playerCamera ? playerCamera.nearClipPlane : 0f,
                sightAlignmentErrorDegrees = weapon ? weapon.SightAlignmentErrorDegrees : -1f,
                hasSightAlignmentPoint = weapon && weapon.HasSightAlignmentPoint,
                cameraHeight = player ? player.CameraHeight : 0f,
                cameraMountHeight = cameraEffects ? cameraEffects.CameraMountHeight : -1f,
                cameraMountForward = cameraEffects ? cameraEffects.CameraMountForward : -1f,
                cameraShakeComfort = cameraEffects ? cameraEffects.CameraShakeComfort : -1f,
                leanAmount = player ? player.LeanAmount : 0f,
                playerModelHeight = MeasureRendererHeight(playerModelRenderers),
                enemyModelHeight = MeasureRendererHeight(enemyModelRenderers),
                playerModelScale = playerModel ? playerModel.lossyScale.x : 0f,
                enemyModelScale = enemyModel ? enemyModel.lossyScale.x : 0f,
                isGrounded = player && player.IsGrounded,
                targetFrameRate = Application.targetFrameRate,
                cameraMotionLocalX = cameraEffects ? cameraEffects.CameraMotionLocalPosition.x : 0f,
                cameraMotionLocalY = cameraEffects ? cameraEffects.CameraMotionLocalPosition.y : 0f,
                cameraMotionLocalRoll = cameraEffects ? cameraEffects.CameraMotionLocalRoll : 0f,
                cameraChestMounted = cameraEffects && cameraEffects.HasChestMount,
                bodycamLensReady = lensDriver && lensDriver.enabled,
                lensTracksCameraMotion = lensDriver && lensDriver.TracksCameraMotion,
                lensYawRate = lensDriver ? lensDriver.YawRateDegreesPerSecond : 0f,
                hasMuzzle = weapon && weapon.HasMuzzle,
                deathSequenceStarted = cameraEffects && cameraEffects.DeathSequenceStarted,
                deathCameraDetached = cameraEffects && cameraEffects.DeathCameraDetached,
                deathCameraFallDistance = cameraEffects ? cameraEffects.DeathCameraFallDistance : 0f,
                deathCameraMass = cameraEffects ? cameraEffects.DeathCameraMass : -1f,
                deathCameraStatic = cameraEffects && cameraEffects.DeathCameraStatic,
                deathSequenceElapsed = cameraEffects ? cameraEffects.DeathSequenceElapsed : -1f,
                chestRotationErrorDegrees = cameraEffects ? cameraEffects.ChestRotationErrorDegrees : -1f,
                chestFollowError = cameraEffects ? cameraEffects.ChestFollowError : -1f,
                footContactCount = cameraEffects ? cameraEffects.FootContactCount : 0,
                footBonesReady = cameraEffects && cameraEffects.FootBonesReady,
                animatorIsHuman = cameraEffects && cameraEffects.AnimatorIsHuman,
                animatorMoveSpeed = cameraEffects ? cameraEffects.AnimatorMoveSpeed : -1f,
                animatorCullingMode = cameraEffects ? cameraEffects.AnimatorCullingModeValue : -1,
                leftFootHeight = cameraEffects ? cameraEffects.LeftFootHeight : -1f,
                rightFootHeight = cameraEffects ? cameraEffects.RightFootHeight : -1f,
                leftFootVerticalSpeed = cameraEffects ? cameraEffects.LeftFootVerticalSpeed : 0f,
                rightFootVerticalSpeed = cameraEffects ? cameraEffects.RightFootVerticalSpeed : 0f,
                leftFootGrounded = cameraEffects && cameraEffects.LeftFootGrounded,
                rightFootGrounded = cameraEffects && cameraEffects.RightFootGrounded,
                weaponPivotSibling = weapon && weapon.HasSiblingWeaponPivot,
                wallBlend = weapon ? weapon.WallProximityBlend : 0f,
                recordingStopped = cameraEffects && cameraEffects.RecordingStopped,
                touchOwners = touchInput ? touchInput.OwnedTouchCount : 0,
                activeFireTouches = touchInput ? touchInput.ActiveFireTouchCount : 0,
                activeAdsTouches = touchInput ? touchInput.ActiveAdsTouchCount : 0,
                moveTouchActive = touchInput && touchInput.HasMoveTouch,
                activeSprintTouches = touchInput ? touchInput.ActiveSprintTouchCount : 0,
                activeLeanLeftTouches = touchInput ? touchInput.ActiveLeanLeftTouchCount : 0,
                activeLeanRightTouches = touchInput ? touchInput.ActiveLeanRightTouchCount : 0,
                rangeActive = rangeSession && rangeSession.IsActive,
                rangeTargetCount = rangeSession ? rangeSession.TargetCount : 0,
                layoutEditorOpen = TouchHudLayout.EditorOpen,
                layoutSelectedSize = TouchHudLayout.SelectedSize,
                layoutSelectedOpacity = TouchHudLayout.SelectedOpacity,
                layoutSelectedSensitivity = TouchHudLayout.SelectedSensitivity,
                layoutSelectedAlpha = TouchHudLayout.SelectedAlpha,
                layoutSelectedControl = TouchHudLayout.SelectedControlName,
                layoutAnchorX = TouchHudLayout.SelectedAnchor.x,
                layoutAnchorY = TouchHudLayout.SelectedAnchor.y,
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                aiming = weapon && weapon.IsAiming,
                health = vitals.Health,
                maxHealth = vitals.MaximumHealth,
                magazine = weapon.Magazine,
                reserveAmmo = weapon.ReserveAmmo,
                reloading = weapon.IsReloading,
                enemyHealth = enemy ? enemy.Health : 0f,
                enemyDefeated = enemy && enemy.IsDefeated,
                enemyRagdollBuilt = enemy && enemy.GetComponent<HumanoidRagdoll>() && enemy.GetComponent<HumanoidRagdoll>().IsBuilt,
                enemyRagdollActive = enemy && enemy.GetComponent<HumanoidRagdoll>() && enemy.GetComponent<HumanoidRagdoll>().IsActive,
                enemyRagdollBodyCount = enemy && enemy.GetComponent<HumanoidRagdoll>() ? enemy.GetComponent<HumanoidRagdoll>().BodyCount : 0,
                weaponHandIkBound = UnityEngine.Object.FindFirstObjectByType<WeaponHandIK>() && UnityEngine.Object.FindFirstObjectByType<WeaponHandIK>().IsBound,
                weaponHandTargetsReady = weapon && weapon.HasBothHandTargets,
                leftHandIkError = UnityEngine.Object.FindFirstObjectByType<WeaponHandIK>() ? UnityEngine.Object.FindFirstObjectByType<WeaponHandIK>().LeftHandPositionError : -1f,
                rightHandIkError = UnityEngine.Object.FindFirstObjectByType<WeaponHandIK>() ? UnityEngine.Object.FindFirstObjectByType<WeaponHandIK>().RightHandPositionError : -1f,
                weaponSprintPoseBlend = weapon ? weapon.SprintPoseBlend : 0f,
                enemyRootScaleX = enemy ? enemy.transform.localScale.x : 0f,
                enemyRootScaleY = enemy ? enemy.transform.localScale.y : 0f,
                enemyRootScaleZ = enemy ? enemy.transform.localScale.z : 0f,
                fps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f)
            };
        }

        private static float MeasureRendererHeight(Renderer[] renderers)
        {
            if (renderers == null || renderers.Length == 0 || !renderers[0]) return -1f;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                if (renderers[i]) bounds.Encapsulate(renderers[i].bounds);
            return bounds.size.y;
        }

        private static string Quote(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\\", "\\\\").Replace("\"", "\\\"")
                .Replace("\n", "\\n").Replace("\r", "\\r") + "\"";
        }

        private void OnDestroy()
        {
            stopping = true;
            if (listener != null) listener.Stop();
            if (serverThread != null && serverThread.IsAlive) serverThread.Join(500);
            if (virtualTouchscreen != null && virtualTouchscreen.added) InputSystem.RemoveDevice(virtualTouchscreen);
            Debug.Log("SHOUTER_AUTOMATION_BRIDGE_STOPPED");
        }
    }
}
#endif
