using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Arpeggio
{
    /// <summary>
    /// Central game state coordinator: tracks 4 Sacred Season Notes (Do, Mi, Sol, Si),
    /// 16 Melody Shards, unlocked abilities, Season Awakening, Temple Gate unsealing,
    /// Boss defeat, Victory state, and clear live player objectives.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Scene Links (Auto-wired by Scene Builder)")]
        [SerializeField] private TempleGate templeGate;
        [SerializeField] private BossController boss;
        [SerializeField] private ResonanceAltar resonanceAltar;
        [SerializeField] private PlayerController player;

        [Header("Progression State (Read-Only at Runtime)")]
        [SerializeField] private bool[] collectedNotes = new bool[4];
        [SerializeField] private int collectedMelodyShards;
        [SerializeField] private int totalMelodyShards = 16;
        [SerializeField] private bool windDashUnlocked;
        [SerializeField] private bool spiritArcUnlocked;
        [SerializeField] private bool chordSmashUnlocked;

        public bool IsGameplayActive { get; private set; } = true;
        public bool IsBossDefeated { get; private set; }
        public bool IsVictory { get; private set; }
        public float RunElapsedSeconds { get; private set; }
        public string CurrentZoneId { get; private set; } = "CentralCourtyard";
        public string CurrentZoneDisplay { get; private set; } = "Central Courtyard";
        public SeasonType CurrentSeason { get; private set; } = SeasonType.Courtyard;

        public int CollectedShardCount => collectedMelodyShards;
        public int TotalShardCount => totalMelodyShards;
        public BossController Boss => boss;
        public ResonanceAltar Altar => resonanceAltar;
        public PlayerController Player => player;

        public event Action OnStateChanged;
        public event Action<string, float> OnToastMessage;
        public event Action<string> OnPromptChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (collectedNotes == null || collectedNotes.Length != 4)
                collectedNotes = new bool[4];
        }

        private void Start()
        {
            NotifyStateChanged();
        }

        private void Update()
        {
            if (IsGameplayActive && !IsVictory)
            {
                RunElapsedSeconds += Time.deltaTime;
            }

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && IsGameplayActive)
            {
                ResetRun();
            }
        }

        public void SetGameplayActive(bool active) => IsGameplayActive = active;

        public void StartDemo()
        {
            IsGameplayActive = true;
            RunElapsedSeconds = 0f;
            ShowToast("The Guardian of Silence froze the Four Seasons. Awaken Spring to begin!", 4.5f);
            NotifyStateChanged();
        }

        public void ConfigureSceneRefs(TempleGate gate, BossController bossCtrl, ResonanceAltar altar, PlayerController playerCtrl, int shardCount = 16)
        {
            templeGate = gate;
            boss = bossCtrl;
            resonanceAltar = altar;
            player = playerCtrl;
            totalMelodyShards = shardCount;
        }

        public bool HasNote(NoteId note)
        {
            int idx = (int)note;
            return idx >= 0 && idx < collectedNotes.Length && collectedNotes[idx];
        }

        public int CollectedNoteCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < collectedNotes.Length; i++)
                    if (collectedNotes[i]) count++;
                return count;
            }
        }

        public string GetCurrentObjectiveText()
        {
            if (IsVictory) return "Harmony Restored — Vivaldi's Four Seasons Live!";
            if (IsBossDefeated) return "Play Do -> Mi -> Sol -> Si [1-4] at the Resonance Altar!";
            if (CollectedNoteCount >= 4) return "Enter the unsealed Sanctum & defeat the Guardian of Silence!";

            switch (CurrentSeason)
            {
                case SeasonType.Courtyard:
                    return "Head East into the muted Spring Garden to awaken the first Season.";
                case SeasonType.Spring:
                    return HasNote(NoteId.Do)
                        ? "Spring Awakened! Cross the Summer Bridge East using Wind Dash [Shift]."
                        : "Defeat Spring Wisps, attune Wind Dash [E], and recover Note Do!";
                case SeasonType.Summer:
                    return HasNote(NoteId.Mi)
                        ? "Summer Awakened! Continue East into the Autumn Lanterns."
                        : "Attune Spirit Arc [E], then shoot the high Golden Bell [RMB] to unseal Note Mi!";
                case SeasonType.Autumn:
                    return HasNote(NoteId.Sol)
                        ? "Autumn Awakened! Advance East to the frozen Winter Pavilion."
                        : "Attune Chord Smash [E], shatter the Shielded Spirit [Q], and recover Note Sol!";
                case SeasonType.Winter:
                    return HasNote(NoteId.Si)
                        ? "All 4 Seasons Awakened! Enter the Temple Gate ahead."
                        : "Defeat the Winter Spirits to unseal Note Si and open the Sanctum Gate!";
                case SeasonType.Silence:
                    return "Defeat the Guardian of Silence (break its shield with Chord Smash [Q])!";
                default:
                    return "Recover the 4 Seasonal Notes (Do, Mi, Sol, Si) to restore Harmony.";
            }
        }

        public bool IsAbilityUnlocked(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.SpiritSlash: return true;
                case AbilityType.WindDash: return windDashUnlocked;
                case AbilityType.SpiritArc: return spiritArcUnlocked;
                case AbilityType.ChordSmash: return chordSmashUnlocked;
                default: return false;
            }
        }

        public void UnlockAbility(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.WindDash: windDashUnlocked = true; break;
                case AbilityType.SpiritArc: spiritArcUnlocked = true; break;
                case AbilityType.ChordSmash: chordSmashUnlocked = true; break;
            }

            if (SeasonalMusicManager.Instance != null)
                SeasonalMusicManager.Instance.PlayShrineUnlock();

            if (player != null)
                GameFeelManager.Instance?.SpawnParticleBurst(player.transform.position + Vector3.up * 1.2f, new Color(0.35f, 0.95f, 1f), 16, 5.5f, 0.24f);

            ShowToast($"Ability Unlocked: {FormatAbilityName(ability)}!", 3.2f);
            NotifyStateChanged();
        }

        public void CollectMelodyShard()
        {
            collectedMelodyShards++;
            NotifyStateChanged();
        }

        public void CollectNote(NoteId note, SeasonType noteSeason)
        {
            int idx = (int)note;
            if (idx < 0 || idx >= collectedNotes.Length || collectedNotes[idx]) return;

            collectedNotes[idx] = true;

            if (SeasonalMusicManager.Instance != null)
            {
                SeasonalMusicManager.Instance.PlayNoteChime(note);
                SeasonalMusicManager.Instance.UnlockNoteLayer(note);
            }

            // Burst muted season into full color & life!
            SeasonAtmosphereManager.Instance?.AwakenSeason(noteSeason);

            if (player != null)
            {
                GameFeelManager.Instance?.SpawnParticleBurst(player.transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.25f), 22, 6.4f, 0.28f);
                GameFeelManager.Instance?.SpawnFloatingText(player.transform.position + Vector3.up * 2.1f, $"{noteSeason} Awakened!", new Color(1f, 0.88f, 0.3f), 28);
            }

            int total = CollectedNoteCount;
            ShowToast($"{noteSeason} Awakened! Recovered Note {note} ({total}/4 Sacred Notes)", 3.8f);

            if (total >= 4 && templeGate != null)
            {
                templeGate.OpenGate();
                if (SeasonalMusicManager.Instance != null)
                    SeasonalMusicManager.Instance.PlayGateOpen();
                ShowToast("All 4 Seasons Awakened! The Sanctum Gate is unsealed!", 4.5f);
            }

            NotifyStateChanged();
        }

        public void SetCurrentZone(string zoneId, string displayName, SeasonType season)
        {
            CurrentZoneId = zoneId;
            CurrentZoneDisplay = displayName;
            CurrentSeason = season;
            NotifyStateChanged();
        }

        public void HandleBossDefeated()
        {
            if (IsBossDefeated) return;
            IsBossDefeated = true;

            if (resonanceAltar != null)
                resonanceAltar.ActivateAltar();

            ShowToast("Guardian of Silence defeated! Play Do -> Mi -> Sol -> Si at the Resonance Altar!", 5.0f);
            NotifyStateChanged();
        }

        public void TriggerVictory()
        {
            if (IsVictory) return;
            IsVictory = true;

            if (SeasonAtmosphereManager.Instance != null)
                SeasonAtmosphereManager.Instance.SetSeason(SeasonType.Restored);

            if (SeasonalMusicManager.Instance != null)
            {
                SeasonalMusicManager.Instance.SetSeason(SeasonType.Restored);
                SeasonalMusicManager.Instance.PlayVictoryFinale();
            }

            ShowToast("FOUR SEASONS HARMONY RESTORED!", 6.0f);
            NotifyStateChanged();
        }

        public void ResetRun()
        {
            Time.timeScale = 1f;
            if (SeasonalMusicManager.Instance != null)
                SeasonalMusicManager.Instance.ResetMusicState();

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ShowToast(string msg, float duration = 3.0f) => OnToastMessage?.Invoke(msg, duration);
        public void SetPrompt(string prompt) => OnPromptChanged?.Invoke(prompt);
        public void NotifyStateChanged() => OnStateChanged?.Invoke();

        public static string FormatAbilityName(AbilityType ability)
        {
            switch (ability)
            {
                case AbilityType.SpiritSlash: return "Spirit Slash [LMB]";
                case AbilityType.WindDash: return "Wind Dash [Shift]";
                case AbilityType.SpiritArc: return "Spirit Arc [RMB]";
                case AbilityType.ChordSmash: return "Chord Smash [Q]";
                default: return ability.ToString();
            }
        }
    }
}
