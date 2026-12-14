using UnityEngine;
using UnityEngine.InputSystem;

namespace Arpeggio
{
    /// <summary>
    /// 2.5D side-scroller nimble cat controller on the X-Y plane (Z = 0) with coyote time, jump buffer,
    /// combat juice (slash crescent arc, dash bursts, chord smash shockwaves, hit-stop, and popups).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Health & Energy (Ori-Style Loop)")]
        [SerializeField] private int maxLifeCells = 5;
        [SerializeField] private int maxEnergyCells = 5;
        [SerializeField] private int startingEnergy = 2;
        [SerializeField] private float invulnerabilityDuration = 0.8f;

        [Header("2.5D Movement & Jump")]
        [SerializeField] private float moveSpeed = 8.4f;
        [SerializeField] private float jumpVelocity = 11.8f;
        [SerializeField] private float gravity = -28f;
        [SerializeField] private float coyoteTime = 0.12f;
        [SerializeField] private float jumpBufferTime = 0.12f;
        [SerializeField] private float rotationSpeed = 18f;
        [SerializeField] private float fallThresholdY = -4.2f;

        [Header("Slot 1: Spirit Slash (LMB / J)")]
        [SerializeField] private int slashDamage = 1;
        [SerializeField] private float slashRange = 2.3f;
        [SerializeField] private float slashRadius = 1.6f;
        [SerializeField] private float slashCooldown = 0.32f;

        [Header("Slot 2: Wind Dash (LeftShift / K)")]
        [SerializeField] private int dashCost = 1;
        [SerializeField] private float dashSpeed = 24f;
        [SerializeField] private float dashDuration = 0.28f;
        [SerializeField] private float dashCooldown = 1.2f;

        [Header("Slot 3: Spirit Arc (RMB / L)")]
        [SerializeField] private int arcCost = 1;
        [SerializeField] private int arcDamage = 1;
        [SerializeField] private float arcProjectileSpeed = 20f;
        [SerializeField] private float arcCooldown = 0.38f;

        [Header("Slot 4: Chord Smash (Q)")]
        [SerializeField] private int smashCost = 2;
        [SerializeField] private int smashDamage = 2;
        [SerializeField] private float smashRadius = 3.8f;
        [SerializeField] private float smashCooldown = 1.6f;

        [Header("Spawn & Visuals")]
        [SerializeField] private Vector3 courtyardSpawn = new Vector3(0f, 0.5f, 0f);
        [SerializeField] private Renderer[] bodyRenderers;
        [SerializeField] private Mesh slashArcMesh;
        [SerializeField] private Material vfxGlowMaterial;

        public int LifeCells { get; private set; }
        public int MaxLifeCells => maxLifeCells;
        public int EnergyCells { get; private set; }
        public int MaxEnergyCells => maxEnergyCells;

        private CharacterController _cc;
        private Camera _cam;
        private Vector3 _lastSafePos;
        private float _verticalVel;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private float _facingSign = 1f;
        private bool _wasGrounded = true;

        private float _invulnTimer;
        private float _slashCdTimer;
        private float _dashCdTimer;
        private float _arcCdTimer;
        private float _smashCdTimer;

        private bool _isDashing;
        private float _dashTimer;

        private IInteractable _nearbyInteractable;

        public void ConfigureVfx(Mesh arcMesh, Material glowMat)
        {
            slashArcMesh = arcMesh;
            vfxGlowMaterial = glowMat;
        }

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

            transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            GameManager.Instance?.NotifyStateChanged();
        }

        private void Update()
        {
            if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
                return;

            TickTimers();
            HandleMovementAndJump();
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
            if (_coyoteTimer > 0f) _coyoteTimer -= dt;
            if (_jumpBufferTimer > 0f) _jumpBufferTimer -= dt;

            if (bodyRenderers != null)
            {
                bool visible = _invulnTimer <= 0f || Mathf.FloorToInt(_invulnTimer * 18f) % 2 == 0;
                for (int i = 0; i < bodyRenderers.Length; i++)
                {
                    if (bodyRenderers[i] != null) bodyRenderers[i].enabled = visible;
                }
            }
        }

        private void HandleMovementAndJump()
        {
            var kb = Keyboard.current;

            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame))
            {
                _jumpBufferTimer = jumpBufferTime;
            }

            if (_isDashing)
            {
                _dashTimer -= Time.deltaTime;
                _cc.Move(new Vector3(_facingSign * dashSpeed, 0f, 0f) * Time.deltaTime);
                LockZPlane();
                if (_dashTimer <= 0f) _isDashing = false;
                return;
            }

            float moveX = 0f;
            if (kb != null)
            {
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveX += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveX -= 1f;
            }

            if (Mathf.Abs(moveX) > 0.01f)
            {
                _facingSign = Mathf.Sign(moveX);
            }

            Quaternion desiredRot = Quaternion.Euler(0f, _facingSign > 0f ? 90f : -90f, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, rotationSpeed * Time.deltaTime);

            bool grounded = _cc.isGrounded;
            if (grounded)
            {
                if (!_wasGrounded)
                {
                    GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.1f, new Color(0.88f, 0.85f, 0.80f), 6, 2.5f, 0.14f);
                }
                if (_verticalVel < 0f) _verticalVel = -2f;
                _coyoteTimer = coyoteTime;
                if (transform.position.y > -0.25f)
                    _lastSafePos = new Vector3(transform.position.x, transform.position.y, 0f);
            }
            else
            {
                _verticalVel += gravity * Time.deltaTime;
            }
            _wasGrounded = grounded;

            if (_jumpBufferTimer > 0f && _coyoteTimer > 0f)
            {
                _verticalVel = jumpVelocity;
                _jumpBufferTimer = 0f;
                _coyoteTimer = 0f;
                GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.1f, new Color(0.75f, 0.92f, 1f), 7, 3.0f, 0.15f);
            }

            Vector3 velocity = new Vector3(moveX * moveSpeed, _verticalVel, 0f);
            _cc.Move(velocity * Time.deltaTime);
            LockZPlane();
        }

        private void LockZPlane()
        {
            Vector3 p = transform.position;
            if (Mathf.Abs(p.z) > 0.001f)
            {
                _cc.enabled = false;
                transform.position = new Vector3(p.x, p.y, 0f);
                _cc.enabled = true;
            }
        }

        private void HandleCombatInputs()
        {
            var mouse = Mouse.current;
            var kb = Keyboard.current;
            var gm = GameManager.Instance;

            bool slashPressed = (mouse != null && mouse.leftButton.wasPressedThisFrame) || (kb != null && kb.jKey.wasPressedThisFrame);
            if (slashPressed && _slashCdTimer <= 0f)
            {
                PerformSpiritSlash();
            }

            bool dashPressed = kb != null && (kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.kKey.wasPressedThisFrame);
            if (dashPressed)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.WindDash))
                    gm.ShowToast("Wind Dash locked — attune the Spring Garden Shrine!", 2.2f);
                else if (_dashCdTimer <= 0f)
                    TryWindDash();
            }

            bool arcPressed = (mouse != null && mouse.rightButton.wasPressedThisFrame) || (kb != null && kb.lKey.wasPressedThisFrame);
            if (arcPressed)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.SpiritArc))
                    gm.ShowToast("Spirit Arc locked — cross the Summer Bridge to unlock!", 2.2f);
                else if (_arcCdTimer <= 0f)
                    TrySpiritArc();
            }

            if (kb != null && kb.qKey.wasPressedThisFrame)
            {
                if (gm != null && !gm.IsAbilityUnlocked(AbilityType.ChordSmash))
                    gm.ShowToast("Chord Smash locked — find the Autumn Lanterns Shrine!", 2.2f);
                else if (_smashCdTimer <= 0f)
                    TryChordSmash();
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

            Vector3 center = transform.position + new Vector3(_facingSign * (slashRange * 0.65f), 0.78f, 0f);
            SpawnSlashArcVfx(center, _facingSign);

            bool hitAny = false;
            Collider[] hits = Physics.OverlapSphere(center, slashRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i].TryGetComponent<EnemyController>(out var enemy))
                {
                    if (enemy.TakeDamage(slashDamage, isHeavySmash: false)) hitAny = true;
                }
                else if (hits[i].TryGetComponent<BossController>(out var boss))
                {
                    if (boss.TakeDamage(slashDamage, isHeavySmash: false)) hitAny = true;
                }
            }

            if (hitAny)
            {
                GainEnergy(1);
                GameFeelManager.Instance?.TriggerHitStop(0.04f);
                GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.9f, "+1 Energy", new Color(0.35f, 0.88f, 1f), 20);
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
            _invulnTimer = Mathf.Max(_invulnTimer, dashDuration + 0.12f);
            _verticalVel = 0f;

            SeasonalMusicManager.Instance?.PlayDash();
            GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.7f, new Color(0.55f, 1f, 0.85f), 12, 5.2f, 0.22f);
            SpawnRingEffect(transform.position + Vector3.up * 0.6f, 1.35f, new Color(0.55f, 1f, 0.85f), 0.24f);
        }

        private Vector3 Get25DAimDirection()
        {
            if (_cam == null) _cam = Camera.main;
            var mouse = Mouse.current;
            if (_cam != null && mouse != null)
            {
                Ray ray = _cam.ScreenPointToRay(mouse.position.ReadValue());
                Plane xyPlane = new Plane(Vector3.forward, Vector3.zero);
                if (xyPlane.Raycast(ray, out float enter))
                {
                    Vector3 target = ray.GetPoint(enter);
                    Vector3 origin = transform.position + Vector3.up * 0.8f;
                    Vector3 dir = target - origin;
                    dir.z = 0f;
                    if (dir.sqrMagnitude > 0.04f) return dir.normalized;
                }
            }
            return new Vector3(_facingSign, 0f, 0f);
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

            Vector3 aimDir = Get25DAimDirection();
            var boltGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            boltGo.name = "SpiritArcBolt";
            boltGo.transform.position = transform.position + Vector3.up * 0.85f + aimDir * 0.85f;
            boltGo.transform.localScale = Vector3.one * 0.44f;

            var col = boltGo.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = boltGo.GetComponent<Renderer>();
            if (rend != null)
            {
                if (vfxGlowMaterial != null) rend.sharedMaterial = vfxGlowMaterial;
                rend.material.color = new Color(0.4f, 0.95f, 1f);
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", new Color(0.3f, 0.88f, 1f) * 2.2f);
                }
            }

            var proj = boltGo.AddComponent<Projectile>();
            proj.Launch(aimDir, true, arcDamage, arcProjectileSpeed);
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
            IsometricCamera.Instance?.Shake(0.32f, 0.24f);
            GameFeelManager.Instance?.TriggerHitStop(0.06f);
            GameFeelManager.Instance?.SpawnParticleBurst(transform.position + Vector3.up * 0.5f, new Color(1f, 0.84f, 0.25f), 20, 7.2f, 0.26f);

            SpawnRingEffect(transform.position + Vector3.up * 0.4f, smashRadius, new Color(1f, 0.84f, 0.25f), 0.36f);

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
                    TeleportTo(_lastSafePos + Vector3.up * 0.35f);
                    GameManager.Instance?.ShowToast("Fell into the chasm! Jump [Space] + Wind Dash [Shift] to cross.", 2.8f);
                }
            }
        }

        public void TeleportTo(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = new Vector3(pos.x, pos.y, 0f);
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
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.9f, "+1 Life", new Color(0.32f, 0.95f, 0.48f), 22);
            GameManager.Instance?.NotifyStateChanged();
        }

        public void TakeDamage(int amount, bool bypassInvuln = false)
        {
            if (!bypassInvuln && _invulnTimer > 0f) return;

            LifeCells = Mathf.Max(0, LifeCells - amount);
            _invulnTimer = invulnerabilityDuration;
            SeasonalMusicManager.Instance?.PlayPlayerHurt();
            IsometricCamera.Instance?.Shake(0.24f, 0.18f);
            GameFeelManager.Instance?.TriggerHitStop(0.05f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.9f, $"-{amount} HP", new Color(1f, 0.32f, 0.38f), 24);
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

        private void SpawnSlashArcVfx(Vector3 pos, float facingSign)
        {
            if (slashArcMesh == null)
            {
                SpawnRingEffect(pos, slashRadius, new Color(0.45f, 0.9f, 1f), 0.16f);
                return;
            }

            var go = new GameObject("SlashArcVfx");
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            go.transform.rotation = Quaternion.Euler(0f, facingSign > 0f ? 0f : 180f, 0f);
            go.transform.localScale = Vector3.one * 1.1f;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = slashArcMesh;
            var mr = go.AddComponent<MeshRenderer>();
            if (vfxGlowMaterial != null) mr.sharedMaterial = vfxGlowMaterial;
            mr.material.color = new Color(0.42f, 0.95f, 1f);
            if (mr.material.HasProperty("_EmissionColor"))
            {
                mr.material.EnableKeyword("_EMISSION");
                mr.material.SetColor("_EmissionColor", new Color(0.35f, 0.9f, 1f) * 2.2f);
            }
            go.AddComponent<ExpandingRingVfx>().Init(1.65f, 0.17f);
        }

        private void SpawnRingEffect(Vector3 pos, float targetRadius, Color color, float life)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ring.name = "VfxRing";
            ring.transform.position = new Vector3(pos.x, pos.y, 0f);
            ring.transform.localScale = new Vector3(0.3f, 0.3f, 0.15f);

            var col = ring.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var rend = ring.GetComponent<Renderer>();
            if (rend != null)
            {
                if (vfxGlowMaterial != null) rend.sharedMaterial = vfxGlowMaterial;
                rend.material.color = color;
                if (rend.material.HasProperty("_EmissionColor"))
                {
                    rend.material.EnableKeyword("_EMISSION");
                    rend.material.SetColor("_EmissionColor", color * 1.6f);
                }
            }

            var fx = ring.AddComponent<ExpandingRingVfx>();
            fx.Init(targetRadius * 1.8f, life);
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
            transform.localScale = new Vector3(d, d, 0.18f);
            if (_elapsed >= _life) Destroy(gameObject);
        }
    }
}
