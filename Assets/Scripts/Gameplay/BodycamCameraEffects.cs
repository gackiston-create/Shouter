using UnityEngine;

namespace Shouter.Gameplay
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class BodycamCameraEffects : MonoBehaviour
    {
        [SerializeField] private FirstPersonExplorer explorer;
        [SerializeField] private Camera bodyCamera;
        [SerializeField] private float walkStepImpulse = 0.025f;
        [SerializeField] private float sprintStepImpulse = 0.045f;
        [SerializeField] private float breathingFrequency = 0.25f;
        [SerializeField] private float breathingPitch = 0.25f;
        [SerializeField] private float breathingVertical = 0.004f;
        [SerializeField] private float springFrequency = 7f;
        [SerializeField] private float springDamping = 0.85f;

        private WeaponController weapon;
        private BodycamSettings bodycamSettings;
        private Transform bodyMount;
        private Transform cameraMotion;
        [SerializeField] private Transform chestBone;
        [SerializeField] private Transform playerRoot;
        [SerializeField] private float chestHeightOffset;
        private Animator bodyAnimator;
        private Transform leftFoot;
        private Transform rightFoot;
        private readonly RaycastHit[] footGroundHits = new RaycastHit[8];
        private bool leftFootGrounded;
        private bool rightFootGrounded;
        private float leftFootPreviousY;
        private float rightFootPreviousY;
        private float leftFootVerticalSpeed;
        private float rightFootVerticalSpeed;
        public int FootContactCount { get; private set; }
        public bool FootBonesReady => leftFoot && rightFoot;
        public bool AnimatorIsHuman => bodyAnimator && bodyAnimator.isHuman;
        public float AnimatorMoveSpeed => bodyAnimator ? bodyAnimator.GetFloat("Speed") : -1f;
        public int AnimatorCullingModeValue => bodyAnimator ? (int)bodyAnimator.cullingMode : -1;
        public float LeftFootHeight => leftFoot ? leftFoot.position.y : -1f;
        public float RightFootHeight => rightFoot ? rightFoot.position.y : -1f;
        public float LeftFootVerticalSpeed => leftFootVerticalSpeed;
        public float RightFootVerticalSpeed => rightFootVerticalSpeed;
        public bool LeftFootGrounded => leftFootGrounded;
        public bool RightFootGrounded => rightFootGrounded;
        private Vector3 mountPositionVelocity;
        private Vector3 baseMotionPosition;
        private float mountY;
        private float mountYVelocity;
        private float pitchVelocity;
        private float yawVelocity;
        private float rollVelocity;
        private float fovVelocity;
        private float springY;
        private float springYVelocity;
        private float springX;
        private float springXVelocity;
        private float springRoll;
        private float springRollVelocity;
        private float leanX;
        private float leanXVelocity;
        private float currentPitch;
        private float currentYaw;
        private float currentRoll;
        private float noiseSeed;
        private float cameraShakeComfort = 1f;
        private bool wasGrounded = true;
        private bool deathSequence;
        private float deathStopTime;
        private Rigidbody deathBody;
        private Transform deathRig;
        private float deathCameraStartY;
        public bool RecordingStopped { get; private set; }
        public bool DeathSequenceStarted => deathSequence;
        public bool DeathCameraDetached => deathSequence && deathRig && !deathRig.parent;
        public float DeathCameraFallDistance => deathRig ? Mathf.Max(0f, deathCameraStartY - deathRig.position.y) : 0f;
        public Vector3 CameraMotionLocalPosition =>
            cameraMotion ? cameraMotion.localPosition : bodyCamera ? bodyCamera.transform.localPosition : Vector3.zero;
        public float CameraMotionLocalRoll
        {
            get
            {
                Transform source = cameraMotion ? cameraMotion : bodyCamera ? bodyCamera.transform : null;
                return source ? Mathf.DeltaAngle(0f, source.localEulerAngles.z) : 0f;
            }
        }
        public bool HasChestMount => chestBone;
        public float ChestFollowError => MeasureChestFollowError();
        public float CameraShakeComfort => cameraShakeComfort;
        public float CameraMountHeight
        {
            get
            {
                Transform mount = bodyMount;
                if (!mount && transform.parent && transform.parent.parent &&
                    transform.parent.parent.name == "BodyMount")
                    mount = transform.parent.parent;
                Transform root = playerRoot ? playerRoot : explorer ? explorer.transform : null;
                return mount && root ? Vector3.Dot(mount.position - root.position, root.up) : -1f;
            }
        }

        // Scene validation runs in the Unity Editor before Awake. Resolve the
        // hierarchy and player component lazily so validation measures the actual
        // authored mount instead of returning the misleading -1 sentinel.
        public float MeasureChestFollowError()
        {
            Transform mount = bodyMount;
            if (!mount && transform.parent && transform.parent.parent &&
                transform.parent.parent.name == "BodyMount")
                mount = transform.parent.parent;

            FirstPersonExplorer movement = explorer ? explorer : GetComponentInParent<FirstPersonExplorer>();
            if (!chestBone || !mount || !movement) return -1f;

            BodycamSettings settings = bodycamSettings
                ? bodycamSettings
                : Resources.Load<BodycamSettings>("BodycamSettings");
            float forward = settings ? settings.camera.bodyMountForward : 0.1f;
            float mountHeight = settings ? settings.camera.bodyMountHeight : 1.4f;
            Vector3 target = chestBone.position + chestBone.forward * forward +
                             Vector3.up * (chestHeightOffset + movement.CameraHeight - mountHeight);
            return Vector3.Distance(mount.position, target);
        }
        public void BindChest(Transform bone, Transform root)
        {
            if (!bone) throw new System.ArgumentNullException(nameof(bone));
            if (!root) throw new System.ArgumentNullException(nameof(root));
            chestBone = bone;
            playerRoot = root;
            bodycamSettings = Resources.Load<BodycamSettings>("BodycamSettings");
            float mountHeight = bodycamSettings ? bodycamSettings.camera.bodyMountHeight : 1.4f;
            chestHeightOffset = mountHeight - root.InverseTransformPoint(bone.position).y;
            Debug.Log("SHOUTER_CAMERA_CHEST_BONE_BOUND=" + bone.name + " mountHeight=1.40 forward=0.10");
        }

        private void Awake()
        {
            if (!explorer) explorer = GetComponentInParent<FirstPersonExplorer>();
            if (!bodyCamera) bodyCamera = GetComponent<Camera>();
            weapon = GetComponent<WeaponController>();
            bodycamSettings = Resources.Load<BodycamSettings>("BodycamSettings");
            if (transform.parent && transform.parent.name == "CameraMotion") cameraMotion = transform.parent;
            if (transform.parent && transform.parent.parent && transform.parent.parent.name == "BodyMount")
                bodyMount = transform.parent.parent;
            if (cameraMotion) baseMotionPosition = cameraMotion.localPosition;
            else baseMotionPosition = bodyCamera ? bodyCamera.transform.localPosition : Vector3.zero;
            if (bodyMount) mountY = bodyMount.localPosition.y;
            if (!playerRoot && explorer) playerRoot = explorer.transform;
            if (explorer) bodyAnimator = explorer.GetComponentInChildren<Animator>();
            if (bodyAnimator && bodyAnimator.isHuman)
            {
                leftFoot = bodyAnimator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightFoot = bodyAnimator.GetBoneTransform(HumanBodyBones.RightFoot);
                if (leftFoot) leftFootPreviousY = leftFoot.position.y;
                if (rightFoot) rightFootPreviousY = rightFoot.position.y;
            }
            if (!leftFoot || !rightFoot)
                Debug.LogWarning("SHOUTER_CAMERA_FOOT_CONTACTS_UNAVAILABLE: Humanoid foot bones are required.");
            noiseSeed = Random.value * 100f;
            float defaultComfort = bodycamSettings ? bodycamSettings.camera.cameraShakeComfort : 1f;
            cameraShakeComfort = Mathf.Clamp01(PlayerPrefs.GetFloat("Shouter.CameraShakeComfort", defaultComfort));
            Debug.Log("SHOUTER_BODYCAM_CAMERA_READY chest=" + (chestBone ? chestBone.name : "NONE") +
                " mountHeight=" + CameraMountHeight.ToString("F3") +
                " nearClip=" + (bodyCamera ? bodyCamera.nearClipPlane : 0f).ToString("F3"));
        }

        private void LateUpdate()
        {
            if (!explorer || !bodyCamera) return;
            if (!deathSequence && explorer.GetComponent<PlayerVitals>() && explorer.GetComponent<PlayerVitals>().IsDown)
                BeginDeathSequence();
            if (deathSequence)
            {
                if (!RecordingStopped && Time.time >= deathStopTime)
                {
                    if (deathBody) deathBody.isKinematic = true;
                    RecordingStopped = true;
                    Debug.Log("SHOUTER_BODYCAM_REC_STOPPED");
                }
                return;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            UpdateFootContacts(dt);
            bool grounded = explorer.IsGrounded;
            if (grounded && !wasGrounded) springY -= 0.06f * cameraShakeComfort;
            wasGrounded = grounded;
            if (bodyMount)
            {
                float mountHz = bodycamSettings ? bodycamSettings.camera.bodyMountSpringHz : 12f;
                float mountForward = bodycamSettings ? bodycamSettings.camera.bodyMountForward : 0.1f;
                if (chestBone)
                {
                    float configuredMountHeight = bodycamSettings ? bodycamSettings.camera.bodyMountHeight : 1.4f;
                    Vector3 targetMount = chestBone.position + chestBone.forward * mountForward +
                                          Vector3.up * (chestHeightOffset + explorer.CameraHeight - configuredMountHeight);
                    Vector3 mountPosition = bodyMount.position;
                    Spring(ref mountPosition, ref mountPositionVelocity, targetMount, mountHz, 1f, dt);
                    bodyMount.position = mountPosition;
                    float follow = 1f - Mathf.Exp(-2f * Mathf.PI * mountHz * dt);
                    bodyMount.rotation = Quaternion.Slerp(bodyMount.rotation, chestBone.rotation, follow);
                }
                else
                {
                    Spring(ref mountY, ref mountYVelocity, explorer.CameraHeight, mountHz, 1f, dt);
                    bodyMount.localPosition = new Vector3(0f, mountY, mountForward);
                }
            }
            float speed01 = explorer.NormalizedSpeed;
            float now = Time.time;
            float breathHz = bodycamSettings ? bodycamSettings.camera.breathingFrequency : breathingFrequency;
            float breathPitch = bodycamSettings ? bodycamSettings.camera.breathingPitch : breathingPitch;
            float breathVertical = bodycamSettings ? bodycamSettings.camera.breathingVertical : breathingVertical;
            float breathing = Mathf.Sin(now * breathHz * Mathf.PI * 2f);
            float idleNoise = (Mathf.PerlinNoise(noiseSeed, now * 0.7f) - 0.5f) * 0.15f;
            float comfort = cameraShakeComfort;
            float maxLean = bodycamSettings ? bodycamSettings.camera.maximumLeanDegrees : 15f;
            float leanOffset = bodycamSettings ? bodycamSettings.camera.leanOffset : 0.25f;
            float targetRoll = -explorer.MoveInput.x * Mathf.Lerp(1.2f, 2f, speed01) + explorer.LeanAmount * maxLean;
            currentRoll = Mathf.SmoothDamp(currentRoll, targetRoll, ref rollVelocity, 0.12f);

            float cameraSpringHz = bodycamSettings ? bodycamSettings.camera.cameraSpringFrequency : springFrequency;
            float cameraSpringZeta = bodycamSettings ? bodycamSettings.camera.cameraSpringDamping : springDamping;
            Spring(ref springY, ref springYVelocity, 0f, cameraSpringHz, cameraSpringZeta, dt);
            Spring(ref springX, ref springXVelocity, 0f, cameraSpringHz, cameraSpringZeta, dt);
            Spring(ref springRoll, ref springRollVelocity, 0f, cameraSpringHz, cameraSpringZeta, dt);
            Spring(ref leanX, ref leanXVelocity, explorer.LeanAmount * leanOffset, 5f, 0.9f, dt);

            Transform motion = cameraMotion ? cameraMotion : bodyCamera.transform;
            Vector3 local = motion.localPosition;
            local.x = baseMotionPosition.x + springX * comfort + leanX;
            local.y = baseMotionPosition.y + breathing * breathVertical * comfort + springY * comfort;
            local.z = baseMotionPosition.z;
            motion.localPosition = local;

            Vector3 kick = weapon ? weapon.CameraKick : Vector3.zero;
            float targetPitch = explorer.CameraPitch - breathing * breathPitch * comfort -
                                idleNoise * comfort - kick.x * comfort;
            // Camera yaw comes from the chest/body turn; the residual aim belongs to the gun.
            float targetYaw = kick.y * comfort;
            currentPitch = Mathf.SmoothDampAngle(currentPitch, targetPitch, ref pitchVelocity, 0.12f);
            currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, 0.12f);
            Quaternion target = Quaternion.Euler(currentPitch, currentYaw,
                currentRoll + springRoll * comfort + kick.z * comfort);
            motion.localRotation = Quaternion.Slerp(motion.localRotation,
                target, 1f - Mathf.Exp(-18f * dt));

            float hipFov = bodycamSettings ? bodycamSettings.camera.hipFov : 70f;
            float adsFov = bodycamSettings ? bodycamSettings.camera.adsFov : 60f;
            float targetFov = weapon && weapon.IsAiming && !explorer.IsSprinting ? adsFov : hipFov;
            bodyCamera.fieldOfView = Mathf.SmoothDamp(bodyCamera.fieldOfView, targetFov, ref fovVelocity, 0.22f);
        }

        public void SetCameraShakeComfort(float value)
        {
            cameraShakeComfort = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat("Shouter.CameraShakeComfort", cameraShakeComfort);
            PlayerPrefs.Save();
        }

        private void BeginDeathSequence()
        {
            deathSequence = true;
            deathStopTime = Time.time + 2f;
            Transform fallingRig = cameraMotion ? cameraMotion : bodyCamera.transform;
            deathRig = fallingRig;
            deathCameraStartY = fallingRig.position.y;
            fallingRig.SetParent(null, true);
            var sphere = fallingRig.GetComponent<SphereCollider>();
            if (!sphere) sphere = fallingRig.gameObject.AddComponent<SphereCollider>();
            sphere.radius = 0.085f;
            sphere.center = Vector3.zero;
            deathBody = fallingRig.GetComponent<Rigidbody>();
            if (!deathBody) deathBody = fallingRig.gameObject.AddComponent<Rigidbody>();
            deathBody.mass = 1f;
            deathBody.useGravity = true;
            deathBody.isKinematic = false;
            deathBody.interpolation = RigidbodyInterpolation.Interpolate;
            deathBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var playerCollider = explorer.GetComponent<CharacterController>();
            if (playerCollider) Physics.IgnoreCollision(sphere, playerCollider, true);
            deathBody.AddForce(Vector3.down * 0.7f + explorer.transform.forward * 0.15f, ForceMode.Impulse);
            deathBody.AddTorque(new Vector3(0.55f, 0.18f, Random.Range(-0.3f, 0.3f)), ForceMode.Impulse);
            Debug.Log("SHOUTER_BODYCAM_DEATH_FALL_STARTED mass=1 hold=2s");
        }

        private void UpdateFootContacts(float dt)
        {
            if (!explorer || !leftFoot || !rightFoot) return;
            UpdateFootContact(leftFoot, ref leftFootGrounded, ref leftFootPreviousY,
                ref leftFootVerticalSpeed, -1f, dt);
            UpdateFootContact(rightFoot, ref rightFootGrounded, ref rightFootPreviousY,
                ref rightFootVerticalSpeed, 1f, dt);
        }

        private void UpdateFootContact(Transform foot, ref bool wasGrounded, ref float previousY,
            ref float lastVerticalSpeed, float side, float dt)
        {
            float verticalSpeed = (foot.position.y - previousY) / Mathf.Max(dt, 0.001f);
            lastVerticalSpeed = verticalSpeed;
            previousY = foot.position.y;
            // The player capsule/body must never count as the floor. A single
            // Physics.Raycast can return that self-hit first and keep the foot
            // permanently grounded, preventing every subsequent contact edge.
            // NonAlloc lets us inspect the remaining hits without per-frame GC.
            Transform root = playerRoot ? playerRoot : explorer.transform;
            Vector3 origin = foot.position + Vector3.up * 0.12f;
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, footGroundHits,
                0.48f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float groundDistance = float.PositiveInfinity;
            for (int i = 0; i < hitCount; i++)
            {
                Transform hitTransform = footGroundHits[i].transform;
                if (!hitTransform || hitTransform == root || hitTransform.IsChildOf(root))
                    continue;
                if (footGroundHits[i].distance < groundDistance)
                    groundDistance = footGroundHits[i].distance;
            }
            bool grounded = groundDistance <= 0.33f;
            if (grounded && !wasGrounded && verticalSpeed < -0.15f)
            {
                FootContactCount++;
                float walkImpulse = bodycamSettings ? bodycamSettings.camera.walkStepImpulse : walkStepImpulse;
                float sprintImpulse = bodycamSettings ? bodycamSettings.camera.sprintStepImpulse : sprintStepImpulse;
                float impulse = explorer.IsSprinting ? sprintImpulse : walkImpulse;
                springYVelocity -= impulse * cameraShakeComfort;
                springXVelocity += side * impulse * 0.6f * cameraShakeComfort;
                springRollVelocity += side * (explorer.IsSprinting ? 1.5f : 0.6f) * cameraShakeComfort;
            }
            wasGrounded = grounded;
        }

        private static void Spring(ref Vector3 value, ref Vector3 velocity, Vector3 target,
            float frequency, float damping, float dt)
        {
            float x = value.x, vx = velocity.x;
            float y = value.y, vy = velocity.y;
            float z = value.z, vz = velocity.z;
            Spring(ref x, ref vx, target.x, frequency, damping, dt);
            Spring(ref y, ref vy, target.y, frequency, damping, dt);
            Spring(ref z, ref vz, target.z, frequency, damping, dt);
            value = new Vector3(x, y, z);
            velocity = new Vector3(vx, vy, vz);
        }

        private static void Spring(ref float x, ref float velocity, float target,
            float frequency, float damping, float dt)
        {
            if (dt <= 0f || frequency <= 0f) return;
            float omega = 2f * Mathf.PI * frequency;
            float zeta = Mathf.Max(0f, damping);
            float offset = x - target;
            if (zeta < 0.9999f)
            {
                float dampedOmega = omega * Mathf.Sqrt(1f - zeta * zeta);
                float phase = dampedOmega * dt;
                float decay = Mathf.Exp(-zeta * omega * dt);
                float cosine = Mathf.Cos(phase);
                float sine = Mathf.Sin(phase);
                float coefficient = (velocity + zeta * omega * offset) / dampedOmega;
                float nextOffset = decay * (offset * cosine + coefficient * sine);
                float nextVelocity = decay * (velocity * cosine -
                    (zeta * omega * velocity + omega * omega * offset) / dampedOmega * sine);
                x = target + nextOffset;
                velocity = nextVelocity;
                return;
            }
            if (zeta <= 1.0001f)
            {
                float decay = Mathf.Exp(-omega * dt);
                float coefficient = velocity + omega * offset;
                x = target + decay * (offset + coefficient * dt);
                velocity = decay * (velocity - omega * coefficient * dt);
                return;
            }
            float root = Mathf.Sqrt(zeta * zeta - 1f);
            float r1 = -omega * (zeta - root);
            float r2 = -omega * (zeta + root);
            float a = (velocity - r2 * offset) / (r1 - r2);
            float b = offset - a;
            float e1 = Mathf.Exp(r1 * dt);
            float e2 = Mathf.Exp(r2 * dt);
            x = target + a * e1 + b * e2;
            velocity = a * r1 * e1 + b * r2 * e2;
        }
    }
}