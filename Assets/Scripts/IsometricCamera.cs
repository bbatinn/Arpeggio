using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Three-quarter isometric follow camera inspired by Death's Door with screen-shake support.
    /// Adjust offset and damping directly in the Inspector.
    /// </summary>
    public class IsometricCamera : MonoBehaviour
    {
        public static IsometricCamera Instance { get; private set; }

        [Header("Target & Isometric Framing")]
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(-13f, 17f, -13f);
        [SerializeField] private float followSmooth = 8f;

        private float _shakeTimer;
        private float _shakeIntensity;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (target == null)
            {
                var p = FindFirstObjectByType<PlayerController>();
                if (p != null) target = p.transform;
            }
            SnapToTarget();
        }

        public void SetTarget(Transform t)
        {
            target = t;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.LookAt(target.position + Vector3.up * 0.6f);
        }

        public void Shake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desired = target.position + offset;
            transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(followSmooth * Time.deltaTime));

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                Vector3 jitter = Random.insideUnitSphere * _shakeIntensity;
                jitter.y *= 0.4f;
                transform.position += jitter;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            transform.LookAt(target.position + Vector3.up * 0.6f);
        }
    }
}
