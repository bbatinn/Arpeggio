using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// 2.5D Guardian of Silence Boss (12 HP): hovers in the X-Y plane inside the Boss Arena,
    /// firing 3-orb radial fans in X-Y, performing shockwave slams, and raising a Silence Shield.
    /// </summary>
    public class BossController : MonoBehaviour
    {
        [Header("Boss Tuning (Editable in Inspector)")]
        [SerializeField] private string bossTitle = "Guardian of Silence";
        [SerializeField] private int maxHp = 12;
        [SerializeField] private float moveSpeed = 3.0f;
        [SerializeField] private float attackInterval = 2.3f;
        [SerializeField] private float slamRadius = 4.4f;
        [SerializeField] private float arenaMinX = 154f;
        [SerializeField] private float arenaMaxX = 182f;

        [Header("Visual References")]
        [SerializeField] private Renderer bodyRenderer;
        [SerializeField] private GameObject shieldDome;

        public int CurrentHp { get; private set; }
        public int MaxHp => maxHp;
        public bool IsActive { get; private set; }
        public bool IsDead { get; private set; }
        public bool HasShield { get; private set; }
        public string BossTitle => bossTitle;

        private Transform _player;
        private Color _baseColor;
        private float _baseY;
        private float _stateTimer = 1.4f;
        private float _telegraphTimer;
        private int _patternIndex;
        private bool _telegraphing;
        private float _flashTimer;

        public void Configure(Renderer body, GameObject shield, float minX, float maxX)
        {
            bodyRenderer = body;
            shieldDome = shield;
            arenaMinX = minX;
            arenaMaxX = maxX;
        }

        private void Start()
        {
            CurrentHp = maxHp;
            _baseY = transform.position.y;
            if (shieldDome != null) shieldDome.SetActive(false);

            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;

            if (bodyRenderer != null && bodyRenderer.material != null)
            {
                var mat = bodyRenderer.material;
                _baseColor = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
            }
        }

        public void ActivateEncounter()
        {
            if (IsDead || IsActive) return;
            IsActive = true;
            _stateTimer = 1.2f;
            GameManager.Instance?.ShowToast($"{bossTitle} awakens! Defeat it to reach the Resonance Altar.", 3.5f);
            GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive) return;
            if (!IsActive || IsDead || _player == null) return;

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && !_telegraphing) SetColor(_baseColor);
            }

            float dx = _player.position.x - transform.position.x;
            float signX = Mathf.Abs(dx) > 0.05f ? Mathf.Sign(dx) : -1f;
            transform.rotation = Quaternion.Euler(0f, signX > 0f ? 90f : -90f, 0f);

            float hoverY = _baseY + Mathf.Sin(Time.time * 2.2f) * 0.35f;

            if (_telegraphing)
            {
                _telegraphTimer -= Time.deltaTime;
                SetColor(new Color(0.95f, 0.25f, 0.85f));
                transform.position = new Vector3(transform.position.x, hoverY, 0f);
                if (_telegraphTimer <= 0f)
                {
                    _telegraphing = false;
                    SetColor(_baseColor);
                    Vector3 aim = (_player.position + Vector3.up * 0.7f - transform.position).normalized;
                    aim.z = 0f;
                    if (aim.sqrMagnitude < 0.01f) aim = new Vector3(signX, 0f, 0f);
                    ExecuteCurrentPattern(aim.normalized);
                    _patternIndex = (_patternIndex + 1) % 3;
                    _stateTimer = attackInterval;
                }
                return;
            }

            float nextX = transform.position.x;
            if (Mathf.Abs(dx) > 3.8f)
            {
                float step = signX * (moveSpeed * Time.deltaTime);
                float candidateX = Mathf.Clamp(transform.position.x + step, arenaMinX, arenaMaxX);
                if (Mathf.Abs(_player.position.x - candidateX) >= 2.4f)
                    nextX = candidateX;
            }
            transform.position = new Vector3(nextX, hoverY, 0f);

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _telegraphing = true;
                _telegraphTimer = 0.8f;
            }
        }

        private void ExecuteCurrentPattern(Vector3 dirToPlayer)
        {
            if (_patternIndex == 0)
            {
                // 3-Orb Fan in X-Y plane
                for (int i = -1; i <= 1; i++)
                {
                    Vector3 d = Quaternion.Euler(0f, 0f, i * 20f) * dirToPlayer;
                    SpawnBossOrb(d);
                }
            }
            else if (_patternIndex == 1)
            {
                // Area Shockwave Slam
                IsometricCamera.Instance?.Shake(0.25f, 0.2f);
                SpawnBossSlamRing();
                if (_player != null && Vector3.Distance(transform.position, _player.position) <= slamRadius)
                {
                    if (_player.TryGetComponent<PlayerController>(out var pc))
                        pc.TakeDamage(1);
                }
            }
            else
            {
                // Silence Shield + 5-Orb Arc
                if (!HasShield && CurrentHp <= maxHp * 0.75f)
                {
                    HasShield = true;
                    if (shieldDome != null) shieldDome.SetActive(true);
                    GameManager.Instance?.ShowToast("Boss raised a Silence Shield! Break it with Chord Smash [Q]!", 2.5f);
                    GameManager.Instance?.NotifyStateChanged();
                }
                for (int i = 0; i < 5; i++)
                {
                    float angle = Mathf.Lerp(-70f, 70f, i / 4f);
                    Vector3 d = Quaternion.Euler(0f, 0f, angle) * dirToPlayer;
                    SpawnBossOrb(d);
                }
            }
        }

        private void SpawnBossOrb(Vector3 dir)
        {
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "BossSilenceOrb";
            orb.transform.position = new Vector3(transform.position.x + dir.x * 1.1f, transform.position.y + dir.y * 0.6f, 0f);
            orb.transform.localScale = Vector3.one * 0.55f;

            var col = orb.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = orb.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                rend.material.color = new Color(0.65f, 0.15f, 0.95f);
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", new Color(0.65f, 0.15f, 0.95f) * 2.0f);
                }
            }

            var proj = orb.AddComponent<Projectile>();
            proj.Launch(dir, false, 1, 9.5f);
        }

        private void SpawnBossSlamRing()
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ring.name = "BossSlamRing";
            ring.transform.position = new Vector3(transform.position.x, transform.position.y, 0f);
            ring.transform.localScale = new Vector3(0.5f, 0.5f, 0.2f);

            var col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = ring.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
                rend.material.color = new Color(0.75f, 0.2f, 0.95f);

            var fx = ring.AddComponent<ExpandingRingVfx>();
            fx.Init(slamRadius * 1.9f, 0.35f);
        }

        public bool TakeDamage(int amount, bool isHeavySmash)
        {
            if (IsDead) return false;

            if (HasShield)
            {
                if (isHeavySmash)
                {
                    HasShield = false;
                    if (shieldDome != null) shieldDome.SetActive(false);
                    SeasonalMusicManager.Instance?.PlayShieldBreak();
                    GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.8f, new Color(0.75f, 0.45f, 1f), 18, 6.5f, 0.28f);
                    GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2.4f, "SHIELD BROKEN!", new Color(1f, 0.85f, 0.3f), 25);
                    GameManager.Instance?.ShowToast("Boss Silence Shield shattered!", 2.0f);
                    GameManager.Instance?.NotifyStateChanged();
                }
                else
                {
                    SeasonalMusicManager.Instance?.PlayDissonance();
                    GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2.2f, "SHIELDED [Q]", new Color(0.85f, 0.55f, 1f), 21);
                    GameManager.Instance?.ShowToast("Boss is Shielded! Use Chord Smash [Q].", 1.8f);
                    return false;
                }
            }

            CurrentHp = Mathf.Max(0, CurrentHp - amount);
            _flashTimer = 0.12f;
            SetColor(Color.white);
            SeasonalMusicManager.Instance?.PlayEnemyHit();
            GameFeelManager.Instance?.TriggerHitStop(0.05f);
            GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.6f, new Color(0.85f, 0.3f, 1f), 10, 5.2f, 0.22f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 2.1f, $"-{amount}", new Color(1f, 0.85f, 0.35f), 26);
            GameManager.Instance?.NotifyStateChanged();

            if (CurrentHp <= 0)
            {
                IsDead = true;
                IsActive = false;
                IsometricCamera.Instance?.Shake(0.45f, 0.4f);
                GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.8f, new Color(1f, 0.8f, 0.35f), 28, 8.0f, 0.3f);
                GameManager.Instance?.HandleBossDefeated();
                gameObject.SetActive(false);
            }

            return true;
        }

        private void SetColor(Color c)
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
