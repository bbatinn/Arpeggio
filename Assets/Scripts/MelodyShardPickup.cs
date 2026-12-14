using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Collectible Melody Shard (4 per Season = 16 total) placed in guiding platform/dash arcs.
    /// Plays an ascending note of that season's Vivaldi motif and refills +1 Energy.
    /// </summary>
    public class MelodyShardPickup : MonoBehaviour
    {
        [Header("Shard Settings (Editable in Inspector)")]
        [SerializeField] private SeasonType season = SeasonType.Spring;
        [SerializeField] private int pitchStep = 0;
        [SerializeField] private float bobAmp = 0.14f;
        [SerializeField] private float spinSpeed = 110f;

        private Vector3 _basePos;
        private bool _collected;

        public void Configure(SeasonType shardSeason, int step)
        {
            season = shardSeason;
            pitchStep = step;
        }

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (_collected) return;
            float y = _basePos.y + Mathf.Sin(Time.time * 3.4f + pitchStep * 0.9f) * bobAmp;
            transform.position = new Vector3(_basePos.x, y, 0f);
            transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_collected) return;
            if (!other.TryGetComponent<PlayerController>(out var player)) return;

            _collected = true;
            if (player.EnergyCells < player.MaxEnergyCells)
                player.GainEnergy(1);

            SeasonalMusicManager.Instance?.PlayShardNote(season, pitchStep);
            GameFeelManager.Instance?.SpawnParticleBurst(transform.position, new Color(1f, 0.90f, 0.42f), 8, 4.2f, 0.18f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 0.8f, "♪", new Color(1f, 0.92f, 0.45f), 26);
            GameManager.Instance?.CollectMelodyShard();

            gameObject.SetActive(false);
        }
    }
}
