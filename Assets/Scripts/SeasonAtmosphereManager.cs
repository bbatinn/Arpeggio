using System;
using UnityEngine;

namespace Arpeggio
{
    [Serializable]
    public struct SeasonAtmosphereProfile
    {
        public SeasonType season;
        public string displayTitle;
        public Color directionalLightColor;
        public float lightIntensity;
        public Color ambientColor;
        public Color fogColor;
        public float fogDensity;
        public ParticleSystem ambientParticles;
    }

    /// <summary>
    /// Smoothly blends lighting, fog, and seasonal particle systems when the player moves across the Four Seasons zones.
    /// All colors, intensities, and particle emitters can be tuned directly in the Inspector.
    /// </summary>
    public class SeasonAtmosphereManager : MonoBehaviour
    {
        public static SeasonAtmosphereManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private float blendSpeed = 2.5f;

        [Header("Four Seasons Atmosphere Profiles (Editable in Inspector)")]
        [SerializeField] private SeasonAtmosphereProfile[] profiles;

        private SeasonType _activeSeason = SeasonType.Courtyard;
        private Color _targetLightColor = new Color(1f, 0.94f, 0.86f);
        private float _targetLightIntensity = 1.25f;
        private Color _targetAmbientColor = new Color(0.35f, 0.33f, 0.38f);
        private Color _targetFogColor = new Color(0.84f, 0.80f, 0.82f);
        private float _targetFogDensity = 0.008f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            ApplySeasonImmediate(SeasonType.Courtyard);
        }

        public void ConfigureProfiles(Light dirLight, SeasonAtmosphereProfile[] configuredProfiles)
        {
            mainDirectionalLight = dirLight;
            profiles = configuredProfiles;
        }

        public void SetSeason(SeasonType season)
        {
            if (_activeSeason == season) return;
            _activeSeason = season;

            if (FindProfile(season, out var p))
            {
                _targetLightColor = p.directionalLightColor;
                _targetLightIntensity = p.lightIntensity;
                _targetAmbientColor = p.ambientColor;
                _targetFogColor = p.fogColor;
                _targetFogDensity = p.fogDensity;
            }

            UpdateParticlesForSeason(season);
        }

        public void ApplySeasonImmediate(SeasonType season)
        {
            _activeSeason = season;
            if (FindProfile(season, out var p))
            {
                _targetLightColor = p.directionalLightColor;
                _targetLightIntensity = p.lightIntensity;
                _targetAmbientColor = p.ambientColor;
                _targetFogColor = p.fogColor;
                _targetFogDensity = p.fogDensity;

                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = _targetLightColor;
                    mainDirectionalLight.intensity = _targetLightIntensity;
                }
                RenderSettings.ambientLight = _targetAmbientColor;
                RenderSettings.fogColor = _targetFogColor;
                RenderSettings.fogDensity = _targetFogDensity;
            }
            UpdateParticlesForSeason(season);
        }

        public string GetSeasonDisplayTitle(SeasonType season)
        {
            if (FindProfile(season, out var p) && !string.IsNullOrEmpty(p.displayTitle))
                return p.displayTitle;
            return season.ToString();
        }

        private void UpdateParticlesForSeason(SeasonType active)
        {
            if (profiles == null) return;
            for (int i = 0; i < profiles.Length; i++)
            {
                var ps = profiles[i].ambientParticles;
                if (ps == null) continue;

                bool shouldPlay = profiles[i].season == active ||
                                  (active == SeasonType.Restored && profiles[i].season == SeasonType.Spring);
                if (shouldPlay && !ps.isPlaying) ps.Play();
                else if (!shouldPlay && ps.isPlaying) ps.Stop();
            }
        }

        private bool FindProfile(SeasonType season, out SeasonAtmosphereProfile found)
        {
            if (profiles != null)
            {
                for (int i = 0; i < profiles.Length; i++)
                {
                    if (profiles[i].season == season)
                    {
                        found = profiles[i];
                        return true;
                    }
                }
            }
            found = default;
            return false;
        }

        private void Update()
        {
            float t = Mathf.Clamp01(blendSpeed * Time.deltaTime);
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.color = Color.Lerp(mainDirectionalLight.color, _targetLightColor, t);
                mainDirectionalLight.intensity = Mathf.Lerp(mainDirectionalLight.intensity, _targetLightIntensity, t);
            }
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, _targetAmbientColor, t);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, _targetFogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, _targetFogDensity, t);
        }
    }
}
