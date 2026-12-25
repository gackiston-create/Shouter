using UnityEngine;

namespace Shouter.Gameplay
{
    /// <summary>
    /// Drives the independently modelled M4 Carbine controls and magazine.
    /// The source FBX deliberately contains separate rigid meshes rather than
    /// baked animation clips, so all movement is authored against its helper pivots.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class M4CarbinePartAnimator : MonoBehaviour
    {
        private const float MagazineReleaseDistance = 0.0015f;
        private const float MagazineDropDistance = 0.06f;
        private const float BoltTravel = 0.06f;

        private Transform magazine;
        private Transform magazineParent;
        private Transform boltCarrier;
        private Transform chargingHandle;
        private Transform trigger;
        private Transform magazineRelease;
        private Transform boltRelease;
        private Transform ejectPoint;
        private Transform muzzlePoint;
        private Transform aimPoint;
        private Transform rightHandIk;
        private Transform leftHandIk;
        private GameObject magazineTemplate;

        private Vector3 magazineHomePosition;
        private Quaternion magazineHomeRotation;
        private Vector3 boltHomePosition;
        private Quaternion boltHomeRotation;
        private Vector3 chargingHomePosition;
        private Quaternion triggerHomeRotation;
        private Vector3 magazineReleaseHomePosition;
        private Vector3 boltReleaseHomePosition;

        private Transform droppedMagazine;
        private Vector3 droppedMagazineStartPosition;
        private Quaternion droppedMagazineStartRotation;
        private float fireElapsed = -1f;
        private float reloadElapsed;
        private float reloadDuration = 2.15f;
        private bool reloadRunning;
        private bool emptyReload;
        private bool magazineRemoved;
        private bool magazineInserted;
        private bool lockBoltOpenAfterShot;
        private static Material casingMaterial;

        public Transform Muzzle => muzzlePoint;
        public Transform EjectPoint => ejectPoint;
        public Transform AimPoint => aimPoint;
        public Transform RightHandIK => rightHandIk;
        public Transform LeftHandIK => leftHandIk;
        public bool IsReloading => reloadRunning;

        private void Awake()
        {
            CacheModelParts();
        }

        private void CacheModelParts()
        {
            magazine = FindPart("Magazine");
            magazineParent = magazine ? magazine.parent : transform;
            var magazineSocket = FindPart("Magazine_Socket");
            magazineHomePosition = magazineSocket ? magazineSocket.localPosition :
                magazine ? magazine.localPosition : Vector3.zero;
            magazineHomeRotation = magazine ? magazine.localRotation : Quaternion.identity;

            boltCarrier = FindPart("BoltCarrier");
            boltHomePosition = boltCarrier ? boltCarrier.localPosition : Vector3.zero;
            boltHomeRotation = boltCarrier ? boltCarrier.localRotation : Quaternion.identity;

            chargingHandle = FindPart("ChargingHandle");
            chargingHomePosition = chargingHandle ? chargingHandle.localPosition : Vector3.zero;
            trigger = FindPart("Trigger");
            triggerHomeRotation = trigger ? trigger.localRotation : Quaternion.identity;
            magazineRelease = FindPart("MagRelease");
            magazineReleaseHomePosition = magazineRelease ? magazineRelease.localPosition : Vector3.zero;
            boltRelease = FindPart("BoltRelease");
            boltReleaseHomePosition = boltRelease ? boltRelease.localPosition : Vector3.zero;

            ejectPoint = FindPart("Eject_Point");
            muzzlePoint = FindPart("SuppressorMuzzle_Point") ?? FindPart("Muzzle_Point");
            aimPoint = FindPart("Aim_Point");
            rightHandIk = FindPart("RightHand_IK");
            leftHandIk = FindPart("LeftHand_IK");

            if (magazine && !magazineTemplate)
            {
                magazineTemplate = Instantiate(magazine.gameObject, transform, false);
                magazineTemplate.name = "__M4_Magazine_Template";
                magazineTemplate.SetActive(false);
            }
        }

        private Transform FindPart(string exactName)
        {
            var parts = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < parts.Length; i++)
                if (parts[i].name == exactName)
                    return parts[i];
            return null;
        }

