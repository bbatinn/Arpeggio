using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Arpeggio
{
    /// <summary>
    /// Central game state coordinator: tracks 4 Seasonal Notes (Do, Mi, Sol, Si), unlocked abilities,
    /// Temple Gate unsealing, Boss defeat, Victory state, and run resets (R).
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
        [SerializeField] private bool windDashUnlocked;
        [SerializeField] private bool spiritArcUnlocked;
        [SerializeField] private bool chordSmashUnlocked;

        public bool IsBossDefeated { get; private set; }
        public bool IsVictory { get; private set; }
        public string CurrentZoneId { get; private set; } = "CentralCourtyard";
        public string CurrentZoneDisplay { get; private set; } = "Central Courtyard";
        public SeasonType CurrentSeason { get; private set; } = SeasonType.Courtyard;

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
            ShowToast("Explore the Four Seasons, recover Do-Mi-Sol-Si, and restore Vivaldi's Harmony!", 4.5f);
            NotifyStateChanged();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame)
            {
                ResetRun();
            }
        }

        public void ConfigureSceneRefs(TempleGate gate, BossController bossCtrl, ResonanceAltar altar, PlayerController playerCtrl)
        {
            templeGate = gate;
            boss = bossCtrl;
            resonanceAltar = altar;
            player = playerCtrl;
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

            ShowToast($"Ability Unlocked: {FormatAbilityName(ability)}!", 3.2f);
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

            int total = CollectedNoteCount;
            ShowToast($"Recovered Note {note} ({noteSeason}) — {total}/4 Notes!", 3.4f);

            if (total >= 4 && templeGate != null)
            {
                templeGate.OpenGate();
                if (SeasonalMusicManager.Instance != null)
                    SeasonalMusicManager.Instance.PlayGateOpen();
                ShowToast("All 4 Seasonal Notes gathered! The North Temple Gate is unsealed!", 4.5f);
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

            ShowToast("FOUR SEASONS HARMONY RESTORED! Press [R] to play again.", 8.0f);
            NotifyStateChanged();
        }

        public void ResetRun()
        {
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
                case AbilityType.WindDash: return "Wind Dash [Space / Shift]";
                case AbilityType.SpiritArc: return "Spirit Arc [RMB]";
                case AbilityType.ChordSmash: return "Chord Smash [Q]";
                default: return ability.ToString();
            }
        }
    }
}
