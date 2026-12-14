using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Cyan pedestal shrine that unlocks Wind Dash, Spirit Arc, or Chord Smash when interacted with [E].
    /// </summary>
    public class AbilityShrine : MonoBehaviour, IInteractable
    {
        [Header("Shrine Configuration (Editable in Inspector)")]
        [SerializeField] private AbilityType abilityToUnlock = AbilityType.WindDash;
        [SerializeField] private Renderer crystalRenderer;

        private bool _used;

        public void Configure(AbilityType ability, Renderer crystal)
        {
            abilityToUnlock = ability;
            crystalRenderer = crystal;
        }

        private void Update()
        {
            if (crystalRenderer != null)
            {
                crystalRenderer.transform.Rotate(Vector3.up, (_used ? 20f : 75f) * Time.deltaTime);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_used) return;
            if (other.TryGetComponent<PlayerController>(out var player))
            {
                player.SetNearbyInteractable(this, $"[E] Attune Shrine: {GameManager.FormatAbilityName(abilityToUnlock)}");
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
            if (_used) return;
            _used = true;
            GameManager.Instance?.UnlockAbility(abilityToUnlock);
            player.ClearNearbyInteractable(this);

            if (crystalRenderer != null && crystalRenderer.material != null)
            {
                crystalRenderer.material.color = new Color(0.25f, 0.35f, 0.45f);
                if (crystalRenderer.material.HasProperty("_EmissionColor"))
                    crystalRenderer.material.SetColor("_EmissionColor", Color.black);
            }
        }
    }
}
