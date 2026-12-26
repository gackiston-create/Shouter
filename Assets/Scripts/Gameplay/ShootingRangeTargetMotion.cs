using UnityEngine;

namespace Shouter.Gameplay
{
    public sealed class ShootingRangeTargetMotion : MonoBehaviour
    {
        private Vector3 origin;
        private float amplitude;
        private float frequency;
        private float phase;
        public void Configure(Vector3 start, float movementAmplitude, float movementFrequency, float phaseOffset)
        {
            origin = start; amplitude = movementAmplitude; frequency = movementFrequency; phase = phaseOffset;
        }
        private void Update()
        {
            transform.position = origin + Vector3.right * (Mathf.Sin(Time.time * frequency + phase) * amplitude);
        }
    }
}