        private void Update()
        {
            UpdateFireAnimation();
            if (reloadRunning)
                UpdateReloadAnimation();
        }

        public void PlayFire(bool lockBoltOpen)
        {
            if (reloadRunning) return;
            fireElapsed = 0f;
            lockBoltOpenAfterShot = lockBoltOpen;
            EjectCasing();
        }

        public void BeginReload(bool emptyMagazine, float duration)
        {
            if (reloadRunning || !magazine || !magazineTemplate) return;

            reloadRunning = true;
            emptyReload = emptyMagazine;
            reloadElapsed = 0f;
            reloadDuration = Mathf.Max(0.8f, duration);
            magazineRemoved = false;
            magazineInserted = false;
            fireElapsed = -1f;
            lockBoltOpenAfterShot = false;
            lockBoltOpenAfterShot = false;
            if (trigger) trigger.localRotation = triggerHomeRotation;
            if (boltCarrier) boltCarrier.localPosition = boltHomePosition;
        }

        private void UpdateFireAnimation()
        {
            if (fireElapsed < 0f || reloadRunning) return;

            fireElapsed += Time.deltaTime;
            float triggerPulse = 1f - Mathf.Clamp01(fireElapsed / 0.075f);
            if (trigger)
                trigger.localRotation = triggerHomeRotation * Quaternion.Euler(15f * triggerPulse, 0f, 0f);

            if (boltCarrier)
            {
                if (lockBoltOpenAfterShot)
                {
                    float lockBack = Smooth01(Mathf.InverseLerp(0f, 0.10f, fireElapsed));
                    boltCarrier.localPosition = Vector3.Lerp(
                        boltHomePosition, boltHomePosition + Vector3.back * BoltTravel, lockBack);
                }
                else
                {
                    float cycle = Mathf.Sin(Mathf.Clamp01(fireElapsed / 0.105f) * Mathf.PI);
                    boltCarrier.localPosition = boltHomePosition + Vector3.back * (0.018f * cycle);
                }
                boltCarrier.localRotation = boltHomeRotation;
            }

            if (fireElapsed >= 0.12f)
            {
                if (trigger) trigger.localRotation = triggerHomeRotation;
                if (boltCarrier && !lockBoltOpenAfterShot)
                    boltCarrier.localPosition = boltHomePosition;
                fireElapsed = -1f;
            }
        }

        private void UpdateReloadAnimation()
        {
            reloadElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(reloadElapsed / reloadDuration);

            // An empty M4 locks the carrier to the rear after its last round.
            // If reload starts before the final-shot animation finishes, complete that lockback first.
            if (emptyReload && boltCarrier && t < 0.10f)
            {
                float lockBack = Smooth01(Mathf.InverseLerp(0f, 0.10f, t));
                boltCarrier.localPosition = Vector3.Lerp(
                    boltHomePosition, boltHomePosition + Vector3.back * BoltTravel, lockBack);
            }

            if (magazineRelease)
            {
                float press = WindowPulse(t, 0.015f, 0.105f);
                magazineRelease.localPosition =
                    magazineReleaseHomePosition + Vector3.right * (MagazineReleaseDistance * press);
            }

            if (!magazineRemoved && t >= 0.19f)
                RemoveMagazine();

            if (droppedMagazine)
            {
                float drop = Smooth01(Mathf.InverseLerp(0.19f, 0.39f, t));
                droppedMagazine.localPosition = droppedMagazineStartPosition +
                    new Vector3(0f, -MagazineDropDistance * drop, 0.035f * drop);
                droppedMagazine.localRotation = droppedMagazineStartRotation *
                    Quaternion.Euler(62f * drop, 0f, 18f * drop);
                if (t >= 0.48f)
                {
                    Destroy(droppedMagazine.gameObject, 1.7f);
                    droppedMagazine = null;
                }
            }

            if (!magazineInserted && t >= 0.49f)
                InsertMagazine();

            if (magazine && magazineInserted)
            {
                float seat = Smooth01(Mathf.InverseLerp(0.49f, 0.67f, t));
                magazine.localPosition = Vector3.Lerp(
                    magazineHomePosition + Vector3.down * 0.10f, magazineHomePosition, seat);
                magazine.localRotation = magazineHomeRotation;
            }

            if (emptyReload && t >= 0.72f)
                AnimateBoltRelease(t);

            if (t >= 1f)
            {
                if (magazineRelease)
                    magazineRelease.localPosition = magazineReleaseHomePosition;
                if (boltRelease)
                    boltRelease.localPosition = boltReleaseHomePosition;
                if (boltCarrier)
                    boltCarrier.localPosition = boltHomePosition;
                if (boltCarrier)
                    boltCarrier.localRotation = boltHomeRotation;
                reloadRunning = false;
                emptyReload = false;
                Debug.Log("SHOUTER_M4_RELOAD_ANIMATION_COMPLETE magazine=" + (magazine != null));
            }
        }

