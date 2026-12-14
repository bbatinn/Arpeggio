using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Floating Golden Musical Note (Do, Mi, Sol, Si) tied to a Vivaldi Season.
    /// Collected automatically on touch or via [E].
    /// </summary>
    public class MusicalNotePickup : MonoBehaviour, IInteractable
    {
        [Header("Note Settings (Editable in Inspector)")]
        [SerializeField] private NoteId noteId = NoteId.Do;
        [SerializeField] private SeasonType season = SeasonType.Spring;
        [SerializeField] private float bobAmplitude = 0.18f;
        [SerializeField] private float spinSpeed = 80f;

        private Vector3 _basePos;
        private bool _collected;

        public void Configure(NoteId id, SeasonType noteSeason)
        {
            noteId = id;
            season = noteSeason;
        }

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (_collected) return;
            float y = _basePos.y + Mathf.Sin(Time.time * 2.8f) * bobAmplitude;
            transform.position = new Vector3(_basePos.x, y, _basePos.z);
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                Collect(player);
            }
        }

        public void Interact(PlayerController player)
        {
            if (!_collected) Collect(player);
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
