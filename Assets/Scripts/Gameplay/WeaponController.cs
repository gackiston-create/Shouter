using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class WeaponController : MonoBehaviour
    {
        [Header("Weapon handling")]
        [SerializeField] private float weaponMass = 3.4f;
        [SerializeField] private float positionStiffness = 34f;
        [SerializeField] private float positionDamping = 10f;
        [SerializeField] private float rotationStiffness = 42f;
        [SerializeField] private float rotationDamping = 11f;
        [SerializeField] private float fireInterval = 0.105f;
        [SerializeField] private int magazineSize = 30;
        [SerializeField] private int reserveAmmo = 120;
        [SerializeField] private float reloadDuration = 2.15f;
        [SerializeField] private float baseSpreadDegrees = 0.22f;
        [SerializeField] private float movingSpreadDegrees = 1.1f;
        [SerializeField] private float damage = 34f;
        [SerializeField] private float range = 120f;

        private Transform weaponRoot;
        private Transform muzzle;
        private Light muzzleLight;
        private LineRenderer tracer;
        private Camera aimCamera;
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
        private bool reloadRequested;
        private float shotNoise;
        private static Material sharedImpactMaterial;
        private AudioSource weaponAudio;
        private static AudioClip gunshotClip;
        private static AudioClip reloadClip;

        public int Magazine => magazine;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading => reloading;
        public Vector3 CameraKick => cameraKick;
        public float WeaponMass => weaponMass;

        private void Awake()
        {
            aimCamera = GetComponent<Camera>();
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
            if (!Application.isMobilePlatform)
            {
                if (Input.GetMouseButton(0)) fireRequested = true;
                if (Input.GetKeyDown(KeyCode.R)) reloadRequested = true;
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
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            Vector3 targetPosition = new Vector3(-aimDelta.x * 0.0008f, -aimDelta.y * 0.00055f, 0f);
            positionVelocity += (targetPosition - positionOffset) * (positionStiffness / weaponMass) * dt;
            positionVelocity *= Mathf.Exp(-positionDamping / weaponMass * dt);
            positionOffset += positionVelocity * dt;

            rotationVelocity += (-rotationOffset) * (rotationStiffness / weaponMass) * dt;
            rotationVelocity *= Mathf.Exp(-rotationDamping / weaponMass * dt);
            rotationOffset += rotationVelocity * dt;

            cameraKickVelocity += -cameraKick * 26f * dt;
            cameraKickVelocity *= Mathf.Exp(-8.5f * dt);
            cameraKick += cameraKickVelocity * dt;

            weaponRoot.localPosition = new Vector3(0.235f, -0.205f, 0.43f) + positionOffset;
            weaponRoot.localRotation = Quaternion.Euler(rotationOffset);
            aimDelta = Vector2.Lerp(aimDelta, Vector2.zero, 1f - Mathf.Exp(-8f * dt));
        }

        public void AddLookDelta(Vector2 delta)
        {
            aimDelta += Vector2.ClampMagnitude(delta, 45f);
        }

        public void RequestFire() => fireRequested = true;
        public void RequestReload() => reloadRequested = true;

        private void BeginReload()
        {
            if (reloading || magazine >= magazineSize || reserveAmmo <= 0) return;
            reloading = true;
            reloadEndTime = Time.time + reloadDuration;
            if (weaponAudio && reloadClip) weaponAudio.PlayOneShot(reloadClip, 0.72f);
        }

        private void FireShot()
        {
            nextShotTime = Time.time + fireInterval;
            magazine--;
            if (weaponAudio && gunshotClip) weaponAudio.PlayOneShot(gunshotClip, 0.9f);

            float movement = Mathf.Clamp01(GetComponentInParent<FirstPersonExplorer>()?.NormalizedSpeed ?? 0f);
            float spread = baseSpreadDegrees + movingSpreadDegrees * movement;
            Vector3 direction = aimCamera.transform.forward;
            direction = Quaternion.Euler(
                Random.Range(-spread, spread),
                Random.Range(-spread, spread), 0f) * direction;

            Vector3 origin = aimCamera.transform.position;
            Vector3 end = origin + direction * range;
            RaycastHit[] hits = Physics.RaycastAll(origin, direction, range, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.transform.IsChildOf(transform)) continue;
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

            // Recoil is a coupled impulse: heavier weapon mass reduces angular and translational response.
            float massScale = 3.4f / Mathf.Max(0.7f, weaponMass);
            rotationVelocity += new Vector3(-Random.Range(1.05f, 1.55f), Random.Range(-0.22f, 0.22f),
                Random.Range(-0.18f, 0.18f)) * massScale * 8.5f;
            positionVelocity += new Vector3(Random.Range(-0.006f, 0.006f), 0.012f, -0.035f) * massScale * 7f;
            cameraKickVelocity += new Vector3(Random.Range(0.72f, 1.08f), Random.Range(-0.2f, 0.2f),
                Random.Range(-0.25f, 0.25f)) * massScale * 4.8f;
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
            var impact = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            impact.name = "Transient impact spark";
            impact.transform.position = point + normal * 0.012f;
            impact.transform.localScale = Vector3.one * 0.035f;
            var renderer = impact.GetComponent<Renderer>();
            if (!sharedImpactMaterial)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                if (shader)
                {
                    sharedImpactMaterial = new Material(shader);
                    sharedImpactMaterial.color = new Color(1f, 0.62f, 0.24f, 1f);
                }
            }
            if (sharedImpactMaterial) renderer.sharedMaterial = sharedImpactMaterial;
            Destroy(impact.GetComponent<Collider>());
            Destroy(impact, 0.16f);
        }

        private void BuildViewWeapon()
        {
            weaponRoot = new GameObject("Weapon Viewmodel - weighted rifle").transform;
            weaponRoot.SetParent(transform, false);
            weaponRoot.localPosition = new Vector3(0.235f, -0.205f, 0.43f);

            var dark = MakeMaterial("Rifle anodized alloy", new Color(0.055f, 0.067f, 0.074f), 0.78f, 0.62f);
            var polymer = MakeMaterial("Rifle polymer", new Color(0.105f, 0.115f, 0.12f), 0.12f, 0.38f);
            var steel = MakeMaterial("Rifle worn steel", new Color(0.24f, 0.26f, 0.27f), 0.82f, 0.72f);

            Part("Upper receiver", new Vector3(0f, 0f, 0f), new Vector3(0.105f, 0.105f, 0.37f), dark);
            Part("Handguard", new Vector3(0f, -0.008f, 0.27f), new Vector3(0.092f, 0.085f, 0.27f), polymer);
            Part("Barrel", new Vector3(0f, -0.006f, 0.49f), new Vector3(0.026f, 0.026f, 0.28f), steel);
            Part("Muzzle brake", new Vector3(0f, -0.006f, 0.635f), new Vector3(0.052f, 0.052f, 0.07f), dark);
            Part("Stock", new Vector3(0f, -0.025f, -0.31f), new Vector3(0.078f, 0.09f, 0.29f), polymer);
            Part("Pistol grip", new Vector3(0f, -0.12f, -0.13f), new Vector3(0.065f, 0.18f, 0.075f), polymer,
                new Vector3(-12f, 0f, 0f));
            Part("Magazine", new Vector3(0f, -0.16f, 0.08f), new Vector3(0.07f, 0.19f, 0.12f), dark,
                new Vector3(-8f, 0f, 0f));
            Part("Optic mount", new Vector3(0f, 0.082f, 0.03f), new Vector3(0.065f, 0.025f, 0.12f), steel);
            Part("Optic housing", new Vector3(0f, 0.13f, 0.035f), new Vector3(0.065f, 0.07f, 0.105f), dark);
            Part("Front sight", new Vector3(0f, 0.068f, 0.43f), new Vector3(0.018f, 0.04f, 0.035f), steel);
            muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(weaponRoot, false);
            muzzle.localPosition = new Vector3(0f, -0.006f, 0.68f);

            var flash = new GameObject("Muzzle flash light");
            flash.transform.SetParent(muzzle, false);
            muzzleLight = flash.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.range = 3.2f;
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
