using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// 2.5D Enemy AI constrained to X-Y lane (Z = 0) with floating HP bar, hit-stop, and burst VFX.
    /// </summary>
    public class EnemyController : MonoBehaviour
    {
        [Header("Enemy Archetype & Stats (Editable in Inspector)")]
        [SerializeField] private EnemyArchetype archetype = EnemyArchetype.ShadowWisp;
        [SerializeField] private int maxHp = 3;
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float aggroRange = 11f;
        [SerializeField] private float attackRange = 2.2f;
        [SerializeField] private float telegraphDuration = 0.7f;
        [SerializeField] private float attackCooldown = 1.6f;
        [SerializeField] private float patrolHalfWidth = 5.5f;
        [SerializeField] private float minPlayerSeparation = 1.45f;

        [Header("Visual Links")]
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private GameObject shieldDome;
        [SerializeField] private EnemyWorldHpBar hpBar;

        private int _hp;
        private bool _hasShield;
        private Transform _player;
        private Color _baseColor;
        private float _spawnX;
        private float _cdTimer;
        private float _telegraphTimer;
        private float _hitFlashTimer;
        private bool _isTelegraphing;
        private Vector3 _attackDir;

        public void Configure(EnemyArchetype type, Renderer body, GameObject shield, EnemyWorldHpBar worldHpBar, float halfPatrol = 5.5f)
        {
            archetype = type;
            bodyRenderer = body;
            shieldDome = shield;
            hpBar = worldHpBar;
            patrolHalfWidth = halfPatrol;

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
                    moveSpeed = 2.4f;
                    attackRange = 9.5f;
                    telegraphDuration = 0.75f;
                    break;
                case EnemyArchetype.ShieldedSpirit:
                    maxHp = 4;
                    moveSpeed = 2.3f;
                    attackRange = 2.5f;
                    telegraphDuration = 0.8f;
                    break;
            }
        }

        private void Start()
        {
            _hp = maxHp;
            _spawnX = transform.position.x;
            _hasShield = archetype == EnemyArchetype.ShieldedSpirit;
            if (shieldDome != null) shieldDome.SetActive(_hasShield);

            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;

            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                var mat = bodyRenderer.material;
                _baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
            }
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
                return;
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

            float dx = _player.position.x - transform.position.x;
            float signX = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : 1f;
            transform.rotation = Quaternion.Euler(0f, signX > 0f ? 90f : -90f, 0f);

            if (_isTelegraphing)
            {
                _telegraphTimer -= Time.deltaTime;
                SetBodyColor(Color.Lerp(_baseColor, new Color(1f, 0.25f, 0.95f), 0.75f));
                if (_telegraphTimer <= 0f)
                {
                    _isTelegraphing = false;
                    SetBodyColor(_baseColor);
                    ExecuteAttack(signX);
                    _cdTimer = attackCooldown;
                }
                return;
            }

            if (archetype == EnemyArchetype.DissonantCaster)
            {
                if (Mathf.Abs(dx) > attackRange * 0.85f)
                    MoveX(signX);
                else if (Mathf.Abs(dx) < 4.5f)
                    MoveX(-signX * 0.7f);
            }
            else
            {
                if (Mathf.Abs(dx) > Mathf.Max(minPlayerSeparation, attackRange * 0.8f))
                    MoveX(signX);
            }

            if (dist <= attackRange && _cdTimer <= 0f)
            {
                _isTelegraphing = true;
                _telegraphTimer = telegraphDuration;
                _attackDir = (_player.position + Vector3.up * 0.7f - transform.position).normalized;
                _attackDir.z = 0f;
                if (_attackDir.sqrMagnitude < 0.01f) _attackDir = new Vector3(signX, 0f, 0f);
                _attackDir.Normalize();
            }
        }

        private void MoveX(float dirX)
        {
            float step = dirX * (moveSpeed * Time.deltaTime);
            float candidateX = Mathf.Clamp(transform.position.x + step, _spawnX - patrolHalfWidth, _spawnX + patrolHalfWidth);

            // Prevent walking inside the player's mesh
            if (_player != null)
            {
                float curDist = Mathf.Abs(_player.position.x - transform.position.x);
                float nextDist = Mathf.Abs(_player.position.x - candidateX);
                if (nextDist < minPlayerSeparation && nextDist < curDist)
                    return;
            }

            // Prevent clipping through solid walls, gates, or ledge foundations
            Vector3 castOrigin = new Vector3(transform.position.x, transform.position.y + 0.15f, 0f);
            Vector3 castDir = new Vector3(Mathf.Sign(dirX), 0f, 0f);
            if (Physics.SphereCast(castOrigin, 0.42f, castDir, out var hit, Mathf.Abs(step) + 0.55f))
            {
                if (!hit.collider.isTrigger && hit.collider.gameObject != gameObject && !hit.collider.TryGetComponent<PlayerController>(out _))
                    return;
            }

            transform.position = new Vector3(candidateX, transform.position.y, 0f);
        }

        private void ExecuteAttack(float signX)
        {
            if (_player == null) return;

            if (archetype == EnemyArchetype.DissonantCaster)
            {
                SpawnEnemyOrb(_attackDir);
            }
            else
            {
                MoveX(signX * 3.5f);
                if (Vector3.Distance(transform.position, _player.position) <= attackRange + 0.6f)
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
            orb.transform.position = new Vector3(transform.position.x + dir.x * 0.75f, transform.position.y + 0.6f, 0f);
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
                    GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.6f, new Color(0.7f, 0.45f, 1f), 14, 6f, 0.24f);
                    GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.8f, "SHIELD BROKEN!", new Color(1f, 0.85f, 0.3f), 22);
                }
                else
                {
                    SeasonalMusicManager.Instance?.PlayDissonance();
                    GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.6f, "SHIELDED [Q]", new Color(0.82f, 0.55f, 1f), 19);
                    GameManager.Instance?.ShowToast("Shielded! Break shield with Chord Smash [Q].", 2.0f);
                    return false;
                }
            }

            _hp -= amount;
            _hitFlashTimer = 0.14f;
            SetBodyColor(Color.white);
            SeasonalMusicManager.Instance?.PlayEnemyHit();
            GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.5f, new Color(0.85f, 0.35f, 0.95f), 8, 4.5f, 0.18f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.5f, $"-{amount}", new Color(1f, 0.86f, 0.38f), 24);

            if (hpBar != null) hpBar.SetRatio((float)_hp / Mathf.Max(1, maxHp));

            if (_hp <= 0)
            {
                GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.5f, new Color(0.95f, 0.45f, 1f), 16, 6.2f, 0.24f);
                HealthMote.SpawnAt(transform.position);
                Destroy(gameObject);
            }
            return true;
        }

        private void SetBodyColor(Color c)
        {
            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                var mat = bodyRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                else mat.color = c;
            }
        }
    }
}
