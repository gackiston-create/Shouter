using UnityEngine;

namespace Shouter.Gameplay
{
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
        private Transform bodyMount;
        private Transform cameraMotion;
        private Vector3 baseMotionPosition;
        private float mountY;
        private float mountYVelocity;
        private Vector3 basePosition;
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
        private float distanceSinceStep;
        private Vector3 lastPosition;
        private int stepSide = 1;
        private float currentPitch;
        private float currentYaw;
        private float currentRoll;
        private float noiseSeed;

        private void Awake()
        {
            if (!explorer) explorer = GetComponentInParent<FirstPersonExplorer>();
            if (!bodyCamera) bodyCamera = GetComponent<Camera>();
            weapon = GetComponent<WeaponController>();
            if (transform.parent && transform.parent.name == "CameraMotion") cameraMotion = transform.parent;
            if (transform.parent && transform.parent.parent && transform.parent.parent.name == "BodyMount")
                bodyMount = transform.parent.parent;
            if (cameraMotion) baseMotionPosition = cameraMotion.localPosition;
            else baseMotionPosition = bodyCamera ? bodyCamera.transform.localPosition : Vector3.zero;
            if (bodyMount) mountY = bodyMount.localPosition.y;
            if (bodyCamera) basePosition = bodyCamera.transform.localPosition;
            if (explorer) lastPosition = explorer.transform.position;
            noiseSeed = Random.value * 100f;
        }

        private void LateUpdate()
        {
            if (!explorer || !bodyCamera) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            if (dt <= 0f) return;

            UpdateFootContacts(dt);
            if (bodyMount)
            {
                Spring(ref mountY, ref mountYVelocity, explorer.CameraHeight, 12f, 1f, dt);
                bodyMount.localPosition = new Vector3(0f, mountY, 0.1f);
            }
            float speed01 = explorer.NormalizedSpeed;
            float speed = explorer.PlanarSpeed;
            float now = Time.time;
            float breathing = Mathf.Sin(now * breathingFrequency * Mathf.PI * 2f);
            float idleNoise = (Mathf.PerlinNoise(noiseSeed, now * 0.7f) - 0.5f) * 0.15f;
            float breathingAngle = breathing * breathingPitch;
            float targetRoll = -explorer.MoveInput.x * Mathf.Lerp(1.2f, 2f, speed01) + explorer.LeanAmount * 15f;
            currentRoll = Mathf.SmoothDamp(currentRoll, targetRoll, ref rollVelocity, 0.12f);

            Spring(ref springY, ref springYVelocity, 0f, springFrequency, springDamping, dt);
            Spring(ref springX, ref springXVelocity, 0f, springFrequency, springDamping, dt);
            Spring(ref springRoll, ref springRollVelocity, 0f, springFrequency, springDamping, dt);
            Spring(ref leanX, ref leanXVelocity, explorer.LeanAmount * 0.25f, 5f, 0.9f, dt);

            Transform motion = cameraMotion ? cameraMotion : bodyCamera.transform;
            Vector3 local = motion.localPosition;
            local.x = baseMotionPosition.x + springX + leanX;
            local.y = baseMotionPosition.y + breathing * breathingVertical + springY;
            local.z = baseMotionPosition.z;
            motion.localPosition = local;

            Vector3 kick = weapon ? weapon.CameraKick : Vector3.zero;
            float targetPitch = explorer.CameraPitch - breathingAngle - idleNoise - kick.x;
            float targetYaw = explorer.CameraYawOffset + kick.y;
            currentPitch = Mathf.SmoothDampAngle(currentPitch, targetPitch, ref pitchVelocity, 0.055f);
            currentYaw = Mathf.SmoothDampAngle(currentYaw, targetYaw, ref yawVelocity, 0.07f);
            Quaternion target = Quaternion.Euler(currentPitch, currentYaw, currentRoll + springRoll + kick.z);
            motion.localRotation = Quaternion.Slerp(motion.localRotation,
                target, 1f - Mathf.Exp(-18f * dt));

            float targetFov = weapon && weapon.IsAiming && !explorer.IsSprinting ? 60f : 70f;
            bodyCamera.fieldOfView = Mathf.SmoothDamp(bodyCamera.fieldOfView, targetFov, ref fovVelocity, 0.22f);
        }

        private void UpdateFootContacts(float dt)
        {
            Vector3 position = explorer.transform.position;
            float moved = Vector3.Distance(position, lastPosition);
            lastPosition = position;
            if (!explorer.IsGrounded || speedIsTiny(moved, dt)) return;
            distanceSinceStep += moved;
            float stepLength = explorer.IsCrouching ? 0.48f : explorer.IsSprinting ? 0.62f : 0.55f;
            while (distanceSinceStep >= stepLength)
            {
                distanceSinceStep -= stepLength;
                float impulse = explorer.IsSprinting ? sprintStepImpulse : walkStepImpulse;
                springYVelocity += impulse * stepSide;
                springXVelocity += impulse * 0.6f * stepSide;
                springRollVelocity += stepSide * (explorer.IsSprinting ? 1.5f : 0.6f);
                stepSide *= -1;
            }
        }

        private static bool speedIsTiny(float distance, float dt) => distance < Mathf.Max(0.0005f, dt * 0.02f);

        private static void Spring(ref float x, ref float velocity, float target, float frequency, float damping, float dt)
        {
            float w = 2f * Mathf.PI * frequency;
            float det = 1f + 2f * dt * damping * w + dt * dt * w * w;
            float next = (x * (1f + 2f * dt * damping * w) + dt * velocity +
                          dt * dt * w * w * target) / det;
            velocity = (velocity + dt * w * w * (target - x)) / det;
            x = next;
        }
    }
}