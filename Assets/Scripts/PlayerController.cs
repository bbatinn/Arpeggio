using UnityEngine;
using UnityEngine.InputSystem;

namespace Arpeggio
{
    /// <summary>
    /// Isometric nimble cat controller using Unity 6 InputSystem.
    /// Melee (Spirit Slash) refills Resonance Energy; active abilities (Wind Dash, Spirit Arc, Chord Smash) spend it.
    /// All stats and costs are exposed in the Inspector for codeless playtest tuning.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Health & Energy (Ori-Style Loop)")]
        [SerializeField] private int maxLifeCells = 5;
        [SerializeField] private int maxEnergyCells = 5;
        [SerializeField] private int startingEnergy = 2;
        [SerializeField] private float invulnerabilityDuration = 0.8f;

        [Header("Movement & Aiming")]
        [SerializeField] private float moveSpeed = 7.6f;
        [SerializeField] private float rotationSpeed = 16f;
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float fallThresholdY = -1.6f;

        [Header("Slot 1: Spirit Slash (LMB)")]
        [SerializeField] private int slashDamage = 1;
        [SerializeField] private float slashRange = 2.6f;
        [SerializeField] private float slashRadius = 1.55f;
        [SerializeField] private float slashCooldown = 0.34f;

        [Header("Slot 2: Wind Dash (Space / Shift)")]
        [SerializeField] private int dashCost = 1;
        [SerializeField] private float dashSpeed = 20f;
        [SerializeField] private float dashDuration = 0.28f;
        [SerializeField] private float dashCooldown = 1.5f;

        [Header("Slot 3: Spirit Arc (RMB)")]
        [SerializeField] private int arcCost = 1;
        [SerializeField] private int arcDamage = 1;
        [SerializeField] private float arcProjectileSpeed = 19f;
        [SerializeField] private float arcCooldown = 0.42f;

        [Header("Slot 4: Chord Smash (Q)")]
        [SerializeField] private int smashCost = 2;
        [SerializeField] private int smashDamage = 2;
        [SerializeField] private float smashRadius = 3.8f;
        [SerializeField] private float smashCooldown = 1.8f;

        [Header("Spawn & Visuals")]
        [SerializeField] private Vector3 courtyardSpawn = new Vector3(0f, 0.25f, 0f);
        [SerializeField] private Renderer[] bodyRenderers;

        public int LifeCells { get; private set; }
        public int MaxLifeCells => maxLifeCells;
        public int EnergyCells { get; private set; }
        public int MaxEnergyCells => maxEnergyCells;

        public float DashCooldownRemaining => Mathf.Max(0f, _dashCdTimer);
        public float DashCooldownMax => dashCooldown;
        public float SmashCooldownRemaining => Mathf.Max(0f, _smashCdTimer);
        public float SmashCooldownMax => smashCooldown;

        private CharacterController _cc;
        private Camera _cam;
        private Vector3 _lastSafePos;
        private float _verticalVel;
        private float _invulnTimer;
        private float _slashCdTimer;
        private float _dashCdTimer;
        private float _arcCdTimer;
        private float _smashCdTimer;

        private bool _isDashing;
        private float _dashTimer;
        private Vector3 _dashDir;

