using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// High temple Resonance Bell rung by Spirit Arc [RMB] (or Chord Smash [Q]) to shatter a Note Seal
    /// and turn abilities into musical world instruments.
    /// </summary>
    public class ResonanceBell : MonoBehaviour
    {
        [Header("Bell Settings (Editable in Inspector)")]
        [SerializeField] private Renderer bellRenderer;
        [SerializeField] private NoteId ringNote = NoteId.Mi;
        [SerializeField] private Color rungGoldColor = new Color(1f, 0.86f, 0.30f);

        public bool IsRung { get; private set; }

        private float _swingTimer;

        public void Configure(Renderer rend, NoteId note)
        {
            bellRenderer = rend;
            ringNote = note;
        }

        public void RingBell()
        {
            if (IsRung) return;
            IsRung = true;
            _swingTimer = 1.2f;

            SeasonalMusicManager.Instance?.PlayNoteChime(ringNote);
            SeasonalMusicManager.Instance?.PlayShrineUnlock();
            GameFeelManager.Instance?.SpawnParticleBurst(transform.position, rungGoldColor, 18, 6.2f, 0.24f);
            GameFeelManager.Instance?.SpawnFloatingText(transform.position + Vector3.up * 1.2f, "BELL RESONATED!", rungGoldColor, 24);
            GameManager.Instance?.ShowToast("Resonance Bell rung! The Summer Note seal has shattered!", 3.2f);

            if (bellRenderer != null && bellRenderer.material != null)
            {
                var mat = bellRenderer.material;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", rungGoldColor);
                else mat.color = rungGoldColor;
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", rungGoldColor * 2.1f);
                }
            }
        }

        private void Update()
        {
            if (_swingTimer > 0f)
            {
                _swingTimer -= Time.deltaTime;
                float angle = Mathf.Sin(_swingTimer * 18f) * 16f * (_swingTimer / 1.2f);
                transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            }
        }
    }
}
