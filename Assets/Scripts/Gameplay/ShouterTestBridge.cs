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
        private TouchInputBridge touchInput;
        private ShootingRangeSession rangeSession;
        private Touchscreen virtualTouchscreen;
        private CombatTarget enemy;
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
            public float cameraFov;
            public float cameraNearClip;
            public float sightAlignmentErrorDegrees;
            public bool hasSightAlignmentPoint;
            public float cameraHeight;
            public float leanAmount;
            public float cameraMotionLocalY;
            public float cameraMotionLocalRoll;
            public bool cameraChestMounted;
            public bool bodycamLensReady;
            public bool deathSequenceStarted;
            public bool deathCameraDetached;
            public float deathCameraFallDistance;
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
            touchInput = GetComponent<TouchInputBridge>();
            rangeSession = GetComponent<ShootingRangeSession>();
            if (vitals) vitals.SetAutomationInvulnerable(true);
            enemy = FindFirstObjectByType<CombatTarget>();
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
                    return "{\"ok\":true}";
                case "kill_player":
                    vitals.SetAutomationInvulnerable(false);
                    vitals.ApplyDamage(vitals.MaximumHealth);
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
                cameraFov = playerCamera ? playerCamera.fieldOfView : 0f,
                cameraNearClip = playerCamera ? playerCamera.nearClipPlane : 0f,
                sightAlignmentErrorDegrees = weapon ? weapon.SightAlignmentErrorDegrees : -1f,
                hasSightAlignmentPoint = weapon && weapon.HasSightAlignmentPoint,
                cameraHeight = player ? player.CameraHeight : 0f,
                leanAmount = player ? player.LeanAmount : 0f,
                cameraMotionLocalY = cameraEffects ? cameraEffects.CameraMotionLocalPosition.y : 0f,
                cameraMotionLocalRoll = cameraEffects ? cameraEffects.CameraMotionLocalRoll : 0f,
                cameraChestMounted = cameraEffects && cameraEffects.HasChestMount,
                bodycamLensReady = playerCamera && playerCamera.GetComponent<BodycamLensDriver>() &&
                    playerCamera.GetComponent<BodycamLensDriver>().enabled,
                deathSequenceStarted = cameraEffects && cameraEffects.DeathSequenceStarted,
                deathCameraDetached = cameraEffects && cameraEffects.DeathCameraDetached,
                deathCameraFallDistance = cameraEffects ? cameraEffects.DeathCameraFallDistance : 0f,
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
                fps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f)
            };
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
