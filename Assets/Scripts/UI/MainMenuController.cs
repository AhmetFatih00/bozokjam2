using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MatchstickAndInk
{
    /// <summary>
    /// Controls the hand-painted "LUMA VE NOX" main menu screen: Start Game, Level Select
    /// with persistent progress & Light Spark counts, Controls Guide modal, and Quit Game.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class MainMenuController : MonoBehaviour
    {
        public static bool HasSeenMainMenu { get; private set; }

        [Header("Primary Menu Buttons")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button levelSelectButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private string firstLevelSceneName = "Level1_Tutorial";

        [Header("Level Select Panel")]
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private Button closeLevelSelectButton;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private string[] levelSceneNames;
        [SerializeField] private TMP_Text progressSummaryText;
        [SerializeField] private TMP_Text[] levelStatusLabels;
        [SerializeField] private string[] levelDisplayNames;

        [Header("Controls Guide Panel")]
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private Button closeControlsButton;

        private readonly List<UnityAction> _levelButtonActions = new List<UnityAction>();

        private void Awake()
        {
            Time.timeScale = 1f;
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(false);
        }

        private void OnEnable()
        {
            if (startButton != null) startButton.onClick.AddListener(StartGame);
            if (levelSelectButton != null) levelSelectButton.onClick.AddListener(OpenLevelSelect);
            if (controlsButton != null) controlsButton.onClick.AddListener(OpenControls);
            if (quitButton != null) quitButton.onClick.AddListener(QuitGame);
            if (closeLevelSelectButton != null) closeLevelSelectButton.onClick.AddListener(CloseLevelSelect);
            if (closeControlsButton != null) closeControlsButton.onClick.AddListener(CloseControls);

            BindLevelButtons();
            RefreshLevelSelectProgress();
        }

        private void OnDisable()
        {
            if (startButton != null) startButton.onClick.RemoveListener(StartGame);
            if (levelSelectButton != null) levelSelectButton.onClick.RemoveListener(OpenLevelSelect);
            if (controlsButton != null) controlsButton.onClick.RemoveListener(OpenControls);
            if (quitButton != null) quitButton.onClick.RemoveListener(QuitGame);
            if (closeLevelSelectButton != null) closeLevelSelectButton.onClick.RemoveListener(CloseLevelSelect);
            if (closeControlsButton != null) closeControlsButton.onClick.RemoveListener(CloseControls);

            UnbindLevelButtons();
        }

        private void Update()
        {
            bool enterPressed = false;
            bool escapePressed = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    enterPressed = true;
                if (kb.escapeKey.wasPressedThisFrame)
                    escapePressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                enterPressed = true;
            if (Input.GetKeyDown(KeyCode.Escape))
                escapePressed = true;
#endif

            if (escapePressed)
            {
                if (controlsPanel != null && controlsPanel.activeSelf) CloseControls();
                if (levelSelectPanel != null && levelSelectPanel.activeSelf) CloseLevelSelect();
                return;
            }

            bool anySubPanelOpen = (controlsPanel != null && controlsPanel.activeSelf) ||
                                   (levelSelectPanel != null && levelSelectPanel.activeSelf);

            if (enterPressed && !anySubPanelOpen)
            {
                StartGame();
            }
        }

        public void StartGame()
        {
            LoadLevel(firstLevelSceneName);
        }

        public void LoadLevel(string sceneName)
        {
            HasSeenMainMenu = true;
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneTransitionFader.LoadSceneWithFade(sceneName);
            }
            else if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneTransitionFader.LoadSceneWithFade(1);
            }
        }

        public void OpenLevelSelect()
        {
            if (controlsPanel != null) controlsPanel.SetActive(false);
            RefreshLevelSelectProgress();
            if (levelSelectPanel != null) levelSelectPanel.SetActive(true);
        }

        public void CloseLevelSelect()
        {
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
        }

        public void OpenControls()
        {
            if (levelSelectPanel != null) levelSelectPanel.SetActive(false);
            if (controlsPanel != null) controlsPanel.SetActive(true);
        }

        public void CloseControls()
        {
            if (controlsPanel != null) controlsPanel.SetActive(false);
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void RefreshLevelSelectProgress()
        {
            int count = levelButtons != null ? levelButtons.Length : 10;
            if (count <= 0) count = 10;

            int completed = ProgressManager.GetTotalCompletedLevels(count);
            int totalSparks = ProgressManager.GetTotalSparksCollected(count);

            if (progressSummaryText != null)
            {
                progressSummaryText.text = $"Tamamlanan: {completed} / {count}   |   Toplam Kıvılcım: {totalSparks} / {count * 3}";
            }

            if (levelStatusLabels == null) return;

            for (int i = 0; i < levelStatusLabels.Length; i++)
            {
                TMP_Text lbl = levelStatusLabels[i];
                if (lbl == null) continue;

                int levelNum = i + 1;
                bool isDone = ProgressManager.IsLevelCompleted(levelNum);
                int bestSparks = ProgressManager.GetBestSparks(levelNum);
                float bestTime = ProgressManager.GetBestTime(levelNum);

                if (isDone)
                {
                    string timePart = bestTime > 0f ? $"  |  {ProgressManager.FormatTime(bestTime)}" : "";
                    lbl.text = $"TAMAM  |  {bestSparks}/3 Kıvılcım{timePart}";
                    lbl.color = new Color(0.08f, 0.42f, 0.28f, 1f);
                }
                else
                {
                    lbl.text = $"AÇIK  |  {bestSparks}/3 Kıvılcım";
                    lbl.color = new Color(0.26f, 0.34f, 0.48f, 0.92f);
                }
            }
        }

        private void BindLevelButtons()
        {
            UnbindLevelButtons();
            if (levelButtons == null || levelSceneNames == null) return;

            int count = Mathf.Min(levelButtons.Length, levelSceneNames.Length);
            for (int i = 0; i < count; i++)
            {
                Button btn = levelButtons[i];
                string targetScene = levelSceneNames[i];
                if (btn == null || string.IsNullOrEmpty(targetScene)) continue;

                UnityAction action = () => LoadLevel(targetScene);
                btn.onClick.AddListener(action);
                _levelButtonActions.Add(action);
            }
        }

        private void UnbindLevelButtons()
        {
            if (levelButtons != null && _levelButtonActions.Count > 0)
            {
                int count = Mathf.Min(levelButtons.Length, _levelButtonActions.Count);
                for (int i = 0; i < count; i++)
                {
                    if (levelButtons[i] != null)
                        levelButtons[i].onClick.RemoveListener(_levelButtonActions[i]);
                }
            }
            _levelButtonActions.Clear();
        }
    }
}
