using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Enemy AI supporting ShadowWisp, DissonantCaster, and ShieldedSpirit (blocks melee/ranged until Chord Smash).
    /// All HP, speed, and telegraph timings are editable in the Inspector for playtest tuning.
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        [Header("Enemy Archetype & Stats (Editable in Inspector)")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.ShadowWisp;
        [SerializeField] private int maxHp = 3;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float aggroRange = 10f;
        [SerializeField] private float attackRange = 2.2f;
        [SerializeField] private float telegraphDuration = 0.7f;
        [SerializeField] private float attackCooldown = 1.6f;

        [Header("Visual Links")]
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private GameObject shieldDome;

        private int _hp;
        private bool _hasShield;
        private Transform _player;
        private Color _baseColor;
        private float _cdTimer;
        private float _telegraphTimer;
        private float _hitFlashTimer;
        private bool _isTelegraphing;
        private Vector3 _lungeDir;

        public void Configure(EnemyArchetype type, Renderer body, GameObject shield)
        {
            archetype = type;
            bodyRenderer = body;
            shieldDome = shield;

            switch (type)
            {
                case EnemyArchetype.ShadowWisp:
                    maxHp = 3;
                    moveSpeed = 3.5f;
                    attackRange = 2.4f;
                    telegraphDuration = 0.7f;
                    break;
                case EnemyArchetype.DissonantCaster:
                    maxHp = 2;
                    moveSpeed = 2.6f;
                    attackRange = 8.5f;
                    telegraphDuration = 0.75f;
                    break;
                case EnemyArchetype.ShieldedSpirit:
                    maxHp = 4;
                    moveSpeed = 2.4f;
                    attackRange = 2.5f;
                    telegraphDuration = 0.8f;
                    break;
            }
        }

        private void Start()
        {
            _hp = maxHp;
            _hasShield = archetype == EnemyArchetype.ShieldedSpirit;
            if (shieldDome != null) shieldDome.SetActive(_hasShield);

            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;

            if (bodyRenderer != null && bodyRenderer.material != null)
                _baseColor = bodyRenderer.material.color;
        }

        private void Update()
        {
            if (_player == null) return;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f && !_isTelegraphing)
                    SetBodyColor(_baseColor);
            }

            if (_cdTimer > 0f) _cdTimer -= Time.deltaTime;

            float dist = Vector3.Distance(transform.position, _player.position);
            if (dist > aggroRange && !_isTelegraphing) return;

            Vector3 toPlayer = _player.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > 0.01f)
                transform.forward = Vector3.Slerp(transform.forward, toPlayer.normalized, 10f * Time.deltaTime);

            if (_isTelegraphing)
            {
                _telegraphTimer -= Time.deltaTime;
                SetBodyColor(Color.Lerp(_baseColor, new Color(1f, 0.25f, 0.95f), 0.75f));
                if (_telegraphTimer <= 0f)
                {
                    _isTelegraphing = false;
                    SetBodyColor(_baseColor);
                    ExecuteAttack();
                    _cdTimer = attackCooldown;
                }
                return;
            }

            if (archetype == EnemyArchetype.DissonantCaster)
            {
                if (dist > attackRange)
                    MoveToward(toPlayer.normalized);
                else if (dist < 4.5f)
                    MoveToward(-toPlayer.normalized * 0.7f);
            }
            else
            {
                if (dist > attackRange * 0.85f)
                    MoveToward(toPlayer.normalized);
            }

            if (dist <= attackRange && _cdTimer <= 0f)
            {
                _isTelegraphing = true;
                _telegraphTimer = telegraphDuration;
                _lungeDir = toPlayer.normalized;
            }
        }

        private void MoveToward(Vector3 dir)
        {
            Vector3 next = transform.position + dir * (moveSpeed * Time.deltaTime);
            next.y = transform.position.y;
            transform.position = next;
        }

        private void ExecuteAttack()
        {
            if (_player == null) return;

            if (archetype == EnemyArchetype.DissonantCaster)
            {
                SpawnEnemyOrb(_lungeDir);
            }
            else
            {
                transform.position += _lungeDir * 1.15f;
                if (Vector3.Distance(transform.position, _player.position) <= attackRange + 0.5f)
                {
                    if (_player.TryGetComponent<PlayerController>(out var pc))
                        pc.TakeDamage(1);
                }
            }
        }

        private void SpawnEnemyOrb(Vector3 dir)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "DissonantOrb";
            orb.transform.position = transform.position + Vector3.up * 0.8f + dir * 0.7f;
            orb.transform.localScale = Vector3.one * 0.45f;

            var col = orb.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = orb.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                rend.material.color = new Color(0.85f, 0.25f, 0.95f);
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", new Color(0.85f, 0.2f, 0.95f) * 1.8f);
                }
            }

            var proj = orb.AddComponent<Projectile>();
            proj.Launch(dir, false, 1, 10.5f);
        }

        public bool TakeDamage(int amount, bool isHeavySmash)
        {
            if (_hasShield)
            {
                if (isHeavySmash)
                {
                    _hasShield = false;
                    if (shieldDome != null) shieldDome.SetActive(false);
                    SeasonalMusicManager.Instance?.PlayShieldBreak();
                    GameManager.Instance?.ShowToast("Shield shattered!", 1.6f);
                }
                else
                {
                    SeasonalMusicManager.Instance?.PlayDissonance();
                    GameManager.Instance?.ShowToast("Shielded! Break shield with Chord Smash [Q].", 2.0f);
                    return false;
                }
            }

            _hp -= amount;
            _hitFlashTimer = 0.14f;
            SetBodyColor(Color.white);
            SeasonalMusicManager.Instance?.PlayEnemyHit();

            if (_hp <= 0)
            {
                HealthMote.SpawnAt(transform.position);
                Destroy(gameObject);
            }
            return true;
        }

        private void SetBodyColor(Color c)
        {
            if (bodyRenderer != null && bodyRenderer.material != null)
                bodyRenderer.material.color = c;
        }
    }
}
