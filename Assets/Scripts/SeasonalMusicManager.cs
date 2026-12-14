using System.Collections.Generic;
using UnityEngine;

namespace Arpeggio
{
    /// <summary>
    /// Manages Vivaldi Four Seasons adaptive background music and procedural harmonic SFX.
    /// Assign your own AudioClips in the Inspector to replace the built-in procedural synthesis without writing code.
    /// </summary>
    public class SeasonalMusicManager : MonoBehaviour
    {
        public static SeasonalMusicManager Instance { get; private set; }

        [Header("Optional Custom Vivaldi Four Seasons Clips (Leave Empty for Built-in Synth)")]
        [SerializeField] private AudioClip courtyardClip;
        [SerializeField] private AudioClip springClip;
        [SerializeField] private AudioClip summerClip;
        [SerializeField] private AudioClip autumnClip;
        [SerializeField] private AudioClip winterClip;
        [SerializeField] private AudioClip silenceBossClip;
        [SerializeField] private AudioClip finaleRestoredClip;

        [Header("Mixer / Volume Settings")]
        [Range(0f, 1f)] [SerializeField] private float musicVolume = 0.28f;
        [Range(0f, 1f)] [SerializeField] private float sfxVolume = 0.5f;
        [SerializeField] private float crossfadeSpeed = 1.8f;

        private readonly Dictionary<SeasonType, AudioSource> _stemSources = new Dictionary<SeasonType, AudioSource>();
        private AudioSource _sfxSource;
        private SeasonType _currentSeason = SeasonType.Courtyard;
        private readonly bool[] _unlockedNotes = new bool[4];

        public bool IsMuted { get; private set; }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
        }

