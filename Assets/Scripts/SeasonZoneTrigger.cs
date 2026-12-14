using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Attach to zone trigger volumes to switch the current Vivaldi season, lighting, particles, and HUD label.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SeasonZoneTrigger : MonoBehaviour
    {
        [Header("Zone Identity (Editable in Inspector)")]
        [SerializeField] private string locationId = "Zone1_Garden";
        [SerializeField] private string zoneDisplayName = "Spring Garden (La Primavera)";
        [SerializeField] private SeasonType season = SeasonType.Spring;
        [SerializeField] private bool activatesBossFight;

        public void Configure(string locId, string displayName, SeasonType zoneSeason, bool bossTrigger = false)
        {
            locationId = locId;
            zoneDisplayName = displayName;
            season = zoneSeason;
            activatesBossFight = bossTrigger;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!other.TryGetComponent<PlayerController>(out _)) return;

            if (GameManager.Instance != null && GameManager.Instance.IsVictory)
                return;

            if (SeasonAtmosphereManager.Instance != null)
                SeasonAtmosphereManager.Instance.SetSeason(season);

            if (SeasonalMusicManager.Instance != null)
                SeasonalMusicManager.Instance.SetSeason(season);

            if (GameManager.Instance != null)
                GameManager.Instance.SetCurrentZone(locationId, zoneDisplayName, season);

            if (activatesBossFight && GameManager.Instance != null && GameManager.Instance.Boss != null)
                GameManager.Instance.Boss.ActivateEncounter();
        }
    }
}
