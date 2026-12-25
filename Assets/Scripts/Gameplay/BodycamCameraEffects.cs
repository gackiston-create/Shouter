using UnityEngine;

namespace Shouter.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BodycamCameraEffects : MonoBehaviour
    {
        [SerializeField] private FirstPersonExplorer explorer;
        [SerializeField] private Camera bodyCamera;
        [SerializeField] private float walkBobAmount = 0.012f;
        [SerializeField] private float sprintBobAmount = 0.023f;
        [SerializeField] private float movementRoll = 1.15f;
        [SerializeField] private float microShake = 0.0014f;

        private float gaitPhase;
        private float fovVelocity;
        private float rollVelocity;
        private float currentRoll;
        private Vector3 basePosition;
        private WeaponController weapon;

        private void Awake()
        {
            if (!explorer) explorer = GetComponentInParent<FirstPersonExplorer>();
            if (!bodyCamera) bodyCamera = GetComponent<Camera>();
            weapon = GetComponent<WeaponController>();
            if (bodyCamera)
            {
                basePosition = bodyCamera.transform.localPosition;
            }
        }

        private void LateUpdate()
        {
            if (!explorer || !bodyCamera) return;

            float speed = explorer.PlanarSpeed;
            float speed01 = explorer.NormalizedSpeed;
            float dt = Time.deltaTime;
            float cadence = explorer.IsCrouching ? 1.8f : (explorer.IsSprinting ? 1.2f : 2.25f);
            gaitPhase += speed * cadence * dt;

            float bobAmount = Mathf.Lerp(walkBobAmount, sprintBobAmount, speed01);
            float bobY = Mathf.Sin(gaitPhase * 2f) * bobAmount * Mathf.Clamp01(speed / 0.7f);
            float bobX = Mathf.Sin(gaitPhase) * bobAmount * 0.48f * Mathf.Clamp01(speed / 0.7f);

            Vector2 input = explorer.MoveInput;
            float targetRoll = -input.x * movementRoll * Mathf.Clamp01(speed / 1.2f);
            currentRoll = Mathf.SmoothDamp(currentRoll, targetRoll, ref rollVelocity, 0.16f);

            float noiseX = (Mathf.PerlinNoise(Time.time * 7.1f, 0.31f) - 0.5f) * microShake;
            float noiseY = (Mathf.PerlinNoise(0.73f, Time.time * 8.3f) - 0.5f) * microShake;

            Vector3 local = bodyCamera.transform.localPosition;
            local.x = bobX + noiseX;
            local.y = explorer.CameraHeight + bobY + noiseY;
            local.z = basePosition.z;
            bodyCamera.transform.localPosition = local;

            Vector3 kick = weapon ? weapon.CameraKick : Vector3.zero;
            float inertialYaw = (Mathf.PerlinNoise(Time.time * 1.7f, 9.1f) - 0.5f) * 0.08f;
            Quaternion target = Quaternion.Euler(
                explorer.CameraPitch - Mathf.Clamp(speed01 * 0.65f, 0f, 0.65f) - kick.x,
                kick.y + inertialYaw,
                currentRoll + kick.z);
            bodyCamera.transform.localRotation = Quaternion.Slerp(
                bodyCamera.transform.localRotation, target, 1f - Mathf.Exp(-10f * dt));

            float targetFov = weapon && weapon.IsAiming && !explorer.IsSprinting ? 60f :
                explorer.IsSprinting ? 72f : 70f;
            bodyCamera.fieldOfView = Mathf.SmoothDamp(
                bodyCamera.fieldOfView, targetFov, ref fovVelocity, 0.28f);
        }
    }
}
