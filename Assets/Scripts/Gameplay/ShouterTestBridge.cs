#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using UnityEngine;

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
        private CombatTarget enemy;
        private bool hasAutomationAimOverride;
        private bool automationAimOverride;

        [Serializable] private sealed class BridgeCommand
        {
            public string cmd;
            public float x;
            public float y;
            public bool enabled;
        }

        [Serializable] private sealed class BridgeState
        {
            public bool ready;
            public float playerX, playerY, playerZ;
            public float playerYaw, cameraPitch;
            public float cameraFov;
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
            enemy = FindFirstObjectByType<CombatTarget>();
            listener = new TcpListener(IPAddress.Loopback, Port);
            listener.Start(1);
            serverThread = new Thread(ServerLoop) { IsBackground = true, Name = "Shouter automation bridge" };
            serverThread.Start();
            Debug.Log("SHOUTER_AUTOMATION_BRIDGE_READY port=" + Port);
        }

        private void LateUpdate()
        {
            // Reapply explicit automation input after legacy OnGUI button handling.
            if (hasAutomationAimOverride && weapon)
                weapon.SetAimingInput(automationAimOverride);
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
                    hasAutomationAimOverride = true;
                    weapon.SetAimingInput(automationAimOverride);
                    return "{\"ok\":true}";
                case "fire":
                    weapon.RequestFire();
                    return "{\"ok\":true}";
                case "reload":
                    weapon.RequestReload();
                    return "{\"ok\":true}";
                case "stop":
                    player.SetMoveInput(Vector2.zero);
                    player.SetSprintInput(false);
                    return "{\"ok\":true}";
                default:
                    return "{\"ok\":false,\"error\":\"unknown-command\"}";
            }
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
                cameraPitch = player.CameraPitch,
                cameraFov = playerCamera ? playerCamera.fieldOfView : 0f,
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
            Debug.Log("SHOUTER_AUTOMATION_BRIDGE_STOPPED");
        }
    }
}
#endif
