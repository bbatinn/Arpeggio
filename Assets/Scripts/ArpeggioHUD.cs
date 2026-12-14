using UnityEngine;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Ori-inspired bottom-center HUD (Life Cells left | 4 Ability Slots center | Energy Cells right),
    /// Top-Left Golden Musical Staff (Do, Mi, Sol, Si + current Season), Boss HP bar, and Victory banner.
    /// Built on uGUI (never OnGUI) and bound automatically by ArpeggioSceneBuilder.
    /// </summary>
    public class ArpeggioHUD : MonoBehaviour
    {
        [Header("Top-Left Musical Staff & Season")]
        [SerializeField] private Text zoneSeasonText;
        [SerializeField] private Text objectiveText;
        [SerializeField] private Text shardCountText;
        [SerializeField] private Image[] noteSlotIcons = new Image[4];
        [SerializeField] private Text[] noteSlotLabels = new Text[4];

        [Header("Bottom-Center Ori-Style Cells & Abilities")]
        [SerializeField] private Image[] lifeCells = new Image[5];
        [SerializeField] private Image[] energyCells = new Image[5];
        [SerializeField] private Image[] abilitySlots = new Image[4];
        [SerializeField] private Text[] abilityLabels = new Text[4];

        [Header("Boss Bar, Prompts & Victory")]
        [SerializeField] private GameObject bossPanel;
        [SerializeField] private Text bossNameText;
        [SerializeField] private Image bossHpFill;
        [SerializeField] private Text bossShieldText;
        [SerializeField] private Text promptText;
        [SerializeField] private Text toastText;
        [SerializeField] private GameObject victoryPanel;

        private static readonly Color LifeFullColor = new Color(0.28f, 0.92f, 0.48f);
        private static readonly Color EnergyFullColor = new Color(0.24f, 0.78f, 1.0f);
        private static readonly Color CellEmptyColor = new Color(0.14f, 0.16f, 0.22f, 0.85f);
        private static readonly Color GoldActiveColor = new Color(1.0f, 0.83f, 0.30f);
        private static readonly Color SlotUnlockedColor = new Color(0.20f, 0.38f, 0.56f, 0.95f);
        private static readonly Color SlotLockedColor = new Color(0.12f, 0.13f, 0.17f, 0.75f);

        private float _toastTimer;

        public void BindReferences(
            Text zoneTxt, Text objTxt, Text shardTxt, Image[] noteIcons, Text[] noteLabels,
            Image[] lifeImgs, Image[] energyImgs, Image[] skillImgs, Text[] skillTxts,
            GameObject bossObj, Text bossName, Image bossFill, Text bossShield,
            Text promptTxt, Text toastTxt, GameObject victoryObj)
        {
            zoneSeasonText = zoneTxt;
            objectiveText = objTxt;
            shardCountText = shardTxt;
            noteSlotIcons = noteIcons;
            noteSlotLabels = noteLabels;
            lifeCells = lifeImgs;
            energyCells = energyImgs;
            abilitySlots = skillImgs;
            abilityLabels = skillTxts;
            bossPanel = bossObj;
            bossNameText = bossName;
            bossHpFill = bossFill;
            bossShieldText = bossShield;
            promptText = promptTxt;
            toastText = toastTxt;
            victoryPanel = victoryObj;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += RefreshAll;
                GameManager.Instance.OnToastMessage += HandleToast;
                GameManager.Instance.OnPromptChanged += HandlePrompt;
            }
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= RefreshAll;
                GameManager.Instance.OnToastMessage -= HandleToast;
                GameManager.Instance.OnPromptChanged -= HandlePrompt;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= RefreshAll;
                GameManager.Instance.OnToastMessage -= HandleToast;
                GameManager.Instance.OnPromptChanged -= HandlePrompt;

                GameManager.Instance.OnStateChanged += RefreshAll;
                GameManager.Instance.OnToastMessage += HandleToast;
                GameManager.Instance.OnPromptChanged += HandlePrompt;
            }
            if (promptText != null) promptText.text = string.Empty;
            if (victoryPanel != null) victoryPanel.SetActive(false);
            RefreshAll();
        }

        private void Update()
        {
            if (_toastTimer > 0f)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0f && toastText != null)
                    toastText.text = string.Empty;
            }
        }

        private void HandleToast(string message, float duration)
        {
            if (toastText != null)
            {
                toastText.text = message;
                _toastTimer = duration;
            }
        }

        private void HandlePrompt(string prompt)
        {
            if (promptText != null) promptText.text = prompt;
        }

        public void RefreshAll()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;

            if (zoneSeasonText != null)
                zoneSeasonText.text = $"{gm.CurrentZoneDisplay}  ({gm.CollectedNoteCount}/4 Sacred Notes)";

            if (shardCountText != null)
                shardCountText.text = $"Melody Shards: {gm.CollectedShardCount}/{gm.TotalShardCount}";

            if (objectiveText != null)
                objectiveText.text = gm.GetCurrentObjectiveText();

            // Musical Staff Notes
            for (int i = 0; i < 4; i++)
            {
                bool has = gm.HasNote((NoteId)i);
                if (noteSlotIcons != null && i < noteSlotIcons.Length && noteSlotIcons[i] != null)
                    noteSlotIcons[i].color = has ? GoldActiveColor : CellEmptyColor;
                if (noteSlotLabels != null && i < noteSlotLabels.Length && noteSlotLabels[i] != null)
                    noteSlotLabels[i].color = has ? Color.white : new Color(0.65f, 0.65f, 0.7f, 0.7f);
            }

            // Life & Energy Cells
            var player = gm.Player != null ? gm.Player : FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                for (int i = 0; i < lifeCells.Length; i++)
                {
                    if (lifeCells[i] != null)
                        lifeCells[i].color = i < player.LifeCells ? LifeFullColor : CellEmptyColor;
                }
                for (int i = 0; i < energyCells.Length; i++)
                {
                    if (energyCells[i] != null)
                        energyCells[i].color = i < player.EnergyCells ? EnergyFullColor : CellEmptyColor;
                }
            }

            // Ability Slots
            for (int i = 0; i < 4; i++)
            {
                bool unlocked = gm.IsAbilityUnlocked((AbilityType)i);
                if (abilitySlots != null && i < abilitySlots.Length && abilitySlots[i] != null)
                    abilitySlots[i].color = unlocked ? SlotUnlockedColor : SlotLockedColor;
                if (abilityLabels != null && i < abilityLabels.Length && abilityLabels[i] != null)
                    abilityLabels[i].color = unlocked ? Color.white : new Color(0.55f, 0.55f, 0.6f, 0.65f);
            }

            // Boss Bar
            if (bossPanel != null)
            {
                var boss = gm.Boss;
                bool showBoss = boss != null && boss.IsActive && !boss.IsDead;
                bossPanel.SetActive(showBoss);
                if (showBoss)
                {
                    if (bossNameText != null) bossNameText.text = $"{boss.BossTitle} ({boss.CurrentHp}/{boss.MaxHp})";
                    if (bossHpFill != null) bossHpFill.fillAmount = (float)boss.CurrentHp / Mathf.Max(1, boss.MaxHp);
                    if (bossShieldText != null)
                        bossShieldText.text = boss.HasShield ? "SHIELDED — BREAK WITH CHORD SMASH [Q]" : string.Empty;
                }
            }

            // Victory Panel
            if (victoryPanel != null)
            {
                victoryPanel.SetActive(gm.IsVictory);
            }
        }
    }
}
