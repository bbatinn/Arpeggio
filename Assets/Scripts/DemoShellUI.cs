using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Arpeggio
{
    /// <summary>
    /// Manages the polished Demo Shell: Title Screen, Controls Overlay, Pause Menu [Esc],
    /// Audio Mute Toggle, and Victory Summary with elapsed clear time.
    /// </summary>
    public class DemoShellUI : MonoBehaviour
    {
        [Header("Shell Panels (Auto-wired by Scene Builder)")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Text victorySummaryText;
        [SerializeField] private Text[] muteButtonTexts;

        private bool _isPaused;
        private bool _inTitle = true;

        public void BindReferences(GameObject title, GameObject controls, GameObject pause, Text victoryTxt, Text[] muteLabels)
        {
            titlePanel = title;
            controlsPanel = controls;
            pausePanel = pause;
            victorySummaryText = victoryTxt;
            muteButtonTexts = muteLabels;
        }

        private void Start()
        {
            _inTitle = true;
            _isPaused = false;
            if (titlePanel != null) titlePanel.SetActive(true);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.SetGameplayActive(false);
                GameManager.Instance.OnStateChanged += RefreshVictoryText;
            }
            UpdateMuteLabels();
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= RefreshVictoryText;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (_inTitle && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            {
                OnPlayDemoClicked();
                return;
            }

            if (!_inTitle && kb.escapeKey.wasPressedThisFrame)
            {
                if (controlsPanel != null && controlsPanel.activeSelf)
                {
                    controlsPanel.SetActive(false);
                    return;
                }
                if (GameManager.Instance != null && !GameManager.Instance.IsVictory)
                {
                    TogglePause();
                }
            }
        }

        public void OnPlayDemoClicked()
        {
            _inTitle = false;
            _isPaused = false;
            if (titlePanel != null) titlePanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);

            Time.timeScale = 1f;
            GameManager.Instance?.StartDemo();
        }

        public void ToggleControlsPanel()
        {
            if (controlsPanel != null)
                controlsPanel.SetActive(!controlsPanel.activeSelf);
        }

        public void TogglePause()
        {
            _isPaused = !_isPaused;
            if (pausePanel != null) pausePanel.SetActive(_isPaused);
            Time.timeScale = _isPaused ? 0f : 1f;
            GameManager.Instance?.SetGameplayActive(!_isPaused);
        }

        public void OnResumeClicked()
        {
            if (_isPaused) TogglePause();
        }

        public void OnRestartClicked()
        {
            Time.timeScale = 1f;
            GameManager.Instance?.ResetRun();
        }

        public void OnToggleMuteClicked()
        {
            if (SeasonalMusicManager.Instance != null)
                SeasonalMusicManager.Instance.ToggleMute();
            UpdateMuteLabels();
        }

        private void UpdateMuteLabels()
        {
            bool muted = SeasonalMusicManager.Instance != null && SeasonalMusicManager.Instance.IsMuted;
            string label = muted ? "Sound: OFF" : "Sound: ON";
            if (muteButtonTexts == null) return;
            for (int i = 0; i < muteButtonTexts.Length; i++)
            {
                if (muteButtonTexts[i] != null) muteButtonTexts[i].text = label;
            }
        }

        private void RefreshVictoryText()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsVictory || victorySummaryText == null) return;

            int secs = Mathf.RoundToInt(gm.RunElapsedSeconds);
            int min = secs / 60;
            int rem = secs % 60;
            victorySummaryText.text =
                $"HARMONY RESTORED!\nVivaldi's Four Seasons resound across the Sanctuary.\n\n" +
                $"Clear Time: {min:00}:{rem:00}  |  Sacred Notes: 4/4\nPress [R] or Restart to Play Again";
        }
    }
}
