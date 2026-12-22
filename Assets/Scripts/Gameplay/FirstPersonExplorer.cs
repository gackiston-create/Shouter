using UnityEngine;

namespace Shouter.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonExplorer : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 4.8f;
        [SerializeField] private float gravity = -20f;
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private float scanDistance = 22f;
        [SerializeField] private Camera playerCamera;

        private CharacterController controller;
        private float pitch;
        private float verticalVelocity;
        private Vector2 moveInput;
        private Vector2 lookInput;
        private bool scanPressed;
        private int scannedCount;
        private ScanTarget focusedTarget;

        public int ScannedCount => scannedCount;
        public int TotalTargets { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            TotalTargets = FindObjectsByType<ScanTarget>(FindObjectsSortMode.None).Length;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            ReadDesktopInput();
            UpdateLook();
            UpdateMovement();
            UpdateTargetFocus();

            if (scanPressed || Input.GetKeyDown(KeyCode.Space))
                TryScan();
            scanPressed = false;
        }

        private void ReadDesktopInput()
        {
            if (Application.isMobilePlatform) return;
            moveInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            if (Input.GetMouseButton(1))
                lookInput += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 7f;
            else if (Cursor.lockState == CursorLockMode.Locked)
                lookInput += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 7f;
        }

        private void UpdateLook()
        {
            if (lookInput.sqrMagnitude > 0f)
            {
                transform.Rotate(Vector3.up, lookInput.x * lookSensitivity, Space.World);
                pitch = Mathf.Clamp(pitch - lookInput.y * lookSensitivity, -82f, 82f);
                if (playerCamera) playerCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                lookInput = Vector2.zero;
            }
        }

        private void UpdateMovement()
        {
            Vector3 planar = (transform.right * moveInput.x + transform.forward * moveInput.y);
            if (planar.sqrMagnitude > 1f) planar.Normalize();
            if (controller.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            controller.Move((planar * moveSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);
            moveInput = Vector2.zero;
        }

        private void UpdateTargetFocus()
        {
            focusedTarget = null;
            if (!playerCamera) return;
            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                    out RaycastHit hit, scanDistance))
                focusedTarget = hit.collider.GetComponentInParent<ScanTarget>();
        }

        private void TryScan()
        {
            if (!focusedTarget || focusedTarget.IsScanned) return;
            focusedTarget.MarkScanned();
            scannedCount++;
        }

        public void SetMoveInput(Vector2 value) => moveInput = Vector2.ClampMagnitude(value, 1f);
        public void AddLookInput(Vector2 delta) => lookInput += delta;
        public void RequestScan() => scanPressed = true;
        public bool HasFocus => focusedTarget && !focusedTarget.IsScanned;
        public bool IsComplete => TotalTargets > 0 && scannedCount >= TotalTargets;

        private void OnGUI()
        {
            if (!Application.isMobilePlatform) return;
            const int buttonW = 150, buttonH = 64;
            if (GUI.Button(new Rect(Screen.width - buttonW - 24, Screen.height - buttonH - 24, buttonW, buttonH), "SCAN"))
                RequestScan();
            GUI.Label(new Rect(24, 20, 300, 42), $"MARKERS  {scannedCount}/{TotalTargets}");
            GUI.Label(new Rect(Screen.width * 0.5f - 8, Screen.height * 0.5f - 8, 20, 20), "+");
        }
    }
}
