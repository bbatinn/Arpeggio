using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Floating Golden Musical Note (Do, Mi, Sol, Si) tied to a Vivaldi Season.
    /// Can be sealed by Dissonant Spirits or a high Resonance Bell until cleared, making world progression meaningful.
    /// </summary>
    public class MusicalNotePickup : MonoBehaviour, IInteractable
    {
        [Header("Note Settings (Editable in Inspector)")]
        [SerializeField] private NoteId noteId = NoteId.Do;
        [SerializeField] private SeasonType season = SeasonType.Spring;
        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float spinSpeed = 80f;

        [Header("Silence Seal Lock (Optional — Editable in Inspector)")]
        [SerializeField] private EnemyController[] requiredEnemies;
        [SerializeField] private ResonanceBell requiredBell;
        [SerializeField] private GameObject sealCageVisual;
        [SerializeField] private string sealedHint = "Sealed by Dissonant Spirits!";

        private Vector3 _basePos;
        private bool _collected;
        private bool _isSealed;

        public void Configure(NoteId id, SeasonType noteSeason, EnemyController[] enemies = null, ResonanceBell bell = null, GameObject sealCage = null, string hint = "")
        {
            noteId = id;
            season = noteSeason;
            requiredEnemies = enemies;
            requiredBell = bell;
            sealCageVisual = sealCage;
            if (!string.IsNullOrEmpty(hint)) sealedHint = hint;
        }

        private void Start()
        {
            _basePos = transform.position;
            _isSealed = HasActiveSealCondition();
            if (sealCageVisual != null) sealCageVisual.SetActive(_isSealed);
        }

        private void Update()
        {
            if (_collected) return;

            if (_isSealed && !HasActiveSealCondition())
            {
                _isSealed = false;
                if (sealCageVisual != null) sealCageVisual.SetActive(false);
                SeasonalMusicManager.Instance?.PlayShieldBreak();
                GameFeelManager.Instance?.SpawnParticleBurst(_basePos, new Color(1f, 0.85f, 0.35f), 16, 5.5f, 0.24f);
                GameFeelManager.Instance?.SpawnFloatingText(_basePos + Vector3.up * 1.1f, "SEAL BROKEN!", new Color(1f, 0.86f, 0.35f), 22);
                GameManager.Instance?.ShowToast($"Note {noteId} ({season}) unsealed — collect it to awaken the season!", 3.2f);
            }

            float y = _basePos.y + Mathf.Sin(Time.time * 2.8f) * bobAmplitude;
            transform.position = new Vector3(_basePos.x, y, 0f);
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
        }

        private bool HasActiveSealCondition()
        {
            if (requiredBell != null && !requiredBell.IsRung) return true;
            if (requiredEnemies != null)
            {
                for (int i = 0; i < requiredEnemies.Length; i++)
                {
                    if (requiredEnemies[i] != null) return true;
                }
            }
            return false;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (!other.TryGetComponent<PlayerController>(out var player)) return;

            if (_isSealed)
            {
                player.SetNearbyInteractable(this, sealedHint);
                GameManager.Instance?.ShowToast(sealedHint, 2.5f);
                return;
            }
            Collect(player);
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                player.ClearNearbyInteractable(this);
            }
        }

        public void Interact(PlayerController player)
        {
            if (_collected) return;
            if (_isSealed)
            {
                GameManager.Instance?.ShowToast(sealedHint, 2.5f);
                return;
            }
            Collect(player);
        }

        private void Collect(PlayerController player)
        {
            _collected = true;
            player.ClearNearbyInteractable(this);
            GameManager.Instance?.CollectNote(noteId, season);
            gameObject.SetActive(false);
        }
    }
}