        private IInteractable _nearbyInteractable;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            LifeCells = maxLifeCells;
            EnergyCells = Mathf.Clamp(startingEnergy, 0, maxEnergyCells);
            _lastSafePos = courtyardSpawn;
        }

        private void Start()
        {
            _cam = Camera.main;
            if (bodyRenderers == null || bodyRenderers.Length == 0)
                bodyRenderers = GetComponentsInChildren<Renderer>();

            GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            TickTimers();
            HandleAim();
            HandleMovement();
            HandleCombatInputs();
            HandleInteractionInputs();
            CheckGapFall();
        }

        private void TickTimers()
        {
            float dt = Time.deltaTime;
            if (_invulnTimer > 0f) _invulnTimer -= dt;
            if (_slashCdTimer > 0f) _slashCdTimer -= dt;
            if (_dashCdTimer > 0f) _dashCdTimer -= dt;
            if (_arcCdTimer > 0f) _arcCdTimer -= dt;
            if (_smashCdTimer > 0f) _smashCdTimer -= dt;

            // Subtle flash during invulnerability
            if (bodyRenderers != null)
            {
                bool visible = _invulnTimer <= 0f || Mathf.FloorToInt(_invulnTimer * 18f) % 2 == 0;
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    if (bodyRenderers[i] != null) bodyRenderers[i].enabled = visible;
                }
            }
        }

        private void HandleAim()
        {
            if (_isDashing) return;
            if (_cam == null) _cam = Camera.main;
            var mouse = Mouse.current;
            if (_cam == null || mouse == null) return;

            Ray ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y, 0f));
            if (groundPlane.Raycast(ray, out float enter))
            {
                Vector3 hitPoint = ray.GetPoint(enter);
                Vector3 lookDir = hitPoint - transform.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
                }
            }
        }

        private void HandleMovement()
        {
            if (_isDashing)
            {
                _dashTimer -= Time.deltaTime;
                _cc.Move(_dashDir * (dashSpeed * Time.deltaTime));
                if (_dashTimer <= 0f)
                {
                    _isDashing = false;
                }
                return;
            }

            Vector2 moveInput = Vector2.zero;
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
            }

            // Camera-relative isometric directions (yaw ~45 deg)
            if (_cam == null) _cam = Camera.main;
            Vector3 camFwd = _cam != null ? _cam.transform.forward : new Vector3(1f, 0f, 1f);
            Vector3 camRight = _cam != null ? _cam.transform.right : new Vector3(1f, 0f, -1f);
            camFwd.y = 0f;
            camRight.y = 0f;
            camFwd.Normalize();
            camRight.Normalize();

            Vector3 desired = (camFwd * moveInput.y + camRight * moveInput.x);
            if (desired.sqrMagnitude > 1f) desired.Normalize();

            if (_cc.isGrounded)
            {
                _verticalVel = -2f;
                // Record safe ledge spot only when solidly standing on floor
                if (transform.position.y > -0.25f)
                    _lastSafePos = transform.position;
            }
            else
            {
                _verticalVel += gravity * Time.deltaTime;
            }

            Vector3 velocity = desired * moveSpeed + Vector3.up * _verticalVel;
            _cc.Move(velocity * Time.deltaTime);
        }

        private void HandleCombatInputs()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var gm = GameManager.Instance;

            // Slot 1: Spirit Slash (Left Click)
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && _slashCdTimer <= 0f)
            {
                PerformSpiritSlash();
            }

            // Slot 2: Wind Dash (Space / LeftShift)
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame))
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.WindDash))
                {
                    gm.ShowToast("Wind Dash locked — visit the Spring Garden Shrine!", 2.2f);
                }
                else if (_dashCdTimer <= 0f)
                {
                    TryWindDash();
                }
            }

            // Slot 3: Spirit Arc (Right Click)
            if (mouse != null && mouse.rightButton.wasPressedThisFrame)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.SpiritArc))
                {
                    gm.ShowToast("Spirit Arc locked — cross the Summer Bridge to unlock!", 2.2f);
                }
                else if (_arcCdTimer <= 0f)
                {
                    TrySpiritArc();
                }
            }

            // Slot 4: Chord Smash (Q)
            if (kb != null && kb.qKey.wasPressedThisFrame)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.ChordSmash))
                {
                    gm.ShowToast("Chord Smash locked — find the Autumn Lanterns Shrine!", 2.2f);
                }
                else if (_smashCdTimer <= 0f)
                {
                    TryChordSmash();
                }
            }
        }

        private void HandleInteractionInputs()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.eKey.wasPressedThisFrame && _nearbyInteractable != null)
            {
                _nearbyInteractable.Interact(this);
            }

            // Direct 1-4 keys for Resonance Altar when standing near it
            if (_nearbyInteractable is ResonanceAltar altar)
            {
                if (kb.digit1Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Do, this);
                else if (kb.digit2Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Mi, this);
                else if (kb.digit3Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Sol, this);
                else if (kb.digit4Key.wasPressedThisFrame) altar.PlayNoteInput(NoteId.Si, this);
            }
        }

        private void PerformSpiritSlash()
        {
            _slashCdTimer = slashCooldown;
            SeasonalMusicManager.Instance?.PlaySlash();

            Vector3 center = transform.position + transform.forward * (slashRange * 0.65f) + Vector3.up * 0.6f;
            SpawnRingEffect(center, slashRadius, new Color(0.45f, 0.9f, 1f, 0.85f), 0.16f);

            bool hitAny = false;
            Collider[] hits = Physics.OverlapSphere(center, slashRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent<EnemyController>(out var enemy))
                {
                    if (enemy.TakeDamage(slashDamage, isHeavySmash: false))
                        hitAny = true;
                }
                else if (hits[i].TryGetComponent<BossController>(out var boss))
                {
                    if (boss.TakeDamage(slashDamage, isHeavySmash: false))
                        hitAny = true;
                }
            }

            if (hitAny)
            {
                GainEnergy(1);
            }
        }

        private void TryWindDash()
        {
            if (!SpendEnergy(dashCost))
            {
                GameManager.Instance?.ShowToast("Need 1 Energy! Hit enemies with Spirit Slash [LMB].", 1.8f);
                return;
            }

            _dashCdTimer = dashCooldown;
            _isDashing = true;
            _dashTimer = dashDuration;
            _invulnTimer = Mathf.Max(_invulnTimer, dashDuration + 0.1f);
            _verticalVel = 0f;

            _dashDir = transform.forward;
            _dashDir.y = 0f;
            if (_dashDir.sqrMagnitude < 0.01f) _dashDir = Vector3.forward;
            _dashDir.Normalize();

            SeasonalMusicManager.Instance?.PlayDash();
            SpawnRingEffect(transform.position + Vector3.up * 0.4f, 1.3f, new Color(0.55f, 1f, 0.85f), 0.24f);
        }

        private void TrySpiritArc()
        {
            if (!SpendEnergy(arcCost))
            {
                GameManager.Instance?.ShowToast("Need 1 Energy! Hit enemies with Spirit Slash [LMB].", 1.8f);
                return;
            }

            _arcCdTimer = arcCooldown;
            SeasonalMusicManager.Instance?.PlaySpiritArc();

            var boltGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boltGo.name = "SpiritArcBolt";
            boltGo.transform.position = transform.position + Vector3.up * 0.75f + transform.forward * 0.8f;
            boltGo.transform.localScale = Vector3.one * 0.42f;

            var col = boltGo.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = boltGo.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                rend.material.color = new Color(0.4f, 0.95f, 1f);
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", new Color(0.3f, 0.85f, 1f) * 2.0f);
                }
            }

            var proj = boltGo.AddComponent<Projectile>();
            proj.Launch(transform.forward, true, arcDamage, arcProjectileSpeed);
        }

        private void TryChordSmash()
        {
            if (!SpendEnergy(smashCost))
            {
                GameManager.Instance?.ShowToast("Chord Smash needs 2 Energy! Melee [LMB] to recharge.", 1.8f);
                return;
            }

            _smashCdTimer = smashCooldown;
            SeasonalMusicManager.Instance?.PlayChordSmash();
            IsometricCamera.Instance?.Shake(0.28f, 0.22f);

            SpawnRingEffect(transform.position + Vector3.up * 0.2f, smashRadius, new Color(1f, 0.84f, 0.25f), 0.35f);

            Collider[] hits = Physics.OverlapSphere(transform.position, smashRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent<EnemyController>(out var enemy))
                    enemy.TakeDamage(smashDamage, isHeavySmash: true);
                else if (hits[i].TryGetComponent<BossController>(out var boss))
                    boss.TakeDamage(smashDamage, isHeavySmash: true);
            }
        }

        private void CheckGapFall()
        {
            if (transform.position.y < fallThresholdY)
            {
                TakeDamage(1, bypassInvuln: true);
                if (LifeCells > 0)
                {
                    TeleportTo(_lastSafePos + Vector3.up * 0.2f);
                    GameManager.Instance?.ShowToast("Fell into the bridge chasm! Use Wind Dash [Space] to cross.", 2.8f);
                }
            }
        }

        public void TeleportTo(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _verticalVel = 0f;
            _isDashing = false;
            _cc.enabled = true;
        }

        public bool SpendEnergy(int amount)
        {
            if (EnergyCells < amount) return false;
            EnergyCells -= amount;
            GameManager.Instance?.NotifyStateChanged();
            return true;
        }

        public void GainEnergy(int amount)
        {
            EnergyCells = Mathf.Min(maxEnergyCells, EnergyCells + amount);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void Heal(int amount)
        {
            LifeCells = Mathf.Min(maxLifeCells, LifeCells + amount);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void TakeDamage(int amount, bool bypassInvuln = false)
        {
            if (!bypassInvuln && _invulnTimer > 0f) return;

            LifeCells = Mathf.Max(0, LifeCells - amount);
            _invulnTimer = invulnerabilityDuration;
            SeasonalMusicManager.Instance?.PlayPlayerHurt();
            IsometricCamera.Instance?.Shake(0.22f, 0.16f);
            GameManager.Instance?.NotifyStateChanged();

            if (LifeCells <= 0)
            {
                LifeCells = maxLifeCells;
                EnergyCells = Mathf.Max(EnergyCells, startingEnergy);
                TeleportTo(courtyardSpawn);
                GameManager.Instance?.ShowToast("Returned to Central Courtyard with restored Harmony!", 3.2f);
                GameManager.Instance?.NotifyStateChanged();
            }
        }

        public void SetNearbyInteractable(IInteractable interactable, string prompt)
        {
            _nearbyInteractable = interactable;
            GameManager.Instance?.SetPrompt(prompt);
        }

        public void ClearNearbyInteractable(IInteractable interactable)
        {
            if (_nearbyInteractable == interactable)
            {
                _nearbyInteractable = null;
                GameManager.Instance?.SetPrompt(string.Empty);
            }
        }

        private static void SpawnRingEffect(Vector3 pos, float targetRadius, Color color, float life)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "VfxRing";
            ring.transform.position = pos;
            ring.transform.localScale = new Vector3(0.3f, 0.04f, 0.3f);

            var col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = ring.GetComponent<Renderer>();
            if (rend != null && rend.material != null)
            {
                rend.material.color = color;
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", color * 1.4f);
                }
            }

            var fx = ring.AddComponent<ExpandingRingVfx>();
            fx.Init(targetRadius * 2f, life);
        }
    }

    public interface IInteractable
    {
        void Interact(PlayerController player);
    }

    public class ExpandingRingVfx : MonoBehaviour
    {
        private float _targetDiameter;
        private float _life;
        private float _elapsed;

        public void Init(float diameter, float duration)
        {
            _targetDiameter = diameter;
            _life = duration;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.01f, _life));
            float d = Mathf.Lerp(0.3f, _targetDiameter, t);
            transform.localScale = new Vector3(d, 0.03f, d);
            if (_elapsed >= _life) Destroy(gameObject);
        }
    }
}
