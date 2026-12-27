using UnityEngine;

namespace Shouter.Gameplay
{
    [DefaultExecutionOrder(200)]
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("Weapon handling")]
        [SerializeField] private float weaponMass = 3.8f;
        [SerializeField] private float positionSpringFrequency = 7f;
        [SerializeField] private float positionSpringDamping = 0.85f;
        [SerializeField] private float rotationSpringFrequency = 5.5f;
        [SerializeField] private float rotationSpringDamping = 0.8f;
        [SerializeField] private float cameraKickSpringFrequency = 6.7f;
        [SerializeField] private float cameraKickSpringDamping = 0.9f;
        [SerializeField] private float recoilImpulseNewtonSeconds = 5.8f;
        [SerializeField] private float boreHeightAboveGrip = 0.07f;
        [SerializeField] private float effectivePitchInertia = 0.09f;
        [SerializeField] private float recoilTranslationScale = 2f;
        [SerializeField] private float cameraRecoilDelay = 0.02f;
        [SerializeField] private float fireInterval = 0.105f;
        [SerializeField] private int magazineSize = 30;
        [SerializeField] private int reserveAmmo = 120;
        [SerializeField] private float reloadDuration = 2.15f;
        [SerializeField] private float baseSpreadDegrees = 0.22f;
        [SerializeField] private float movingSpreadDegrees = 1.1f;
        [SerializeField] private float damage = 34f;
        [SerializeField] private float range = 120f;

        private Transform weaponRoot;
        private Transform weaponPivot;
        private Transform cameraMotion;
        private Transform weaponMotion;
        private Transform muzzle;
        private readonly RaycastHit[] wallProbeHits = new RaycastHit[8];
        private float wallBlend;
        private float wallBlendVelocity;
        private M4CarbinePartAnimator m4CarbineAnimator;
        private Light muzzleLight;
        private LineRenderer tracer;
        private Camera aimCamera;
        private FirstPersonExplorer explorer;
        private Vector3 positionOffset;
        private Vector3 positionVelocity;
        private Vector3 rotationOffset;
        private Vector3 rotationVelocity;
        private Vector3 cameraKick;
        private Vector3 cameraKickVelocity;
        private Vector2 aimDelta;
        private float nextShotTime;
        private float reloadEndTime;
        private float flashEndTime;
        private int magazine;
        private bool reloading;
        private bool fireRequested;
        private bool aiming;
        private bool reloadRequested;
        private float shotNoise;
        private static Material sharedImpactMaterial;
        private static Mesh sharedImpactMesh;
        private const int ImpactPoolCapacity = 32;
        private static GameObject[] impactPool;
        private static float[] impactExpiry;
        private static int nextImpact;
        private AudioSource weaponAudio;
        private static AudioClip gunshotClip;
        private static AudioClip reloadClip;
        private bool hasFired;
        private float lastShotTime;
        private Vector3 lastShotOrigin;
        private Vector3 lastShotMuzzlePosition;
        private Vector3 lastShotDirection;
        private Vector3 lastShotMuzzleDirection;
        private Vector3 pendingCameraKick;
        private float cameraKickApplyTime;
        private bool cameraKickPending;
        private uint recoilSeed = 0x9E3779B9u;

        public int Magazine => magazine;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => reloading;
        public bool IsAiming => aiming;
        public Vector3 CameraKick => cameraKick;
        public float WeaponMass => weaponMass;
        public float WallProximityBlend => wallBlend;
        public bool HasSightAlignmentPoint => m4CarbineAnimator && m4CarbineAnimator.AimPoint;
        public float SightAlignmentErrorDegrees
        {
            get
            {
                if (!aimCamera || !HasSightAlignmentPoint) return -1f;
                Vector3 sightDirection = m4CarbineAnimator.AimPoint.position - aimCamera.transform.position;
                if (sightDirection.sqrMagnitude < 0.000001f) return -1f;
                return Vector3.Angle(aimCamera.transform.forward, sightDirection);
            }
        }
        public bool HasSiblingWeaponPivot => cameraMotion && weaponPivot && cameraMotion.parent == weaponPivot.parent && weaponPivot.parent && weaponPivot.parent.name == "BodyMount";
        public bool HasMuzzle => muzzle;
        public float MuzzleCameraAlignmentDegrees => muzzle && aimCamera
            ? Vector3.Angle(muzzle.forward, aimCamera.transform.forward) : -1f;
        public float MuzzleYaw => muzzle ? muzzle.eulerAngles.y : 0f;
        public float MuzzlePitch => muzzle ? Mathf.DeltaAngle(0f, muzzle.eulerAngles.x) : 0f;
        public float WeaponRecoilPitch => rotationOffset.x;
        public float WeaponRecoilPositionZ => positionOffset.z;
        public float CameraKickPitch => cameraKick.x;
        public float LastShotMuzzleDirectionErrorDegrees => hasFired
            ? Vector3.Angle(lastShotDirection, lastShotMuzzleDirection) : -1f;
        public float LastShotMuzzleOriginError => hasFired
            ? Vector3.Distance(lastShotOrigin, lastShotMuzzlePosition) : -1f;
        public float TimeSinceLastShot => hasFired ? Time.time - lastShotTime : -1f;

        private void Awake()
        {
            aimCamera = GetComponent<Camera>();
            explorer = GetComponentInParent<FirstPersonExplorer>();
            magazine = magazineSize;
            weaponAudio = gameObject.AddComponent<AudioSource>();
            weaponAudio.playOnAwake = false;
            weaponAudio.loop = false;
            weaponAudio.spatialBlend = 0f;
            weaponAudio.volume = 0.82f;
            if (!gunshotClip) gunshotClip = CreateGunshotClip();
            if (!reloadClip) reloadClip = CreateReloadClip();
            BuildViewWeapon();
        }

        private void Update()
        {
            // Apply the delayed chest impulse in Update so the camera's later LateUpdate
            // sees it in the same frame; this keeps the total delay inside 20–60 ms at 30 FPS.
            if (cameraKickPending && Time.time >= cameraKickApplyTime)
            {
                cameraKick += pendingCameraKick;
                cameraKickPending = false;
            }
            UpdateImpactPool();
            if (!Application.isMobilePlatform)
            {
                if (Input.GetMouseButton(0)) fireRequested = true;
                if (Input.GetKeyDown(KeyCode.R)) reloadRequested = true;
                aiming = Input.GetMouseButton(1);
            }

            if (reloadRequested) BeginReload();
            reloadRequested = false;

            if (reloading && Time.time >= reloadEndTime)
            {
                int needed = magazineSize - magazine;
                int loaded = Mathf.Min(needed, reserveAmmo);
                magazine += loaded;
                reserveAmmo -= loaded;
                reloading = false;
                Debug.Log("SHOUTER_RELOAD_COMPLETE magazine=" + magazine + " reserve=" + reserveAmmo);
            }

            if (fireRequested && !reloading && magazine > 0 && Time.time >= nextShotTime)
                FireShot();
            fireRequested = false;

            if (!reloading && magazine == 0 && reserveAmmo > 0)
                BeginReload();

            if (muzzleLight && Time.time >= flashEndTime)
                muzzleLight.intensity = 0f;
            if (tracer && Time.time > shotNoise)
                tracer.enabled = false;
        }

        private void LateUpdate()
        {
            if (!weaponRoot) return;
            if (weaponPivot && cameraMotion && cameraMotion.parent == weaponPivot.parent)
            {
                weaponPivot.localPosition = cameraMotion.localPosition;
                weaponPivot.localRotation = cameraMotion.localRotation;
            }
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float massFrequencyScale = Mathf.Sqrt(3.8f / Mathf.Max(0.7f, weaponMass));
            float positionFrequency = positionSpringFrequency * massFrequencyScale;
            float rotationFrequency = rotationSpringFrequency * massFrequencyScale;
            float cameraFrequency = cameraKickSpringFrequency * massFrequencyScale;
            Vector3 targetPosition = new Vector3(-aimDelta.x * 0.0008f, -aimDelta.y * 0.00055f, 0f);
            Spring(ref positionOffset.x, ref positionVelocity.x, targetPosition.x, positionFrequency, positionSpringDamping, dt);
            Spring(ref positionOffset.y, ref positionVelocity.y, targetPosition.y, positionFrequency, positionSpringDamping, dt);
            Spring(ref positionOffset.z, ref positionVelocity.z, targetPosition.z, positionFrequency, positionSpringDamping, dt);
            Spring(ref rotationOffset.x, ref rotationVelocity.x, 0f, rotationFrequency, rotationSpringDamping, dt);
            Spring(ref rotationOffset.y, ref rotationVelocity.y, 0f, rotationFrequency, rotationSpringDamping, dt);
            Spring(ref rotationOffset.z, ref rotationVelocity.z, 0f, rotationFrequency, rotationSpringDamping, dt);
            Spring(ref cameraKick.x, ref cameraKickVelocity.x, 0f, cameraFrequency, cameraKickSpringDamping, dt);
            Spring(ref cameraKick.y, ref cameraKickVelocity.y, 0f, cameraFrequency, cameraKickSpringDamping, dt);
            Spring(ref cameraKick.z, ref cameraKickVelocity.z, 0f, cameraFrequency, cameraKickSpringDamping, dt);

            float wallTarget = 0f;
            int wallHitCount = Physics.SphereCastNonAlloc(aimCamera.transform.position, 0.07f,
                aimCamera.transform.forward, wallProbeHits, 0.78f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            var player = GetComponentInParent<FirstPersonExplorer>();
            for (int i = 0; i < wallHitCount; i++)
            {
                Collider hitCollider = wallProbeHits[i].collider;
                if (!hitCollider) continue;
                if (player && (hitCollider.transform == player.transform || hitCollider.transform.IsChildOf(player.transform)))
                    continue;
                wallTarget = 1f;
                break;
            }
            wallBlend = Mathf.SmoothDamp(wallBlend, wallTarget, ref wallBlendVelocity, 0.15f);

            Vector3 basePosition = new Vector3(0.235f,
                Mathf.Lerp(-0.205f, -0.34f, wallBlend),
                Mathf.Lerp(0.43f, 0.16f, wallBlend));
            if (aiming && m4CarbineAnimator && m4CarbineAnimator.AimPoint &&
                !(GetComponentInParent<FirstPersonExplorer>()?.IsSprinting ?? false) && wallBlend < 0.2f)
            {
                // Place the imported M4 Aim_Point directly on the camera's forward
                // line. Calculate the target in WeaponMotion space because WeaponPivot
                // is a sibling of CameraMotion, not a child of the Camera.
                Vector3 sightOffset = weaponRoot.InverseTransformPoint(m4CarbineAnimator.AimPoint.position);
                Vector3 sightOffsetInMotion = weaponRoot.localRotation * sightOffset;
                Vector3 sightPointInMotion = weaponMotion.InverseTransformPoint(m4CarbineAnimator.AimPoint.position);
                Vector3 cameraOriginInMotion = weaponMotion.InverseTransformPoint(aimCamera.transform.position);
                Vector3 cameraForwardInMotion = weaponMotion.InverseTransformDirection(aimCamera.transform.forward).normalized;
                Vector3 cameraLineAtSightDepth = cameraOriginInMotion + cameraForwardInMotion * sightPointInMotion.z;
                basePosition = cameraLineAtSightDepth - sightOffsetInMotion;
            }
            weaponRoot.localPosition = basePosition + positionOffset;
            Vector3 aimAngles = explorer
                ? new Vector3(explorer.WeaponAimPitchOffset, explorer.WeaponAimYawOffset, 0f)
                : Vector3.zero;
            weaponRoot.localRotation = Quaternion.Euler(aimAngles) * Quaternion.Euler(rotationOffset);
            aimDelta = Vector2.Lerp(aimDelta, Vector2.zero, 1f - Mathf.Exp(-8f * dt));
        }

        public void AddLookDelta(Vector2 delta)
        {
            aimDelta += Vector2.ClampMagnitude(delta, 45f);
        }

        public void RequestFire() => fireRequested = true;
        public void RequestReload() => reloadRequested = true;
        public void SetAimingInput(bool value) => aiming = value;

        private void BeginReload()
        {
            if (reloading || magazine >= magazineSize || reserveAmmo <= 0) return;
            reloading = true;
            reloadEndTime = Time.time + reloadDuration;
            m4CarbineAnimator?.BeginReload(magazine == 0, reloadDuration);
            if (weaponAudio && reloadClip) weaponAudio.PlayOneShot(reloadClip, 0.72f);
        }

        private void FireShot()
        {
            nextShotTime = Time.time + fireInterval;
            magazine--;
            m4CarbineAnimator?.PlayFire(magazine == 0);
            if (weaponAudio && gunshotClip) weaponAudio.PlayOneShot(gunshotClip, 0.9f);

            float movement = Mathf.Clamp01(GetComponentInParent<FirstPersonExplorer>()?.NormalizedSpeed ?? 0f);
            float spread = baseSpreadDegrees + movingSpreadDegrees * movement;
            Vector3 muzzleDirection = muzzle ? muzzle.forward : aimCamera.transform.forward;
            Vector3 direction = Quaternion.Euler(
                Random.Range(-spread, spread),
                Random.Range(-spread, spread), 0f) * muzzleDirection;
            Vector3 origin = muzzle ? muzzle.position : aimCamera.transform.position;
            hasFired = true;
            lastShotTime = Time.time;
            lastShotOrigin = origin;
            lastShotMuzzlePosition = muzzle ? muzzle.position : origin;
            lastShotMuzzleDirection = muzzleDirection.normalized;
            lastShotDirection = direction.normalized;
            Vector3 end = origin + direction * range;
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, range, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                Transform playerRoot = transform.root;
                if (hit.collider.transform == playerRoot || hit.collider.transform.IsChildOf(playerRoot)) continue;
                end = hit.point;
                var target = hit.collider.GetComponentInParent<CombatTarget>();
                if (target) target.ApplyDamage(damage, hit.point, hit.normal);
                SpawnImpact(hit.point, hit.normal);
                break;
            }

            if (tracer)
            {
                tracer.enabled = true;
                tracer.SetPosition(0, muzzle.position);
                tracer.SetPosition(1, end);
                shotNoise = Time.time + 0.045f;
            }

            if (muzzleLight)
            {
                muzzleLight.intensity = 5.5f;
                flashEndTime = Time.time + 0.045f;
            }

            // 5.56 mm recoil: 5.8 N·s along the bore. The bore/grip lever arm
            // creates pitch torque; effective inertia is tuned to the v7 3-degree
            // muzzle-rise target. Chest-camera impulse arrives 40 ms later.
            float massScale = 3.8f / Mathf.Max(0.7f, weaponMass);
            float massFrequencyScale = Mathf.Sqrt(3.8f / Mathf.Max(0.7f, weaponMass));
            float positionOmega = 2f * Mathf.PI * positionSpringFrequency * massFrequencyScale;
            float rotationImpulse = recoilImpulseNewtonSeconds * boreHeightAboveGrip /
                                    Mathf.Max(0.01f, effectivePitchInertia) * Mathf.Rad2Deg * massScale;
            rotationVelocity.x -= rotationImpulse;
            rotationVelocity.y += RecoilRange(-0.8f, 0.8f) *
                                  (2f * Mathf.PI * rotationSpringFrequency) * massScale;
            rotationVelocity.z += RecoilRange(-0.25f, 0.25f) *
                                  (2f * Mathf.PI * rotationSpringFrequency) * massScale;
            positionVelocity.z -= recoilImpulseNewtonSeconds / Mathf.Max(0.7f, weaponMass) *
                                  recoilTranslationScale;
            positionVelocity.x += RecoilRange(-0.0015f, 0.0015f) * positionOmega * massScale;
            positionVelocity.y += 0.0015f * positionOmega * massScale;
            pendingCameraKick = new Vector3(1.2f, RecoilRange(-0.4f, 0.4f),
                RecoilRange(-0.8f, 0.8f)) * massScale;
            cameraKickApplyTime = Time.time + cameraRecoilDelay;
            cameraKickPending = true;
        }

        private float RecoilRange(float minimum, float maximum)
        {
            recoilSeed ^= recoilSeed << 13;
            recoilSeed ^= recoilSeed >> 17;
            recoilSeed ^= recoilSeed << 5;
            float unit = (recoilSeed & 0x00FFFFFFu) / 16777215f;
            return Mathf.Lerp(minimum, maximum, unit);
        }

        private static void Spring(ref float value, ref float velocity, float target,
            float frequency, float damping, float dt)
        {
            if (dt <= 0f || frequency <= 0f) return;
            float omega = 2f * Mathf.PI * frequency;
            float zeta = Mathf.Max(0f, damping);
            float offset = value - target;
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
                value = target + nextOffset;
                velocity = nextVelocity;
                return;
            }
            if (zeta <= 1.0001f)
            {
                float decay = Mathf.Exp(-omega * dt);
                float coefficient = velocity + omega * offset;
                value = target + decay * (offset + coefficient * dt);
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
            value = target + a * e1 + b * e2;
            velocity = a * r1 * e1 + b * r2 * e2;
        }

        private static AudioClip CreateGunshotClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.24f;
            int count = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[count];
            uint noise = 0x9E3779B9u;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;
                float white = ((noise & 0xFFFFu) / 32767.5f) - 1f;
                float body = Mathf.Sin(2f * Mathf.PI * (72f - 18f * t) * t) * 0.42f;
                float crack = white * Mathf.Exp(-t * 58f) * 0.72f;
                float tail = white * Mathf.Exp(-t * 17f) * 0.16f;
                samples[i] = Mathf.Clamp((body * Mathf.Exp(-t * 22f)) + crack + tail, -1f, 1f);
            }
            var clip = AudioClip.Create("Shouter_Rifle_Report", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateReloadClip()
        {
            const int sampleRate = 22050;
            const float duration = 0.19f;
            int count = Mathf.CeilToInt(sampleRate * duration);
            var samples = new float[count];
            uint noise = 0xA341316Cu;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)sampleRate;
                noise ^= noise << 13;
                noise ^= noise >> 17;
                noise ^= noise << 5;
                float white = ((noise & 0xFFFFu) / 32767.5f) - 1f;
                float firstClick = Mathf.Exp(-Mathf.Abs(t - 0.025f) * 260f);
                float secondClick = Mathf.Exp(-Mathf.Abs(t - 0.115f) * 190f);
                float resonance = Mathf.Sin(2f * Mathf.PI * 920f * t) * 0.12f;
                samples[i] = Mathf.Clamp(white * (firstClick * 0.34f + secondClick * 0.27f) + resonance * (firstClick + secondClick), -1f, 1f);
            }
            var clip = AudioClip.Create("Shouter_Magazine_Handling", count, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void SpawnImpact(Vector3 point, Vector3 normal)
        {
            if (!sharedImpactMesh)
            {
                sharedImpactMesh = new Mesh { name = "Shouter Impact Quad" };
                sharedImpactMesh.vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f),
                    new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(0.5f, 0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f)
                };
                sharedImpactMesh.uv = new[]
                {
                    new Vector2(0f, 0f), new Vector2(1f, 0f),
                    new Vector2(1f, 1f), new Vector2(0f, 1f)
                };
                sharedImpactMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
                sharedImpactMesh.RecalculateNormals();
                sharedImpactMesh.UploadMeshData(true);
            }

            if (!sharedImpactMaterial)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (!shader) return;
                sharedImpactMaterial = new Material(shader)
                {
                    name = "Shouter Impact Amber",
                    color = new Color(1f, 0.62f, 0.24f, 1f)
                };
            }

            if (impactPool == null || impactExpiry == null)
            {
                impactPool = new GameObject[ImpactPoolCapacity];
                impactExpiry = new float[ImpactPoolCapacity];
                nextImpact = 0;
            }

            int index = nextImpact++ % ImpactPoolCapacity;
            GameObject impact = impactPool[index];
            if (!impact)
            {
                impact = new GameObject("Pooled impact spark");
                var filter = impact.AddComponent<MeshFilter>();
                filter.sharedMesh = sharedImpactMesh;
                var renderer = impact.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = sharedImpactMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                impactPool[index] = impact;
            }

            impact.transform.SetPositionAndRotation(
                point + normal * 0.012f,
                Quaternion.LookRotation(normal.sqrMagnitude > 0.001f ? normal : Vector3.up));
            impact.transform.localScale = Vector3.one * 0.035f;
            impactExpiry[index] = Time.time + 0.16f;
            if (!impact.activeSelf) impact.SetActive(true);
        }

        private static void UpdateImpactPool()
        {
            if (impactPool == null || impactExpiry == null) return;
            float now = Time.time;
            for (int i = 0; i < impactPool.Length; i++)
            {
                GameObject impact = impactPool[i];
                if (impact && impact.activeSelf && now >= impactExpiry[i])
                    impact.SetActive(false);
            }
        }

        private void BuildViewWeapon()
        {
            Transform rigParent = transform.parent ? transform.parent : transform;
            if (rigParent != transform && rigParent.name == "CameraMotion" &&
                rigParent.parent && rigParent.parent.name == "BodyMount")
            {
                cameraMotion = rigParent;
                weaponPivot = new GameObject("WeaponPivot").transform;
                weaponPivot.SetParent(rigParent.parent, false);
                weaponPivot.localPosition = cameraMotion.localPosition;
                weaponPivot.localRotation = cameraMotion.localRotation;
            }
            else weaponPivot = transform;
            weaponMotion = new GameObject("WeaponMotion").transform;
            weaponMotion.SetParent(weaponPivot, false);
            weaponRoot = new GameObject("M4A1 Carbine - first person viewmodel").transform;
            weaponRoot.SetParent(weaponMotion, false);
            Debug.Log("SHOUTER_WEAPON_RIG_READY hierarchy=BodyMount/(CameraMotion,WeaponPivot/WeaponMotion/Gun) siblingOfCameraMotion=" + (cameraMotion && weaponPivot.parent == cameraMotion.parent));
            var importedCarbine = Resources.Load<GameObject>("M4_Carbine");
            var importedM4A1 = Resources.Load<GameObject>("M4A1");
            if (importedCarbine)
            {
                weaponRoot.localPosition = new Vector3(0.20f, -0.19f, 0.39f);
                var model = Instantiate(importedCarbine, weaponRoot, false);
                model.name = "User M4 Carbine modular PBR model";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                m4CarbineAnimator = model.GetComponent<M4CarbinePartAnimator>() ??
                                    model.AddComponent<M4CarbinePartAnimator>();
                muzzle = m4CarbineAnimator.Muzzle;
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = true;
                    renderer.forceRenderingOff = false;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                Debug.Log("SHOUTER_USER_M4_CARBINE_VIEWMODEL_READY renderers=" +
                          model.GetComponentsInChildren<Renderer>(true).Length +
                          " muzzle=" + (muzzle ? muzzle.name : "MISSING") +
                          " eject=" + (m4CarbineAnimator.EjectPoint ? m4CarbineAnimator.EjectPoint.name : "MISSING"));
            }
            else if (importedM4A1)
            {
                weaponRoot.localPosition = new Vector3(0.20f, -0.19f, 0.39f);
                var model = Instantiate(importedM4A1, weaponRoot, false);
                model.name = "Legacy M4A1 PBR fallback";
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                model.transform.localScale = Vector3.one * 0.72f;
                // Keep the source model's material slots and packed PBR textures. The previous
                // single-material override erased the authored surface detail and made the rifle
                // look like a flat dark block in the bodycam view.
                var weaponShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                int materialCount = 0;
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.enabled = true;
                    renderer.forceRenderingOff = false;
                    var sourceMaterials = renderer.sharedMaterials;
                    var convertedMaterials = new Material[sourceMaterials.Length];
                    for (int i = 0; i < sourceMaterials.Length; i++)
                    {
                        var source = sourceMaterials[i];
                        if (!source)
                        {
                            convertedMaterials[i] = null;
                            continue;
                        }

                        var converted = new Material(weaponShader)
                        {
                            name = source.name + " (URP PBR)"
                        };
                        Color baseColor = source.HasProperty("_BaseColor")
                            ? source.GetColor("_BaseColor")
                            : source.HasProperty("_Color") ? source.GetColor("_Color") : Color.white;
                        converted.color = baseColor;
                        if (converted.HasProperty("_BaseColor")) converted.SetColor("_BaseColor", baseColor);
                        if (source.HasProperty("_BaseMap") && converted.HasProperty("_BaseMap"))
                            converted.SetTexture("_BaseMap", source.GetTexture("_BaseMap"));
                        else if (source.HasProperty("_MainTex") && converted.HasProperty("_BaseMap"))
                            converted.SetTexture("_BaseMap", source.GetTexture("_MainTex"));
                        if (source.HasProperty("_BumpMap") && converted.HasProperty("_BumpMap"))
                            converted.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                        if (source.HasProperty("_MetallicGlossMap") && converted.HasProperty("_MetallicGlossMap"))
                            converted.SetTexture("_MetallicGlossMap", source.GetTexture("_MetallicGlossMap"));
                        if (source.HasProperty("_OcclusionMap") && converted.HasProperty("_OcclusionMap"))
                            converted.SetTexture("_OcclusionMap", source.GetTexture("_OcclusionMap"));
                        float metallic = source.HasProperty("_Metallic") ? source.GetFloat("_Metallic") : 0.55f;
                        float smoothness = source.HasProperty("_Smoothness")
                            ? source.GetFloat("_Smoothness")
                            : source.HasProperty("_Glossiness") ? source.GetFloat("_Glossiness") : 0.32f;
                        if (converted.HasProperty("_Metallic")) converted.SetFloat("_Metallic", metallic);
                        if (converted.HasProperty("_Smoothness")) converted.SetFloat("_Smoothness", smoothness);
                        convertedMaterials[i] = converted;
                        materialCount++;
                    }
                    renderer.sharedMaterials = convertedMaterials;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                Debug.Log("SHOUTER_M4A1_MODEL_READY source=Stein_Games_CC0_PBR meshRenderers=" +
                    model.GetComponentsInChildren<Renderer>(true).Length + " materials=" + materialCount);
            }
            else
            {
                weaponRoot.localPosition = new Vector3(0.235f, -0.205f, 0.43f);
            }

            if (!importedCarbine && !importedM4A1)
            {
            var receiver = MakeMaterial("M4A1 hard anodized receiver", new Color(0.045f, 0.052f, 0.055f), 0.72f, 0.34f);
            var handguard = MakeMaterial("M4A1 textured polymer handguard", new Color(0.075f, 0.082f, 0.078f), 0.08f, 0.24f);
            var steel = MakeMaterial("M4A1 parkerized steel", new Color(0.16f, 0.17f, 0.16f), 0.82f, 0.42f);
            var rubber = MakeMaterial("M4A1 rubber furniture", new Color(0.035f, 0.04f, 0.038f), 0.02f, 0.2f);
            var lens = MakeMaterial("Optic coated glass", new Color(0.055f, 0.105f, 0.09f), 0.28f, 0.88f);

            // M4A1 profile: separate upper/lower receiver, buffer tube, collapsible stock,
            // 30-round STANAG magazine, quad-rail handguard and 14.5-inch barrel.
            Part("M4A1 upper receiver", new Vector3(0f, 0.005f, 0.005f), new Vector3(0.105f, 0.105f, 0.38f), receiver);
            Part("M4A1 lower receiver", new Vector3(0f, -0.071f, -0.025f), new Vector3(0.098f, 0.072f, 0.29f), receiver);
            Part("Upper receiver carry rail", new Vector3(0f, 0.066f, 0.035f), new Vector3(0.056f, 0.018f, 0.37f), steel);
            Part("Forward handguard", new Vector3(0f, 0.0f, 0.285f), new Vector3(0.092f, 0.086f, 0.265f), handguard);
            RoundPart("Delta ring", PrimitiveType.Cylinder, new Vector3(0f, 0.0f, 0.155f),
                new Vector3(0.105f, 0.026f, 0.105f), steel, new Vector3(90f, 0f, 0f));
            RoundPart("14.5 inch barrel", PrimitiveType.Cylinder, new Vector3(0f, -0.004f, 0.51f),
                new Vector3(0.031f, 0.145f, 0.031f), steel, new Vector3(90f, 0f, 0f));
            RoundPart("Front sight gas block", PrimitiveType.Cylinder, new Vector3(0f, 0.005f, 0.445f),
                new Vector3(0.052f, 0.038f, 0.052f), receiver, new Vector3(90f, 0f, 0f));
            Part("Front sight tower", new Vector3(0f, 0.079f, 0.455f), new Vector3(0.014f, 0.12f, 0.018f), steel);
            Part("Front sight ears", new Vector3(0f, 0.13f, 0.455f), new Vector3(0.09f, 0.018f, 0.018f), steel);
            RoundPart("A2 birdcage flash hider", PrimitiveType.Cylinder, new Vector3(0f, -0.004f, 0.655f),
                new Vector3(0.043f, 0.04f, 0.043f), steel, new Vector3(90f, 0f, 0f));

            // Four-sided rail teeth and cooling slots, kept as separate low-cost details.
            for (int i = 0; i < 10; i++)
            {
                float z = 0.19f + i * 0.021f;
                Part("Picatinny top rail tooth", new Vector3(0f, 0.103f, z), new Vector3(0.064f, 0.012f, 0.012f), steel);
                if (i % 2 == 0)
                {
                    Part("Left handguard cooling slot", new Vector3(-0.047f, 0.0f, z), new Vector3(0.006f, 0.032f, 0.012f), receiver);
                    Part("Right handguard cooling slot", new Vector3(0.047f, 0.0f, z), new Vector3(0.006f, 0.032f, 0.012f), receiver);
                }
            }
            Part("Left side accessory rail", new Vector3(-0.054f, 0.0f, 0.29f), new Vector3(0.014f, 0.045f, 0.20f), steel);
            Part("Right side accessory rail", new Vector3(0.054f, 0.0f, 0.29f), new Vector3(0.014f, 0.045f, 0.20f), steel);

            // Real AR-pattern controls: ejection-port cover, forward assist, bolt catch,
            // magazine release, selector and trigger guard.
            Part("Ejection port recess", new Vector3(0.055f, 0.018f, 0.015f), new Vector3(0.012f, 0.048f, 0.115f), rubber);
            Part("Ejection port cover", new Vector3(0.064f, 0.021f, 0.015f), new Vector3(0.012f, 0.04f, 0.105f), steel);
            RoundPart("Forward assist", PrimitiveType.Cylinder, new Vector3(0.062f, -0.005f, -0.105f),
                new Vector3(0.018f, 0.018f, 0.018f), steel, new Vector3(0f, 0f, 90f));
            Part("Bolt catch", new Vector3(0.058f, -0.045f, -0.04f), new Vector3(0.012f, 0.048f, 0.075f), steel);
            Part("Magazine release button", new Vector3(0.057f, -0.075f, 0.06f), new Vector3(0.014f, 0.025f, 0.03f), steel);
            Part("Selector switch", new Vector3(-0.057f, -0.055f, -0.075f), new Vector3(0.012f, 0.025f, 0.055f), steel);
            Part("Trigger", new Vector3(0f, -0.13f, -0.065f), new Vector3(0.012f, 0.05f, 0.022f), steel);
            Part("Trigger guard", new Vector3(0f, -0.13f, -0.055f), new Vector3(0.055f, 0.012f, 0.105f), steel);

            // Telescoping stock and buffer tube.
            RoundPart("Buffer tube", PrimitiveType.Cylinder, new Vector3(0f, -0.022f, -0.255f),
                new Vector3(0.052f, 0.14f, 0.052f), steel, new Vector3(90f, 0f, 0f));
            Part("Collapsible M4 stock", new Vector3(0f, -0.035f, -0.365f), new Vector3(0.088f, 0.105f, 0.205f), rubber);
            Part("Stock cheek rest", new Vector3(0f, 0.025f, -0.365f), new Vector3(0.092f, 0.025f, 0.19f), handguard);
            Part("Stock butt pad", new Vector3(0f, -0.04f, -0.475f), new Vector3(0.095f, 0.12f, 0.018f), rubber);
            Part("Stock adjustment latch", new Vector3(-0.052f, -0.09f, -0.37f), new Vector3(0.012f, 0.035f, 0.08f), steel);

            // A2 pistol grip and curved 30-round STANAG magazine.
            RoundPart("A2 pistol grip", PrimitiveType.Capsule, new Vector3(0f, -0.155f, -0.12f),
                new Vector3(0.062f, 0.09f, 0.066f), rubber, new Vector3(-12f, 0f, 0f));
            Part("STANAG 30-round magazine", new Vector3(0f, -0.175f, 0.07f), new Vector3(0.072f, 0.19f, 0.115f), steel,
                new Vector3(-8f, 0f, 0f));
            Part("Magazine floor plate", new Vector3(0f, -0.276f, 0.056f), new Vector3(0.078f, 0.018f, 0.12f), rubber);

            // Compact red-dot optic and magnifier: recognizable real-world accessories.
            Part("Optic riser", new Vector3(0f, 0.09f, 0.015f), new Vector3(0.068f, 0.028f, 0.105f), steel);
            RoundPart("Micro red-dot optic housing", PrimitiveType.Cylinder, new Vector3(0f, 0.145f, 0.035f),
                new Vector3(0.058f, 0.055f, 0.058f), receiver, new Vector3(90f, 0f, 0f));
            Part("Red-dot optic lens", new Vector3(0f, 0.145f, 0.067f), new Vector3(0.044f, 0.042f, 0.008f), lens);
            Part("3x magnifier housing", new Vector3(0f, 0.145f, -0.105f), new Vector3(0.072f, 0.068f, 0.10f), receiver);
            Part("Magnifier rear lens", new Vector3(0f, 0.145f, -0.157f), new Vector3(0.05f, 0.05f, 0.008f), lens);
            Part("Optic adjustment turret", new Vector3(0.04f, 0.18f, 0.02f), new Vector3(0.018f, 0.035f, 0.035f), steel);

            // Front sling loop, rear QD point, and muzzle alignment.
            Part("Front sling swivel", new Vector3(-0.05f, -0.045f, 0.40f), new Vector3(0.014f, 0.045f, 0.035f), steel);
            Part("Rear sling plate", new Vector3(0.05f, -0.015f, -0.29f), new Vector3(0.014f, 0.04f, 0.045f), steel);

            }

            if (!muzzle)
            {
                muzzle = new GameObject("Muzzle - M4A1 fallback").transform;
                muzzle.SetParent(weaponRoot, false);
                muzzle.localPosition = new Vector3(0f, -0.004f,
                    importedCarbine ? 0.68f : importedM4A1 ? 0.78f : 0.69f);
            }

            var flash = new GameObject("Muzzle flash light");
            flash.transform.SetParent(muzzle, false);
            muzzleLight = flash.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.range = 2.2f;
            muzzleLight.color = new Color(1f, 0.68f, 0.34f);
            muzzleLight.intensity = 0f;

            var tracerObject = new GameObject("Shot tracer");
            tracerObject.transform.SetParent(weaponRoot, false);
            tracer = tracerObject.AddComponent<LineRenderer>();
            tracer.positionCount = 2;
            tracer.startWidth = 0.012f;
            tracer.endWidth = 0.001f;
            tracer.material = new Material(Shader.Find("Sprites/Default"));
            tracer.startColor = new Color(1f, 0.82f, 0.55f, 0.8f);
            tracer.endColor = new Color(1f, 0.5f, 0.2f, 0f);
            tracer.enabled = false;
            tracer.useWorldSpace = true;
        }

        private void RoundPart(string name, PrimitiveType shape, Vector3 position, Vector3 scale,
            Material material, Vector3 rotation)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(weaponRoot, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.transform.localEulerAngles = rotation;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(part.GetComponent<Collider>());
        }

        private void Part(string name, Vector3 position, Vector3 scale, Material material, Vector3? rotation = null)
        {
            var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(weaponRoot, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            if (rotation.HasValue) part.transform.localEulerAngles = rotation.Value;
            part.GetComponent<Renderer>().sharedMaterial = material;
            Destroy(part.GetComponent<Collider>());
        }

        private static Material MakeMaterial(string name, Color color, float metallic, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            return material;
        }
    }
}
