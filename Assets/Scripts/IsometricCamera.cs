using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// 2.5D side-scroller follow camera looking along +Z at the X-Y gameplay plane,
    /// giving full 3D parallax depth to background cherry blossoms, lanterns, and pavilions.
    /// </summary>
    public class IsometricCamera : MonoBehaviour
    {
        public static IsometricCamera Instance { get; private set; }

        [Header("2.5D Side-Scroll Framing (Editable in Inspector)")]
        [SerializeField] private Transform target;
        [SerializeField] private Transform skyBackdrop;
        [SerializeField] private Vector3 offset = new Vector3(1.5f, 3.4f, -15.5f);
        [SerializeField] private float lookAheadX = 1.6f;
        [SerializeField] private float followSmooth = 7.5f;
        [SerializeField] private float lookTargetHeight = 1.3f;

        private float _shakeTimer;
        private float _shakeIntensity;
        private float _currentLookOffsetX;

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

        public void SetTarget(Transform t, Transform backdrop = null)
        {
            target = t;
            if (backdrop != null) skyBackdrop = backdrop;
            SnapToTarget();
        }

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.position = target.position + offset;
            transform.LookAt(new Vector3(target.position.x, target.position.y + lookTargetHeight, 0f));
            SyncBackdrop();
        }

        public void Shake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        private void LateUpdate()
        {
            if (target == null) return;

            float facingSign = target.forward.x >= 0f ? 1f : -1f;
            _currentLookOffsetX = Mathf.Lerp(_currentLookOffsetX, facingSign * lookAheadX, Time.deltaTime * 4f);

            Vector3 desired = new Vector3(target.position.x + _currentLookOffsetX, target.position.y + offset.y, offset.z);
            transform.position = Vector3.Lerp(transform.position, desired, Mathf.Clamp01(followSmooth * Time.deltaTime));

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.deltaTime;
                Vector3 jitter = Random.insideUnitSphere * _shakeIntensity;
                jitter.z *= 0.25f;
                transform.position += jitter;
                if (_shakeTimer <= 0f) _shakeIntensity = 0f;
            }

            Vector3 lookAtPos = new Vector3(
                Mathf.Lerp(transform.position.x, target.position.x + _currentLookOffsetX * 0.5f, 0.7f),
                target.position.y + lookTargetHeight,
                0f);
            transform.LookAt(lookAtPos);
            SyncBackdrop();
        }

        private void SyncBackdrop()
        {
            if (skyBackdrop != null)
            {
                skyBackdrop.position = new Vector3(transform.position.x, transform.position.y + 4f, 32f);
            }
        }
    }
}
