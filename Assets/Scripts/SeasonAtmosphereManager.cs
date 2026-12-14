using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arpeggio
{
    [Serializable]
    public struct SeasonAtmosphereProfile
    {
        public SeasonType season;
        public string displayTitle;
        public Color directionalLightColor;
        public float lightIntensity;
        public Color ambientSkyColor;
        public Color ambientEquatorColor;
        public Color ambientGroundColor;
        public Color skyBackdropTint;
        public Color fogColor;
        public float fogDensity;
        public ParticleSystem ambientParticles;
    }

    /// <summary>
    /// Smoothly blends directional lighting, Trilight gradient ambient colors, painted sky backdrop tint,
    /// fog, and seasonal particle systems across the Four Seasons zones.
    /// </summary>
    public class SeasonAtmosphereManager : MonoBehaviour
    {
        public static SeasonAtmosphereManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private Renderer skyBackdropRenderer;
        [SerializeField] private float blendSpeed = 2.5f;

        [Header("Four Seasons Atmosphere Profiles (Editable in Inspector)")]
        [SerializeField] private SeasonAtmosphereProfile[] profiles;

        private SeasonType _activeSeason = SeasonType.Courtyard;
        private Color _targetLightColor = new Color(1f, 0.94f, 0.86f);
        private float _targetLightIntensity = 1.25f;
        private Color _targetSkyColor = new Color(0.55f, 0.56f, 0.72f);
        private Color _targetEquatorColor = new Color(0.45f, 0.40f, 0.44f);
        private Color _targetGroundColor = new Color(0.24f, 0.20f, 0.22f);
        private Color _targetBackdropTint = new Color(0.86f, 0.78f, 0.88f);
        private Color _targetFogColor = new Color(0.84f, 0.80f, 0.82f);
        private float _targetFogDensity = 0.007f;

        private Material _skyMatInstance;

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
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            if (skyBackdropRenderer != null)
                _skyMatInstance = skyBackdropRenderer.material;

            ApplySeasonImmediate(SeasonType.Courtyard);
        }

        public void ConfigureProfiles(Light dirLight, Renderer skyRenderer, SeasonAtmosphereProfile[] configuredProfiles)
        {
            mainDirectionalLight = dirLight;
            skyBackdropRenderer = skyRenderer;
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
                _targetSkyColor = p.ambientSkyColor;
                _targetEquatorColor = p.ambientEquatorColor;
                _targetGroundColor = p.ambientGroundColor;
                _targetBackdropTint = p.skyBackdropTint;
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
                _targetSkyColor = p.ambientSkyColor;
                _targetEquatorColor = p.ambientEquatorColor;
                _targetGroundColor = p.ambientGroundColor;
                _targetBackdropTint = p.skyBackdropTint;
                _targetFogColor = p.fogColor;
                _targetFogDensity = p.fogDensity;

                if (mainDirectionalLight != null)
                {
                    mainDirectionalLight.color = _targetLightColor;
                    mainDirectionalLight.intensity = _targetLightIntensity;
                }
                RenderSettings.ambientSkyColor = _targetSkyColor;
                RenderSettings.ambientEquatorColor = _targetEquatorColor;
                RenderSettings.ambientGroundColor = _targetGroundColor;
                RenderSettings.fogColor = _targetFogColor;
                RenderSettings.fogDensity = _targetFogDensity;
                ApplySkyColor(_targetBackdropTint);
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
            RenderSettings.ambientSkyColor = Color.Lerp(RenderSettings.ambientSkyColor, _targetSkyColor, t);
            RenderSettings.ambientEquatorColor = Color.Lerp(RenderSettings.ambientEquatorColor, _targetEquatorColor, t);
            RenderSettings.ambientGroundColor = Color.Lerp(RenderSettings.ambientGroundColor, _targetGroundColor, t);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, _targetFogColor, t);
            RenderSettings.fogDensity = Mathf.Lerp(RenderSettings.fogDensity, _targetFogDensity, t);

            if (_skyMatInstance != null)
            {
                Color current = _skyMatInstance.HasProperty("_BaseColor")
                    ? _skyMatInstance.GetColor("_BaseColor")
                    : _skyMatInstance.color;
                ApplySkyColor(Color.Lerp(current, _targetBackdropTint, t));
            }
        }

        private void ApplySkyColor(Color c)
        {
            if (_skyMatInstance == null) return;
            if (_skyMatInstance.HasProperty("_BaseColor")) _skyMatInstance.SetColor("_BaseColor", c);
            _skyMatInstance.color = c;
        }
    }
}
