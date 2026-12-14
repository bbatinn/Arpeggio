using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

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
    /// Smoothly blends directional lighting, Trilight gradient ambient colors, SkyBackdrop shader,
    /// and Global Volume ColorAdjustments saturation. Unawakened seasons start desaturated & silent,
    /// then burst into vibrant color and particles the moment their Sacred Note is recovered.
    /// </summary>
    public class SeasonAtmosphereManager : MonoBehaviour
    {
        public static SeasonAtmosphereManager Instance { get; private set; }

        [Header("Scene References")]
        [SerializeField] private Light mainDirectionalLight;
        [SerializeField] private Renderer skyBackdropRenderer;
        [SerializeField] private Volume globalVolume;
        [SerializeField] private float blendSpeed = 2.6f;

        [Header("Muted vs Awakened Saturation (Editable in Inspector)")]
        [SerializeField] private float mutedSaturation = -55f;
        [SerializeField] private float awakenedSaturation = 14f;

        [Header("Four Seasons Atmosphere Profiles (Editable in Inspector)")]
        [SerializeField] private SeasonAtmosphereProfile[] profiles;

        private readonly HashSet<SeasonType> _awakenedSeasons = new HashSet<SeasonType>
        {
            SeasonType.Courtyard,
            SeasonType.Restored
        };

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
        private float _targetSaturation = 10f;

        private Material _skyMatInstance;
        private ColorAdjustments _colorAdjustments;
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

            if (globalVolume == null)
                globalVolume = FindFirstObjectByType<Volume>();
            if (globalVolume != null && globalVolume.profile != null)
                globalVolume.profile.TryGet(out _colorAdjustments);

            ApplySeasonImmediate(SeasonType.Courtyard);
        }

        public void ConfigureProfiles(Light dirLight, Renderer skyRenderer, Volume vol, SeasonAtmosphereProfile[] configuredProfiles)
        {
            mainDirectionalLight = dirLight;
            skyBackdropRenderer = skyRenderer;
            globalVolume = vol;
            profiles = configuredProfiles;
        }

        public bool IsSeasonAwakened(SeasonType season)
        {
            return _awakenedSeasons.Contains(season);
        }

        public void AwakenSeason(SeasonType season)
        {
            if (_awakenedSeasons.Add(season))
            {
                SeasonalMusicManager.Instance?.PlaySeasonAwakenFanfare();
                if (_activeSeason == season)
                {
                    RefreshTargetsForCurrentSeason();
                }
            }
        }

        public void SetSeason(SeasonType season)
        {
            if (_activeSeason == season) return;
            _activeSeason = season;
            RefreshTargetsForCurrentSeason();
        }

        private void RefreshTargetsForCurrentSeason()
        {
            if (FindProfile(_activeSeason, out var p))
            {
                bool isAwakened = IsSeasonAwakened(_activeSeason) || _activeSeason == SeasonType.Silence;
                _targetLightColor = isAwakened ? p.directionalLightColor : Color.Lerp(p.directionalLightColor, new Color(0.75f, 0.78f, 0.84f), 0.55f);
                _targetLightIntensity = isAwakened ? p.lightIntensity : p.lightIntensity * 0.72f;
                _targetSkyColor = p.ambientSkyColor;
                _targetEquatorColor = p.ambientEquatorColor;
                _targetGroundColor = p.ambientGroundColor;
                _targetBackdropTop = p.skyTopColor;
                _targetBackdropMid = p.skyMidColor;
                _targetBackdropHorizon = p.skyHorizonColor;
                _targetBackdropSun = p.skySunColor;
                _targetFogColor = isAwakened ? p.fogColor : Color.Lerp(p.fogColor, new Color(0.62f, 0.64f, 0.70f), 0.5f);
                _targetFogDensity = isAwakened ? p.fogDensity : p.fogDensity * 1.3f;

                if (_activeSeason == SeasonType.Courtyard) _targetSaturation = 6f;
                else if (_activeSeason == SeasonType.Silence) _targetSaturation = -18f;
                else _targetSaturation = isAwakened ? awakenedSaturation : mutedSaturation;
            }

            UpdateParticlesForSeason(_activeSeason);
        }

        public void ApplySeasonImmediate(SeasonType season)
        {
            _activeSeason = season;
            RefreshTargetsForCurrentSeason();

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
            if (_colorAdjustments != null) _colorAdjustments.saturation.Override(_targetSaturation);

            _curTop = _targetBackdropTop;
            _curMid = _targetBackdropMid;
            _curHorizon = _targetBackdropHorizon;
            _curSun = _targetBackdropSun;
            ApplySkyShaderColors();
        }

        private void UpdateParticlesForSeason(SeasonType active)
        {
            if (profiles == null) return;
            for (int i = 0; i < profiles.Length; i++)
            {
                var ps = profiles[i].ambientParticles;
                if (ps == null) continue;

                bool seasonMatches = profiles[i].season == active && IsSeasonAwakened(active);
                bool victoryBloom = active == SeasonType.Restored && profiles[i].season == SeasonType.Spring;
                bool shouldPlay = seasonMatches || victoryBloom;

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

            if (_colorAdjustments != null)
            {
                float curSat = _colorAdjustments.saturation.value;
                _colorAdjustments.saturation.Override(Mathf.Lerp(curSat, _targetSaturation, t));
            }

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
