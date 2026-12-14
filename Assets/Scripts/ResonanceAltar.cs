using System.Collections;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Final 4-Pedestal Resonance Altar: once the Boss is defeated, previews the ascending Four Seasons
    /// melody (Do -> Mi -> Sol -> Si) and validates the player's [1]-[4] (or [E]) input sequence.
    /// </summary>
    public class ResonanceAltar : MonoBehaviour, IInteractable
    {
        [Header("4 Pedestals in Order: 0=Do(Spring), 1=Mi(Summer), 2=Sol(Autumn), 3=Si(Winter)")]
        [SerializeField] private Renderer[] pedestalRenderers = new Renderer[4];
        [SerializeField] private Color inactiveColor = new Color(0.25f, 0.25f, 0.32f);
        [SerializeField] private Color previewColor = new Color(0.4f, 0.9f, 1f);
        [SerializeField] private Color litGoldColor = new Color(1f, 0.82f, 0.25f);

        private bool _activated;
        private bool _completed;
        private int _nextStep;
        private Coroutine _previewRoutine;

        public void Configure(Renderer[] pedestals)
        {
            pedestalRenderers = pedestals;
        }

        private void Start()
        {
            ResetPedestalVisuals();
        }

        public void ActivateAltar()
        {
            _activated = true;
            _nextStep = 0;
            PlayMelodyPreview();
        }

        public void PlayMelodyPreview()
        {
            if (_previewRoutine != null) StopCoroutine(_previewRoutine);
            _previewRoutine = StartCoroutine(PreviewSequenceRoutine());
        }

        private IEnumerator PreviewSequenceRoutine()
        {
            for (int i = 0; i < 4; i++)
            {
                SetPedestalColor(i, previewColor, true);
                SeasonalMusicManager.Instance?.PlayNoteChime((NoteId)i);
                yield return new WaitForSeconds(0.5f);
                SetPedestalColor(i, i < _nextStep ? litGoldColor : inactiveColor, i < _nextStep);
                yield return new WaitForSeconds(0.15f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_activated || _completed) return;
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                player.SetNearbyInteractable(this, "[1] Do  [2] Mi  [3] Sol  [4] Si  |  [E] Replay Hint");
            }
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
            if (!_activated || _completed) return;
            PlayMelodyPreview();
        }

        public void PlayNoteInput(NoteId note, PlayerController player)
        {
            if (!_activated || _completed) return;

            int idx = (int)note;
            if (idx == _nextStep)
            {
                SetPedestalColor(idx, litGoldColor, true);
                SeasonalMusicManager.Instance?.PlayNoteChime(note);
                _nextStep++;

                if (_nextStep >= 4)
                {
                    _completed = true;
                    player.ClearNearbyInteractable(this);
                    GameManager.Instance?.TriggerVictory();
                }
                else
                {
                    GameManager.Instance?.ShowToast($"Correct! ({_nextStep}/4) Next: {(NoteId)_nextStep}", 1.5f);
                }
            }
            else
            {
                SeasonalMusicManager.Instance?.PlayDissonance();
                _nextStep = 0;
                ResetPedestalVisuals();
                player.TakeDamage(1, bypassInvuln: true);
                GameManager.Instance?.ShowToast("Dissonant note! Sequence reset (-1 Life). Order: [1]Do -> [2]Mi -> [3]Sol -> [4]Si", 3.2f);
            }
        }

        private void ResetPedestalVisuals()
        {
            for (int i = 0; i < 4; i++) SetPedestalColor(i, inactiveColor, false);
        }

        private void SetPedestalColor(int index, Color c, bool emissive)
        {
            if (pedestalRenderers == null || index < 0 || index >= pedestalRenderers.Length) return;
            var r = pedestalRenderers[index];
            if (r == null || r.material == null) return;
            r.material.color = c;
            if (r.material.HasProperty("_EmissionColor"))
            {
                if (emissive)
                {
                    r.material.EnableKeyword("_EMISSION");
                    r.material.SetColor("_EmissionColor", c * 1.5f);
                }
                else
                {
                    r.material.SetColor("_EmissionColor", Color.black);
                }
            }
        }
    }
}
