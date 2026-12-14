using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Reusable hover + spin motion for boss crystals, shrine halos, and floating ornaments.
    /// </summary>
    public class AmbientBobAndSpin : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0.16f;
        [SerializeField] private float bobFrequency = 2.0f;
        [SerializeField] private Vector3 spinDegreesPerSecond = new Vector3(0f, 45f, 0f);

        private Vector3 _baseLocalPos;
        private float _phaseOffset;

        public void Configure(float amp, float freq, Vector3 spin)
        {
            bobAmplitude = amp;
            bobFrequency = freq;
            spinDegreesPerSecond = spin;
        }

        private void Start()
        {
            _baseLocalPos = transform.localPosition;
            _phaseOffset = Random.Range(0f, 6.28f);
        }

        private void Update()
        {
            float yOff = Mathf.Sin(Time.time * bobFrequency + _phaseOffset) * bobAmplitude;
            transform.localPosition = _baseLocalPos + Vector3.up * yOff;
            transform.Rotate(spinDegreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
