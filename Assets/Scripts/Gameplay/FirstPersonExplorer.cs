using UnityEngine;

namespace Shouter.Gameplay
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonExplorer : MonoBehaviour
    {
        [Header("Locomotion")]
        [SerializeField] private float walkSpeed = 2.2f;
        [SerializeField] private float sprintSpeed = 4.5f;
        [SerializeField] private float crouchSpeed = 1.2f;
        [SerializeField] private float acceleration = 8.8f;
        [SerializeField] private float deceleration = 12.2f;
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float standingHeight = 1.74f;
        [SerializeField] private float crouchedHeight = 1.18f;

        [Header("Camera")]
        [SerializeField] private float lookSensitivity = 0.105f;
        [SerializeField] private float scanDistance = 22f;
        [SerializeField] private Camera playerCamera;

        private CharacterController controller;
        private Animator bodyAnimator;
        private bool hasSpeedParameter;
        private bool hasCrouchParameter;
        private float aimPitch;
        private float goalPitch;
        private float camPitch;
        private float camPitchVelocity;
        private float aimYawOffset;
        private float goalYaw;
        private float camYaw;
        private float camYawVelocity;
        private float verticalVelocity;
        private float cameraHeightVelocity;
        private float cameraHeight = 1.4f;
        private Vector2 moveInput;
        private Vector2 lookInput;
        private bool sprintInput;
        private bool crouchInput;
        private bool scanPressed;
        private int scannedCount;
        private ScanTarget focusedTarget;
        private Vector3 planarVelocity;
        private bool wasSprinting;
        private bool sprintStopTransition;
        private float leanInput;
        private float leanAmount;
        private float leanVelocity;
        private Transform bodyMount;
        private BodycamSettings bodycamSettings;

        public int ScannedCount => scannedCount;
        public int TotalTargets { get; private set; }
        public float PlanarSpeed => planarVelocity.magnitude;
        public float NormalizedSpeed => Mathf.Clamp01(PlanarSpeed / sprintSpeed);
        public bool IsSprinting => sprintInput && !crouchInput && PlanarSpeed > 0.2f;
        public bool IsCrouching => crouchInput;
        public bool IsMoving => PlanarSpeed > 0.12f;
        public float CameraHeight => cameraHeight;
        public float CameraPitch => camPitch;
        public float CameraYawOffset => camYaw;
        public float WeaponAimYawOffset => Mathf.DeltaAngle(camYaw, aimYawOffset);
        public float WeaponAimPitchOffset => Mathf.DeltaAngle(camPitch, aimPitch);
        public Vector2 MoveInput => moveInput;
        public float LeanAmount => leanAmount;
        public bool IsGrounded => controller && controller.isGrounded;
        public bool HasFocus => focusedTarget && !focusedTarget.IsScanned;
        public bool IsComplete => TotalTargets > 0 && scannedCount >= TotalTargets;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            lookSensitivity = Mathf.Clamp(PlayerPrefs.GetFloat("Shouter.LookSensitivity", lookSensitivity), 0.03f, 0.25f);
            bodyAnimator = GetComponentInChildren<Animator>();
            if (bodyAnimator)
            {
                foreach (AnimatorControllerParameter parameter in bodyAnimator.parameters)
                {
                    if (parameter.name == "Speed" && parameter.type == AnimatorControllerParameterType.Float) hasSpeedParameter = true;
                    if (parameter.name == "Crouch" && parameter.type == AnimatorControllerParameterType.Bool) hasCrouchParameter = true;
                }
            }
            bodycamSettings = Resources.Load<BodycamSettings>("BodycamSettings");
            if (!playerCamera) playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera && playerCamera.transform.parent && playerCamera.transform.parent.parent &&
                playerCamera.transform.parent.parent.name == "BodyMount") bodyMount = playerCamera.transform.parent.parent;
            TotalTargets = FindObjectsByType<ScanTarget>(FindObjectsSortMode.None).Length;

            if (Application.isMobilePlatform)
            {
                Application.targetFrameRate = 30;
                QualitySettings.vSyncCount = 0;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            if (bodyMount) cameraHeight = bodyMount.localPosition.y;
            else if (playerCamera) cameraHeight = playerCamera.transform.localPosition.y;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void Update()
        {
            ReadDesktopInput();
            UpdateLook();
            UpdateMovement();
            if (bodyAnimator)
            {
                if (hasSpeedParameter) bodyAnimator.SetFloat("Speed", Mathf.Clamp01(PlanarSpeed / sprintSpeed), 0.12f, Time.deltaTime);
                if (hasCrouchParameter) bodyAnimator.SetBool("Crouch", IsCrouching);
            }
            UpdateTargetFocus();

            if (scanPressed || (!Application.isMobilePlatform && Input.GetKeyDown(KeyCode.Space)))
                TryScan();
            scanPressed = false;
        }

        private void ReadDesktopInput()
        {
            if (Application.isMobilePlatform) return;
            moveInput = Vector2.ClampMagnitude(
                new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1f);
            sprintInput = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            crouchInput = Input.GetKey(KeyCode.C) || Input.GetKey(KeyCode.LeftControl);
            leanInput = Input.GetKey(KeyCode.Q) ? -1f : Input.GetKey(KeyCode.E) ? 1f : 0f;
            lookInput += new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 10f;
        }

        private void UpdateLook()
        {
            Vector2 frameLook = lookInput;
            bool hasLookInput = frameLook.sqrMagnitude >= 0.000001f;
            if (hasLookInput)
            {
                aimYawOffset = Mathf.DeltaAngle(0f, aimYawOffset + frameLook.x * lookSensitivity);
                aimPitch = Mathf.Clamp(aimPitch - frameLook.y * lookSensitivity, -80f, 80f);
            }

            var aimWeapon = playerCamera ? playerCamera.GetComponent<WeaponController>() : null;
            float yawDeadZone = aimWeapon && aimWeapon.IsAiming ? 1f : 5f;
            // Exact v7 decoupled-aim rule: aim -> dead-zone goal -> damped camera yaw.
            float dYaw = Mathf.DeltaAngle(goalYaw, aimYawOffset);
            goalYaw += dYaw - Mathf.Clamp(dYaw, -yawDeadZone, yawDeadZone);
            camYaw = Mathf.SmoothDampAngle(camYaw, goalYaw, ref camYawVelocity, 0.12f);

            // The body catches the chest camera at its turn-rate cap. Convert aim and
            // camera targets into the body's local frame as the root rotates.
            float turnRate = IsSprinting ? 180f : 360f;
            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            float appliedBodyTurn = Mathf.Clamp(camYaw, -turnRate * dt, turnRate * dt);
            if (Mathf.Abs(appliedBodyTurn) > 0.0001f)
            {
                transform.Rotate(Vector3.up, appliedBodyTurn, Space.World);
                aimYawOffset = Mathf.DeltaAngle(0f, aimYawOffset - appliedBodyTurn);
                goalYaw = Mathf.DeltaAngle(0f, goalYaw - appliedBodyTurn);
                camYaw = Mathf.DeltaAngle(0f, camYaw - appliedBodyTurn);
                camYawVelocity -= appliedBodyTurn / dt;
            }

            float pitchDeadZone = aimWeapon && aimWeapon.IsAiming ? 1f : 3f;
            float dPitch = Mathf.DeltaAngle(goalPitch, aimPitch);
            goalPitch += dPitch - Mathf.Clamp(dPitch, -pitchDeadZone, pitchDeadZone);
            camPitch = Mathf.SmoothDampAngle(camPitch, goalPitch, ref camPitchVelocity, 0.12f);

            if (playerCamera)
            {
                if (!playerCamera.transform.parent || playerCamera.transform.parent.name != "CameraMotion")
                    playerCamera.transform.localRotation = Quaternion.Euler(camPitch, camYaw, 0f);
                if (aimWeapon && hasLookInput) aimWeapon.AddLookDelta(frameLook);
            }
            lookInput = Vector2.zero;
        }

        private void UpdateMovement()
        {
            float targetHeight = crouchInput ? crouchedHeight : standingHeight;
            controller.height = Mathf.MoveTowards(controller.height, targetHeight, 2.8f * Time.deltaTime);
            controller.center = new Vector3(0f, controller.height * 0.5f, 0f);

            float standingMountHeight = bodycamSettings ? bodycamSettings.camera.bodyMountHeight : 1.4f;
            float targetCameraHeight = crouchInput ? 1.0f : standingMountHeight;
            cameraHeight = Mathf.SmoothDamp(cameraHeight, targetCameraHeight,
                ref cameraHeightVelocity, 0.12f);

            Vector3 localInput = new Vector3(
                moveInput.x * 0.85f,
                0f,
                moveInput.y < 0f ? moveInput.y * 0.75f : moveInput.y);
            Vector3 desiredVelocity = transform.TransformDirection(localInput);
            bool sprinting = sprintInput && !crouchInput && moveInput.y > 0.1f;
            float targetSpeed = crouchInput ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
            desiredVelocity *= targetSpeed;

            if (sprinting)
                sprintStopTransition = false;
            else if (wasSprinting && moveInput.sqrMagnitude <= 0.001f)
                sprintStopTransition = true;
            if (planarVelocity.sqrMagnitude <= 0.0001f)
                sprintStopTransition = false;

            float response = moveInput.sqrMagnitude > 0.001f
                ? (sprinting ? sprintSpeed / 0.6f : acceleration)
                : sprintStopTransition ? sprintSpeed / 0.4f : deceleration;
            planarVelocity = Vector3.MoveTowards(planarVelocity, desiredVelocity, response * Time.deltaTime);
            wasSprinting = sprinting;

            if (controller.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2.2f;
            verticalVelocity += gravity * Time.deltaTime;

            controller.Move((planarVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
            float leanTarget = Mathf.Clamp(leanInput, -1f, 1f);
            if (Mathf.Abs(leanTarget) > 0.01f && playerCamera)
            {
                Vector3 side = transform.right * (leanTarget * 0.25f);
                if (Physics.SphereCast(playerCamera.transform.position, 0.16f, side.normalized,
                    out RaycastHit leanHit, Mathf.Abs(leanTarget * 0.25f), Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore)) leanTarget = 0f;
            }
            leanAmount = Mathf.SmoothDamp(leanAmount, leanTarget, ref leanVelocity, 0.16f);

            if (playerCamera)
            {
                if (!bodyMount)
                {
                    Vector3 p = playerCamera.transform.localPosition;
                    p.y = cameraHeight;
                    playerCamera.transform.localPosition = p;
                }
            }
        }

        private void UpdateTargetFocus()
        {
            focusedTarget = null;
            if (!playerCamera) return;
            if (Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                    out RaycastHit hit, scanDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                focusedTarget = hit.collider.GetComponentInParent<ScanTarget>();
        }

        private void TryScan()
        {
            if (!HasFocus) return;
            focusedTarget.MarkScanned();
            scannedCount++;
        }

        public void SetMoveInput(Vector2 value)
        {
            if (Application.isMobilePlatform)
                moveInput = Vector2.ClampMagnitude(value, 1f);
        }

        public void SetSprintInput(bool value) => sprintInput = value;
        public void SetCrouchInput(bool value) => crouchInput = value;
        public void SetLeanInput(float value) => leanInput = Mathf.Clamp(value, -1f, 1f);
        public void AddLookInput(Vector2 delta) => lookInput += delta;
        public void AddTouchLookDegrees(Vector2 degrees)
        {
            if (lookSensitivity > 0.0001f) lookInput += degrees / lookSensitivity;
        }
        public void SetLookSensitivity(float value) => lookSensitivity = Mathf.Clamp(value, 0.03f, 0.25f);
        public void RequestScan() => scanPressed = true;
    }
}
