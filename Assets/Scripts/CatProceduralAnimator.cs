using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Procedural idle breathing, walk bounce/lean, jump stretch, and tail/scarf sway for the cat hero.
    /// Keeps the character lively without external animation clips; parameters are Inspector-editable.
    /// </summary>
    public class CatProceduralAnimator : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform visualsRoot;
        [SerializeField] private Transform tailPivot;
        [SerializeField] private Transform scarfRibbon;
        [SerializeField] private Transform batonPivot;

        [Header("Animation Tuning (Editable in Inspector)")]
        [SerializeField] private float idleBobHz = 1.6f;
        [SerializeField] private float idleBobAmp = 0.03f;
        [SerializeField] private float walkBobHz = 10f;
        [SerializeField] private float walkBobAmp = 0.08f;
        [SerializeField] private float tailSwayAngle = 14f;

        private CharacterController _cc;
        private Vector3 _lastPos;
        private bool _wasGrounded = true;
        private float _squashTimer;
        private float _batonGlowPhase;

        public void Configure(Transform visuals, Transform tail, Transform scarf, Transform baton)
        {
            visualsRoot = visuals;
            tailPivot = tail;
            scarfRibbon = scarf;
            batonPivot = baton;
        }

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            _lastPos = transform.position;
        }

        private void LateUpdate()
        {
            if (visualsRoot == null) return;

            float dt = Mathf.Max(0.0001f, Time.deltaTime);
            float speedX = Mathf.Abs(transform.position.x - _lastPos.x) / dt;
            float velY = (transform.position.y - _lastPos.y) / dt;
            _lastPos = transform.position;

            bool grounded = _cc != null ? _cc.isGrounded : true;
            if (!_wasGrounded && grounded)
                _squashTimer = 0.16f;
            _wasGrounded = grounded;

            bool moving = speedX > 0.4f && grounded;

            // Idle breathing vs walk bounce
            float bob = moving
                ? Mathf.Abs(Mathf.Sin(Time.time * walkBobHz)) * walkBobAmp
                : Mathf.Sin(Time.time * idleBobHz * Mathf.PI) * idleBobAmp;
            visualsRoot.localPosition = new Vector3(0f, bob, 0f);

            // Slight forward lean while running
            float lean = moving ? 8f : 0f;
            visualsRoot.localRotation = Quaternion.Lerp(visualsRoot.localRotation, Quaternion.Euler(lean, 0f, 0f), dt * 12f);

            // Jump stretch / landing squash
            Vector3 targetScale = Vector3.one;
            if (_squashTimer > 0f)
            {
                _squashTimer -= dt;
                targetScale = new Vector3(1.16f, 0.84f, 1.12f);
            }
            else if (!grounded)
            {
                float stretch = Mathf.Clamp(velY * 0.025f, -0.10f, 0.18f);
                targetScale = new Vector3(1f - stretch * 0.4f, 1f + stretch, 1f - stretch * 0.4f);
            }
            visualsRoot.localScale = Vector3.Lerp(visualsRoot.localScale, targetScale, dt * 15f);

            // Tail sway
            if (tailPivot != null)
            {
                float sway = Mathf.Sin(Time.time * (moving ? 6.5f : 2.2f)) * tailSwayAngle;
                tailPivot.localRotation = Quaternion.Euler(-45f + sway * 0.35f, sway, 0f);
            }

            // Scarf flutter
            if (scarfRibbon != null)
            {
                float flutter = Mathf.Sin(Time.time * (moving ? 11f : 3.0f)) * (moving ? 18f : 6f);
                scarfRibbon.localRotation = Quaternion.Euler(moving ? -35f + flutter : -65f + flutter, 0f, 0f);
            }

            // Baton subtle pulse
            if (batonPivot != null)
            {
                _batonGlowPhase += dt * 3f;
                batonPivot.localRotation = Quaternion.Euler(52f + Mathf.Sin(_batonGlowPhase) * 4f, 0f, -14f);
            }
        }
    }
}
