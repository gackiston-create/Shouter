using System;
using UnityEngine;

namespace Shouter.Gameplay
{
    [CreateAssetMenu(menuName = "Shouter/Bodycam Settings", fileName = "BodycamSettings")]
    public sealed class BodycamSettings : ScriptableObject
    {
        [Serializable]
        public sealed class LensPreset
        {
            [Range(0f, 0.35f)] public float distortionK1 = 0.22f;
            [Range(0f, 0.15f)] public float distortionK2 = 0.06f;
            [Range(0f, 0.02f)] public float chromaticAberration = 0.006f;
            [Range(0f, 1f)] public float vignette = 0.55f;
            [Range(0f, 0.2f)] public float grain = 0.07f;
            [Range(0f, 1f)] public float sharpen = 0.4f;
        }

        [Serializable]
        public sealed class CameraProfile
        {
            [Range(0.8f, 1.8f)] public float bodyMountHeight = 1.4f;
            [Range(-0.2f, 0.3f)] public float bodyMountForward = 0.1f;
            [Range(8f, 20f)] public float bodyMountSpringHz = 12f;
            [Range(50f, 90f)] public float hipFov = 70f;
            [Range(45f, 70f)] public float adsFov = 60f;
            [Range(0.1f, 0.5f)] public float breathingFrequency = 0.25f;
            [Range(0f, 1f)] public float breathingPitch = 0.25f;
            [Range(0f, 0.02f)] public float breathingVertical = 0.004f;
            [Range(0.005f, 0.06f)] public float walkStepImpulse = 0.025f;
            [Range(0.01f, 0.08f)] public float sprintStepImpulse = 0.045f;
            [Range(3f, 12f)] public float cameraSpringFrequency = 7f;
            [Range(0.5f, 1.2f)] public float cameraSpringDamping = 0.85f;
            [Range(0f, 1f)] public float cameraShakeComfort = 1f;
            [Range(5f, 20f)] public float maximumLeanDegrees = 15f;
            [Range(0.1f, 0.35f)] public float leanOffset = 0.25f;
        }

        public CameraProfile camera = new CameraProfile();

        public LensPreset low = new LensPreset
        {
            distortionK1 = 0.12f,
            distortionK2 = 0.025f,
            chromaticAberration = 0.002f,
            vignette = 0.38f,
            grain = 0.035f,
            sharpen = 0.2f
        };

        public LensPreset medium = new LensPreset();

        public LensPreset high = new LensPreset
        {
            distortionK1 = 0.25f,
            distortionK2 = 0.075f,
            chromaticAberration = 0.008f,
            vignette = 0.58f,
            grain = 0.085f,
            sharpen = 0.48f
        };
    }
}
