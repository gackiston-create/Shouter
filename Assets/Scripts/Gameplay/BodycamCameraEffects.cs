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
        private Quaternion lookRotation;
        private Vector3 basePosition;

        private void Awake()
        {
            if (!explorer) explorer = GetComponentInParent<FirstPersonExplorer>();
            if (!bodyCamera) bodyCamera = GetComponent<Camera>();
            if (bodyCamera)
            {
                basePosition = bodyCamera.transform.localPosition;
                lookRotation = bodyCamera.transform.localRotation;
            }
        }

        private void LateUpdate()
        {
            if (!explorer || !bodyCamera) return;

            float speed = explorer.PlanarSpeed;
            float speed01 = explorer.NormalizedSpeed;
            float dt = Time.deltaTime;
            gaitPhase += speed * (explorer.IsSprinting ? 1.9f : 1.55f) * dt;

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

            Quaternion target = lookRotation * Quaternion.Euler(
                -Mathf.Clamp(speed01 * 0.65f, 0f, 0.65f),
                0f,
                currentRoll);
            bodyCamera.transform.localRotation = Quaternion.Slerp(
                bodyCamera.transform.localRotation, target, 1f - Mathf.Exp(-10f * dt));

            float targetFov = explorer.IsSprinting ? 84f : 79f;
            bodyCamera.fieldOfView = Mathf.SmoothDamp(
                bodyCamera.fieldOfView, targetFov, ref fovVelocity, 0.28f);
        }

        public void SetBasePose(Vector3 position, Quaternion rotation)
        {
            basePosition = position;
            lookRotation = rotation;
        }
    }
}
