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
        public Color skyTopColor;
        public Color skyMidColor;
        public Color skyHorizonColor;
        public Color skySunColor;
        public Color fogColor;
        public float fogDensity;
        public ParticleSystem ambientParticles;
    }

    /// <summary>
    /// Smoothly blends directional lighting, Trilight gradient ambient colors, custom SkyBackdrop shader
    /// (Top/Mid/Horizon/Sun), fog, and seasonal particle systems across the Four Seasons zones.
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
        private Color _targetBackdropTop = new Color(0.44f, 0.52f, 0.82f);
        private Color _targetBackdropMid = new Color(0.86f, 0.66f, 0.78f);
        private Color _targetBackdropHorizon = new Color(1.0f, 0.90f, 0.82f);
        private Color _targetBackdropSun = new Color(1.0f, 0.95f, 0.80f);
        private Color _targetFogColor = new Color(0.84f, 0.80f, 0.82f);
        private float _targetFogDensity = 0.006f;

        private Material _skyMatInstance;
        private Color _curTop, _curMid, _curHorizon, _curSun;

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
                _targetBackdropTop = p.skyTopColor;
                _targetBackdropMid = p.skyMidColor;
                _targetBackdropHorizon = p.skyHorizonColor;
                _targetBackdropSun = p.skySunColor;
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
                _targetBackdropTop = p.skyTopColor;
                _targetBackdropMid = p.skyMidColor;
                _targetBackdropHorizon = p.skyHorizonColor;
                _targetBackdropSun = p.skySunColor;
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

                _curTop = _targetBackdropTop;
                _curMid = _targetBackdropMid;
                _curHorizon = _targetBackdropHorizon;
                _curSun = _targetBackdropSun;
                ApplySkyShaderColors();
            }
            UpdateParticlesForSeason(season);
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

            _curTop = Color.Lerp(_curTop, _targetBackdropTop, t);
            _curMid = Color.Lerp(_curMid, _targetBackdropMid, t);
            _curHorizon = Color.Lerp(_curHorizon, _targetBackdropHorizon, t);
            _curSun = Color.Lerp(_curSun, _targetBackdropSun, t);
            ApplySkyShaderColors();
        }

        private void ApplySkyShaderColors()
        {
            if (_skyMatInstance == null) return;
            if (_skyMatInstance.HasProperty("_TopColor")) _skyMatInstance.SetColor("_TopColor", _curTop);
            if (_skyMatInstance.HasProperty("_MidColor")) _skyMatInstance.SetColor("_MidColor", _curMid);
            if (_skyMatInstance.HasProperty("_HorizonColor")) _skyMatInstance.SetColor("_HorizonColor", _curHorizon);
            if (_skyMatInstance.HasProperty("_SunColor")) _skyMatInstance.SetColor("_SunColor", _curSun);
        }
    }
}
