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