        private static readonly float[] NoteFreqs = { 261.63f, 329.63f, 392.00f, 493.88f }; // C4 (Do), E4 (Mi), G4 (Sol), B4 (Si)

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            CreateStem(SeasonType.Courtyard, courtyardClip != null ? courtyardClip : BuildCourtyardClip());
            CreateStem(SeasonType.Spring, springClip != null ? springClip : BuildSpringVivaldiClip());
            CreateStem(SeasonType.Summer, summerClip != null ? summerClip : BuildSummerVivaldiClip());
            CreateStem(SeasonType.Autumn, autumnClip != null ? autumnClip : BuildAutumnVivaldiClip());
            CreateStem(SeasonType.Winter, winterClip != null ? winterClip : BuildWinterVivaldiClip());
            CreateStem(SeasonType.Silence, silenceBossClip != null ? silenceBossClip : BuildSilenceBossClip());
            CreateStem(SeasonType.Restored, finaleRestoredClip != null ? finaleRestoredClip : BuildFinaleClip());
        }

        private void CreateStem(SeasonType season, AudioClip clip)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.clip = clip;
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = season == SeasonType.Courtyard ? musicVolume : 0f;
            src.Play();
            _stemSources[season] = src;
        }

        private void Update()
        {
            foreach (var kvp in _stemSources)
            {
                float target = GetTargetVolumeForSeason(kvp.Key);
                kvp.Value.volume = Mathf.MoveTowards(kvp.Value.volume, target, crossfadeSpeed * Time.deltaTime);
            }
        }

        private float GetTargetVolumeForSeason(SeasonType stem)
        {
            if (_currentSeason == SeasonType.Restored)
            {
                if (stem == SeasonType.Restored) return musicVolume * 1.15f;
                if (stem == SeasonType.Spring || stem == SeasonType.Summer || stem == SeasonType.Autumn || stem == SeasonType.Winter)
                    return musicVolume * 0.22f;
                return 0f;
            }

            if (stem == _currentSeason)
            {
                // Uncollected seasonal zones play softer until their sacred note is recovered
                if (stem == SeasonType.Spring && !_unlockedNotes[0]) return musicVolume * 0.45f;
                if (stem == SeasonType.Summer && !_unlockedNotes[1]) return musicVolume * 0.45f;
                if (stem == SeasonType.Autumn && !_unlockedNotes[2]) return musicVolume * 0.45f;
                if (stem == SeasonType.Winter && !_unlockedNotes[3]) return musicVolume * 0.45f;
                return musicVolume;
            }

            // In Courtyard, gently layer already-recovered seasons softly underneath!
            if (_currentSeason == SeasonType.Courtyard)
            {
                if (stem == SeasonType.Spring && _unlockedNotes[0]) return musicVolume * 0.28f;
                if (stem == SeasonType.Summer && _unlockedNotes[1]) return musicVolume * 0.28f;
                if (stem == SeasonType.Autumn && _unlockedNotes[2]) return musicVolume * 0.28f;
                if (stem == SeasonType.Winter && _unlockedNotes[3]) return musicVolume * 0.28f;
            }

            return 0f;
        }

        public void SetSeason(SeasonType season)
        {
            _currentSeason = season;
        }

        public void UnlockNoteLayer(NoteId note)
        {
            int idx = (int)note;
            if (idx >= 0 && idx < _unlockedNotes.Length)
            {
                _unlockedNotes[idx] = true;
            }
        }

        public void ResetMusicState()
        {
            for (int i = 0; i < _unlockedNotes.Length; i++) _unlockedNotes[i] = false;
            _currentSeason = SeasonType.Courtyard;
        }

        // --- Procedural SFX ---
        public void PlayNoteChime(NoteId note)
        {
            float freq = NoteFreqs[Mathf.Clamp((int)note, 0, NoteFreqs.Length - 1)];
            var clip = SynthesizeChime($"Note_{note}", new[] { freq, freq * 1.5f }, 0.65f, 0.55f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlaySlash()
        {
            var clip = SynthesizeSweep("Slash", 520f, 180f, 0.14f, 0.42f, true);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayDash()
        {
            var clip = SynthesizeSweep("Dash", 320f, 760f, 0.22f, 0.4f, true);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlaySpiritArc()
        {
            var clip = SynthesizeChime("SpiritArc", new[] { 659.25f, 987.77f }, 0.22f, 0.38f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayChordSmash()
        {
            var clip = SynthesizeChime("ChordSmash", new[] { 130.81f, 261.63f, 329.63f, 392.00f }, 0.55f, 0.65f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayShieldBreak()
        {
            var clip = SynthesizeSweep("ShieldBreak", 920f, 220f, 0.35f, 0.55f, true);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayShrineUnlock()
        {
            var clip = SynthesizeArpeggio("ShrineUnlock", new[] { 261.63f, 329.63f, 392.00f, 523.25f }, 0.11f, 0.5f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayEnemyHit()
        {
            var clip = SynthesizeSweep("EnemyHit", 240f, 90f, 0.12f, 0.35f, false);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayPlayerHurt()
        {
            var clip = SynthesizeDissonance("Hurt", 0.28f, 0.45f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayDissonance()
        {
            var clip = SynthesizeDissonance("Dissonance", 0.5f, 0.55f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayGateOpen()
        {
            var clip = SynthesizeArpeggio("GateOpen", new[] { 261.63f, 329.63f, 392.00f, 493.88f, 523.25f }, 0.14f, 0.55f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlaySeasonAwakenFanfare()
        {
            var clip = SynthesizeArpeggio("SeasonAwaken", new[] { 329.63f, 415.30f, 493.88f, 659.25f }, 0.09f, 0.58f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayShardNote(SeasonType season, int step)
        {
            float[] scale;
            switch (season)
            {
                case SeasonType.Spring: scale = new[] { 329.63f, 415.30f, 493.88f, 659.25f }; break;
                case SeasonType.Summer: scale = new[] { 392.00f, 466.16f, 587.33f, 783.99f }; break;
                case SeasonType.Autumn: scale = new[] { 349.23f, 440.00f, 523.25f, 698.46f }; break;
                case SeasonType.Winter: scale = new[] { 261.63f, 311.13f, 392.00f, 523.25f }; break;
                default: scale = new[] { 261.63f, 329.63f, 392.00f, 523.25f }; break;
            }
            float freq = scale[Mathf.Clamp(step, 0, scale.Length - 1)];
            var clip = SynthesizeChime($"Shard_{season}_{step}", new[] { freq, freq * 2f }, 0.34f, 0.44f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        public void PlayVictoryFinale()
        {
            var clip = SynthesizeArpeggio("Victory", new[] { 261.63f, 329.63f, 392.00f, 493.88f, 523.25f, 659.25f, 783.99f }, 0.16f, 0.65f);
            _sfxSource.PlayOneShot(clip, sfxVolume);
        }

        // --- Procedural Vivaldi-Inspired Looping Clips ---
        private AudioClip BuildCourtyardClip()
        {
            // Calm C-G open fifth ambient pulse
            return BuildMelodyLoop("CourtyardLoop", new[]
            {
                261.63f, 0f, 392.00f, 0f,
                329.63f, 0f, 261.63f, 0f
            }, 0.55f, 0.22f, false);
        }

        private AudioClip BuildSpringVivaldiClip()
        {
            // Inspired by Vivaldi's Spring (La Primavera) bright E major motif
            return BuildMelodyLoop("SpringLoop", new[]
            {
                329.63f, 415.30f, 415.30f, 415.30f, 370.00f, 329.63f, 493.88f, 493.88f,
                415.30f, 415.30f, 415.30f, 370.00f, 329.63f, 493.88f, 415.30f, 329.63f
            }, 0.28f, 0.35f, true);
        }

        private AudioClip BuildSummerVivaldiClip()
        {
            // Inspired by Vivaldi's Summer (L'Estate) Presto urgent descending/ascending minor figures
            return BuildMelodyLoop("SummerLoop", new[]
            {
                392.00f, 466.16f, 587.33f, 392.00f, 349.23f, 466.16f, 523.25f, 349.23f,
                311.13f, 392.00f, 466.16f, 311.13f, 293.66f, 370.00f, 440.00f, 587.33f
            }, 0.19f, 0.38f, true);
        }

        private AudioClip BuildAutumnVivaldiClip()
        {
            // Inspired by Vivaldi's Autumn (L'Autunno) rhythmic pastoral dance
            return BuildMelodyLoop("AutumnLoop", new[]
            {
                349.23f, 440.00f, 440.00f, 349.23f, 523.25f, 440.00f, 392.00f, 349.23f,
                392.00f, 466.16f, 440.00f, 392.00f, 349.23f, 329.63f, 349.23f, 261.63f
            }, 0.26f, 0.36f, false);
        }

        private AudioClip BuildWinterVivaldiClip()
        {
            // Inspired by Vivaldi's Winter (L'Inverno) crisp staccato pizzicato shivering motif
            return BuildMelodyLoop("WinterLoop", new[]
            {
                261.63f, 261.63f, 311.13f, 311.13f, 392.00f, 392.00f, 493.88f, 493.88f,
                523.25f, 493.88f, 415.30f, 392.00f, 349.23f, 311.13f, 293.66f, 246.94f
            }, 0.21f, 0.36f, true);
        }

        private AudioClip BuildSilenceBossClip()
        {
            // Tense tritone/minor low pulse
            return BuildMelodyLoop("SilenceBossLoop", new[]
            {
                130.81f, 0f, 185.00f, 130.81f, 155.56f, 0f, 146.83f, 123.47f
            }, 0.34f, 0.32f, false);
        }

        private AudioClip BuildFinaleClip()
        {
            // Joyous ascending Four Seasons celebration arpeggio
            return BuildMelodyLoop("FinaleLoop", new[]
            {
                261.63f, 329.63f, 392.00f, 493.88f, 523.25f, 659.25f, 783.99f, 523.25f,
                392.00f, 493.88f, 587.33f, 783.99f, 659.25f, 523.25f, 392.00f, 329.63f
            }, 0.24f, 0.4f, true);
        }

        private static AudioClip BuildMelodyLoop(string clipName, float[] notes, float stepSec, float amp, bool staccato)
        {
            const int sampleRate = 22050;
            int stepSamples = Mathf.Max(1, Mathf.RoundToInt(stepSec * sampleRate));
            int totalSamples = stepSamples * notes.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                if (freq <= 0f) continue;

                int start = n * stepSamples;
                for (int i = 0; i < stepSamples; i++)
                {
                    float t = (float)i / sampleRate;
                    float norm = (float)i / stepSamples;
                    float attack = Mathf.Clamp01(norm * 14f);
                    float decay = staccato ? Mathf.Exp(-norm * 4.2f) : Mathf.Exp(-norm * 1.8f);
                    float env = attack * decay;

                    // String-like blend: fundamental + soft 2nd & 3rd harmonics
                    float wave = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.65f
                               + Mathf.Sin(2f * Mathf.PI * freq * 2f * t) * 0.25f
                               + Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * 0.10f;

                    data[start + i] += wave * env * amp;
                }
            }

            var clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeChime(string clipName, float[] freqs, float duration, float amp)
        {
            const int sampleRate = 22050;
            int total = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[total];
            float perFreq = amp / Mathf.Max(1, freqs.Length);

            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Clamp01(t * 60f) * Mathf.Exp(-t * 5.2f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * t)
                         + 0.35f * Mathf.Sin(2f * Mathf.PI * freqs[f] * 2f * t);
                }
                data[i] = sum * env * perFreq;
            }

            var clip = AudioClip.Create(clipName, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeArpeggio(string clipName, float[] freqs, float stepSec, float amp)
        {
            const int sampleRate = 22050;
            float tail = 0.45f;
            int total = Mathf.RoundToInt((freqs.Length * stepSec + tail) * sampleRate);
            float[] data = new float[total];

            for (int n = 0; n < freqs.Length; n++)
            {
                int startSample = Mathf.RoundToInt(n * stepSec * sampleRate);
                int noteLen = Mathf.RoundToInt(0.42f * sampleRate);
                for (int i = 0; i < noteLen && startSample + i < total; i++)
                {
                    float t = (float)i / sampleRate;
                    float env = Mathf.Clamp01(t * 50f) * Mathf.Exp(-t * 5.5f);
                    float wave = Mathf.Sin(2f * Mathf.PI * freqs[n] * t)
                               + 0.3f * Mathf.Sin(2f * Mathf.PI * freqs[n] * 2f * t);
                    data[startSample + i] += wave * env * amp * 0.55f;
                }
            }

            var clip = AudioClip.Create(clipName, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeSweep(string clipName, float startFreq, float endFreq, float duration, float amp, bool airy)
        {
            const int sampleRate = 22050;
            int total = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[total];
            float phase = 0f;

            for (int i = 0; i < total; i++)
            {
                float norm = (float)i / total;
                float freq = Mathf.Lerp(startFreq, endFreq, norm);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = (1f - norm) * Mathf.Clamp01(norm * 20f);
                float tone = Mathf.Sin(phase);
                if (airy)
                {
                    float noise = Mathf.Sin(i * 12.9898f) * 43758.5453f;
                    noise = (noise - Mathf.Floor(noise)) * 2f - 1f;
                    tone = tone * 0.65f + noise * 0.35f;
                }
                data[i] = tone * env * amp;
            }

            var clip = AudioClip.Create(clipName, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip SynthesizeDissonance(string clipName, float duration, float amp)
        {
            const int sampleRate = 22050;
            int total = Mathf.RoundToInt(duration * sampleRate);
            float[] data = new float[total];
            float[] freqs = { 146.83f, 155.56f, 207.65f };

            for (int i = 0; i < total; i++)
            {
                float t = (float)i / sampleRate;
                float env = Mathf.Clamp01(t * 40f) * Mathf.Exp(-t * 4.5f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float raw = Mathf.Sin(2f * Mathf.PI * freqs[f] * t);
                    sum += Mathf.Clamp(raw * 1.6f, -1f, 1f);
                }
                data[i] = (sum / freqs.Length) * env * amp;
            }

            var clip = AudioClip.Create(clipName, total, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