        private void RemoveMagazine()
        {
            magazineRemoved = true;
            if (!magazine) return;

            droppedMagazine = magazine;
            droppedMagazine.SetParent(transform.parent, true);
            droppedMagazineStartPosition = droppedMagazine.localPosition;
            droppedMagazineStartRotation = droppedMagazine.localRotation;
            magazine = null;
        }

        private void InsertMagazine()
        {
            magazineInserted = true;
            if (!magazineTemplate || !magazineParent) return;

            var replacement = Instantiate(magazineTemplate, magazineParent, false);
            replacement.name = "Magazine";
            replacement.SetActive(true);
            magazine = replacement.transform;
            magazine.localPosition = magazineHomePosition + Vector3.down * 0.10f;
            magazine.localRotation = magazineHomeRotation;
            magazine.localScale = magazineTemplate.transform.localScale;
        }

        private void AnimateBoltRelease(float t)
        {
            float press = WindowPulse(t, 0.72f, 0.86f);
            if (boltRelease)
                boltRelease.localPosition = boltReleaseHomePosition + Vector3.left *
                    (MagazineReleaseDistance * press);

            // The carrier remains locked rearward until the release button is pressed,
            // then returns forward once. It must not cycle back to the rear again.
            float release = Smooth01(Mathf.InverseLerp(0.72f, 0.86f, t));
            if (boltCarrier)
            {
                Vector3 lockedRear = boltHomePosition + Vector3.back * BoltTravel;
                boltCarrier.localPosition = Vector3.Lerp(lockedRear, boltHomePosition, release);
                boltCarrier.localRotation = boltHomeRotation;
            }
        }

        private void EjectCasing()
        {
            if (!ejectPoint) return;

            var casing = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            casing.name = "M4 spent casing";
            casing.transform.SetPositionAndRotation(
                ejectPoint.position,
                ejectPoint.rotation * Quaternion.Euler(90f, 0f, 0f));
            casing.transform.localScale = new Vector3(0.006f, 0.014f, 0.006f);

            var renderer = casing.GetComponent<Renderer>();
            if (!casingMaterial)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (shader)
                {
                    casingMaterial = new Material(shader) { name = "M4 cartridge brass" };
                    casingMaterial.color = new Color(0.58f, 0.34f, 0.12f);
                    if (casingMaterial.HasProperty("_Metallic")) casingMaterial.SetFloat("_Metallic", 0.82f);
                    if (casingMaterial.HasProperty("_Smoothness")) casingMaterial.SetFloat("_Smoothness", 0.72f);
                }
            }
            if (casingMaterial) renderer.sharedMaterial = casingMaterial;

            var body = casing.AddComponent<Rigidbody>();
            body.mass = 0.008f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 impulse = ejectPoint.right * Random.Range(0.75f, 1.25f) +
                              ejectPoint.up * Random.Range(0.25f, 0.65f) +
                              transform.forward * Random.Range(0.05f, 0.2f);
            body.AddForce(impulse, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * 0.035f, ForceMode.Impulse);
            Destroy(casing, 3f);
        }

        private static float WindowPulse(float value, float start, float end)
        {
            return Smooth01(Mathf.InverseLerp(start, start + 0.025f, value)) *
                   (1f - Smooth01(Mathf.InverseLerp(end - 0.025f, end, value)));
        }

        private static float Smooth01(float value)
        {
            value = Mathf.Clamp01(value);
            return value * value * (3f - 2f * value);
        }

        private void OnDestroy()
        {
            if (magazineTemplate)
                Destroy(magazineTemplate);
        }
    }
}