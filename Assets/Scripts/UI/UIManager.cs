using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MatchstickAndInk
{
    /// <summary>
    /// Controls the HUD: 3 watercolor hearts, active spirit portraits (clickable to switch),
    /// live Resonant Tether energy bar, Light Spark counter, Pause Menu (Esc) with audio controls,
    /// Quick Restart (R), level completion banner, Level 10 Finale screen, and mobile controls.
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private TetherController tetherController;

        [Header("Shared Hearts (3 Full = 6 Half-Hearts)")]
        [SerializeField] private Image[] heartImages;
        [SerializeField] private Sprite fullHeartSprite;
        [SerializeField] private Sprite halfHeartSprite;
        [SerializeField] private Sprite emptyHeartSprite;

        [Header("Character Portraits")]
        [SerializeField] private Image lumaPortraitImage;
        [SerializeField] private Image noxPortraitImage;
        [SerializeField] private Button lumaPortraitButton;
        [SerializeField] private Button noxPortraitButton;
        [SerializeField] private float activePortraitScale = 1.14f;
        [SerializeField] private float inactivePortraitScale = 0.88f;
        [SerializeField] private Color activePortraitTint = Color.white;
        [SerializeField] private Color inactivePortraitTint = new Color(0.68f, 0.72f, 0.82f, 0.82f);

        [Header("Ability Energy Bar")]
        [SerializeField] private Image tetherFillImage;
        [SerializeField] private Color energyFullColor = new Color(0.40f, 0.88f, 1.0f, 1f);
        [SerializeField] private Color energyMidColor = new Color(0.24f, 0.58f, 0.98f, 1f);
        [SerializeField] private Color energyLowColor = new Color(0.98f, 0.72f, 0.36f, 1f);

        [Header("Mobile Touch Controls")]
        [SerializeField] private GameObject mobileControlsRoot;
        [SerializeField] private bool showMobileControlsOnStart;
        [SerializeField] private Button toggleMobileButton;

        [Header("Level Complete & Progression")]
        [SerializeField] private GameObject levelCompleteBanner;
        [SerializeField] private TMP_Text statusHintText;
        [SerializeField] private TMP_Text levelTitleText;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private TMP_Text nextLevelButtonLabel;

        [Header("Light Sparks & Finale")]
        [SerializeField] private TMP_Text sparkCountText;
        [SerializeField] private RectTransform sparkBadgeTransform;
        [SerializeField] private TMP_Text levelCompleteStatsText;
        [SerializeField] private GameObject finalePanel;
        [SerializeField] private TMP_Text finaleStatsText;
        [SerializeField] private Button finaleMainMenuButton;
        [SerializeField] private Button finaleReplayButton;

        [Header("Pause Menu & Audio Settings")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button openPauseButton;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button restartLevelButton;
        [SerializeField] private Button pauseMainMenuButton;
        [SerializeField] private Slider musicVolumeSlider;
        [SerializeField] private Slider sfxVolumeSlider;
        [SerializeField] private TMP_Text musicVolumeValueText;
        [SerializeField] private TMP_Text sfxVolumeValueText;
        [SerializeField] private Button muteToggleButton;
        [SerializeField] private TMP_Text muteToggleLabel;

        [Header("Controls & Abilities Guide")]
        [SerializeField] private GameObject guidePanel;
        [SerializeField] private Button openGuideButton;
        [SerializeField] private Button closeGuideButton;
        [SerializeField] private bool showGuideOnStartIfDirectLevel1;

        private bool _mobileVisible;
        private bool _guideVisible;
        private bool _pauseVisible;
        private float _displayedEnergy = 1f;
        private float _targetEnergy = 1f;
        private int _lastDisplayedHalfHearts = -1;
        private int _lastDisplayedSparks = -1;
        private float _sparkPopScale = 1f;
        private float _energyEmptyFlashTimer;
        private RectTransform _tetherBarFrameRt;
        private Image _tetherBarFrameImg;
        private Vector2 _tetherBarBasePos;

        public bool IsPaused => _pauseVisible || _guideVisible;

        private void Awake()
        {
            _mobileVisible = showMobileControlsOnStart;
            if (mobileControlsRoot != null)
            {
                mobileControlsRoot.SetActive(_mobileVisible);
            }
            if (levelCompleteBanner != null)
            {
                levelCompleteBanner.SetActive(false);
            }
            if (finalePanel != null)
            {
                finalePanel.SetActive(false);
            }
            if (pausePanel != null)
            {
                pausePanel.SetActive(false);
            }
            if (guidePanel != null)
            {
                guidePanel.SetActive(false);
            }
            if (tetherFillImage != null)
            {
                tetherFillImage.fillAmount = 1f;
                tetherFillImage.color = energyFullColor;
                if (tetherFillImage.transform.parent is RectTransform parentRt)
                {
                    _tetherBarFrameRt = parentRt;
                    _tetherBarBasePos = parentRt.anchoredPosition;
                    _tetherBarFrameImg = parentRt.GetComponent<Image>();
                }
            }
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged += UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged += HandleAbilityEnergyChanged;
                GameManager.Instance.OnAbilityEnergyInsufficient += HandleAbilityEnergyInsufficient;
                GameManager.Instance.OnSparksChanged += HandleSparksChanged;
                GameManager.Instance.OnLevelCompleted += HandleLevelCompleted;
            }
            if (characterSwitcher != null)
            {
                characterSwitcher.OnActiveCharacterChanged += UpdatePortraits;
            }

            if (lumaPortraitButton != null)
                lumaPortraitButton.onClick.AddListener(OnClickLumaPortrait);
            if (noxPortraitButton != null)
                noxPortraitButton.onClick.AddListener(OnClickNoxPortrait);
            if (toggleMobileButton != null)
                toggleMobileButton.onClick.AddListener(ToggleMobileControls);
            if (nextLevelButton != null)
                nextLevelButton.onClick.AddListener(OnClickNextLevel);
            if (finaleMainMenuButton != null)
                finaleMainMenuButton.onClick.AddListener(OnClickFinaleMainMenu);
            if (finaleReplayButton != null)
                finaleReplayButton.onClick.AddListener(OnClickFinaleReplay);
            if (openGuideButton != null)
                openGuideButton.onClick.AddListener(ToggleGuide);
            if (closeGuideButton != null)
                closeGuideButton.onClick.AddListener(CloseGuide);

            if (openPauseButton != null)
                openPauseButton.onClick.AddListener(TogglePause);
            if (resumeButton != null)
                resumeButton.onClick.AddListener(ClosePause);
            if (restartLevelButton != null)
                restartLevelButton.onClick.AddListener(OnClickRestartLevel);
            if (pauseMainMenuButton != null)
                pauseMainMenuButton.onClick.AddListener(OnClickPauseMainMenu);
            if (muteToggleButton != null)
                muteToggleButton.onClick.AddListener(OnClickToggleMute);
            if (musicVolumeSlider != null)
                musicVolumeSlider.onValueChanged.AddListener(HandleMusicSliderChanged);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.onValueChanged.AddListener(HandleSfxSliderChanged);
        }

        private void OnDisable()
        {
            if (_guideVisible || _pauseVisible)
            {
                _guideVisible = false;
                _pauseVisible = false;
                if (guidePanel != null) guidePanel.SetActive(false);
                if (pausePanel != null) pausePanel.SetActive(false);
                SyncTimeScale();
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged -= UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged -= HandleAbilityEnergyChanged;
                GameManager.Instance.OnAbilityEnergyInsufficient -= HandleAbilityEnergyInsufficient;
                GameManager.Instance.OnSparksChanged -= HandleSparksChanged;
                GameManager.Instance.OnLevelCompleted -= HandleLevelCompleted;
            }
            if (characterSwitcher != null)
            {
                characterSwitcher.OnActiveCharacterChanged -= UpdatePortraits;
            }

            if (lumaPortraitButton != null)
                lumaPortraitButton.onClick.RemoveListener(OnClickLumaPortrait);
            if (noxPortraitButton != null)
                noxPortraitButton.onClick.RemoveListener(OnClickNoxPortrait);
            if (toggleMobileButton != null)
                toggleMobileButton.onClick.RemoveListener(ToggleMobileControls);
            if (nextLevelButton != null)
                nextLevelButton.onClick.RemoveListener(OnClickNextLevel);
            if (finaleMainMenuButton != null)
                finaleMainMenuButton.onClick.RemoveListener(OnClickFinaleMainMenu);
            if (finaleReplayButton != null)
                finaleReplayButton.onClick.RemoveListener(OnClickFinaleReplay);
            if (openGuideButton != null)
                openGuideButton.onClick.RemoveListener(ToggleGuide);
            if (closeGuideButton != null)
                closeGuideButton.onClick.RemoveListener(CloseGuide);

            if (openPauseButton != null)
                openPauseButton.onClick.RemoveListener(TogglePause);
            if (resumeButton != null)
                resumeButton.onClick.RemoveListener(ClosePause);
            if (restartLevelButton != null)
                restartLevelButton.onClick.RemoveListener(OnClickRestartLevel);
            if (pauseMainMenuButton != null)
                pauseMainMenuButton.onClick.RemoveListener(OnClickPauseMainMenu);
            if (muteToggleButton != null)
                muteToggleButton.onClick.RemoveListener(OnClickToggleMute);
            if (musicVolumeSlider != null)
                musicVolumeSlider.onValueChanged.RemoveListener(HandleMusicSliderChanged);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.onValueChanged.RemoveListener(HandleSfxSliderChanged);
        }

        private void OnDestroy()
        {
            if (_guideVisible || _pauseVisible)
            {
                _guideVisible = false;
                _pauseVisible = false;
                SyncTimeScale();
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged -= UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged -= HandleAbilityEnergyChanged;
                GameManager.Instance.OnAbilityEnergyInsufficient -= HandleAbilityEnergyInsufficient;
                GameManager.Instance.OnSparksChanged -= HandleSparksChanged;
                GameManager.Instance.OnLevelCompleted -= HandleLevelCompleted;

                GameManager.Instance.OnHealthChanged += UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged += HandleAbilityEnergyChanged;
                GameManager.Instance.OnAbilityEnergyInsufficient += HandleAbilityEnergyInsufficient;
                GameManager.Instance.OnSparksChanged += HandleSparksChanged;
                GameManager.Instance.OnLevelCompleted += HandleLevelCompleted;

                UpdateHearts(GameManager.Instance.CurrentHalfHearts, GameManager.Instance.MaxHalfHearts);
                HandleSparksChanged(GameManager.Instance.SparksCollectedThisLevel, GameManager.Instance.TotalSparksInLevel);
                _targetEnergy = GameManager.Instance.NormalizedAbilityEnergy;
                _displayedEnergy = _targetEnergy;

                if (levelTitleText != null)
                {
                    levelTitleText.text = $"BÖLÜM {GameManager.Instance.LevelNumber}/{GameManager.Instance.TotalLevels}  —  {GameManager.Instance.LevelDisplayName}";
                }
            }
            if (characterSwitcher != null && characterSwitcher.ActiveCharacter != null)
            {
                UpdatePortraits(characterSwitcher.ActiveCharacter);
            }

            SyncAudioUiFromPlayer();

            if (showGuideOnStartIfDirectLevel1 && !MainMenuController.HasSeenMainMenu && guidePanel != null)
            {
                SetGuideVisible(true);
            }
        }

        private void Update()
        {
            HandleHotkeys();

            if (GameManager.Instance != null && _lastDisplayedHalfHearts != GameManager.Instance.CurrentHalfHearts)
            {
                UpdateHearts(GameManager.Instance.CurrentHalfHearts, GameManager.Instance.MaxHalfHearts);
            }

            if (tetherFillImage != null)
            {
                _displayedEnergy = Mathf.MoveTowards(_displayedEnergy, _targetEnergy, 2.2f * Time.deltaTime);
                tetherFillImage.fillAmount = Mathf.Clamp01(_displayedEnergy);
                Color baseColor = _displayedEnergy >= 0.5f
                    ? Color.Lerp(energyMidColor, energyFullColor, (_displayedEnergy - 0.5f) * 2f)
                    : Color.Lerp(energyLowColor, energyMidColor, _displayedEnergy * 2f);

                if (_energyEmptyFlashTimer > 0f)
                {
                    _energyEmptyFlashTimer = Mathf.Max(0f, _energyEmptyFlashTimer - Time.unscaledDeltaTime);
                    float norm = _energyEmptyFlashTimer / 0.38f;
                    Color warnRed = new Color(1.0f, 0.28f, 0.28f, 1f);
                    tetherFillImage.color = Color.Lerp(baseColor, warnRed, Mathf.Clamp01(norm * 1.15f));
                    if (_tetherBarFrameImg != null)
                    {
                        _tetherBarFrameImg.color = Color.Lerp(Color.white, new Color(1.0f, 0.52f, 0.48f, 1f), norm);
                    }
                    if (_tetherBarFrameRt != null)
                    {
                        float shakeX = Mathf.Sin(_energyEmptyFlashTimer * 55f) * 7f * norm;
                        _tetherBarFrameRt.anchoredPosition = _tetherBarBasePos + new Vector2(shakeX, 0f);
                    }
                    if (_energyEmptyFlashTimer <= 0f)
                    {
                        if (_tetherBarFrameImg != null) _tetherBarFrameImg.color = Color.white;
                        if (_tetherBarFrameRt != null) _tetherBarFrameRt.anchoredPosition = _tetherBarBasePos;
                    }
                }
                else
                {
                    tetherFillImage.color = baseColor;
                }
            }

            if (sparkBadgeTransform != null && _sparkPopScale > 1.001f)
            {
                _sparkPopScale = Mathf.Lerp(_sparkPopScale, 1f, 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime));
                sparkBadgeTransform.localScale = Vector3.one * _sparkPopScale;
            }
        }

        private void HandleAbilityEnergyChanged(float current, float max)
        {
            _targetEnergy = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
        }

        private void HandleAbilityEnergyInsufficient()
        {
            _energyEmptyFlashTimer = 0.38f;
        }

        private void HandleSparksChanged(int collected, int total)
        {
            if (sparkCountText != null)
            {
                sparkCountText.text = $"{collected} / {total}";
            }

            if (collected > _lastDisplayedSparks && _lastDisplayedSparks >= 0 && sparkBadgeTransform != null)
            {
                _sparkPopScale = 1.28f;
                sparkBadgeTransform.localScale = Vector3.one * _sparkPopScale;
            }
            _lastDisplayedSparks = collected;
        }

        private void UpdateHearts(int currentHalfHearts, int maxHalfHearts)
        {
            _lastDisplayedHalfHearts = currentHalfHearts;
            if (heartImages == null) return;

            for (int i = 0; i < heartImages.Length; i++)
            {
                if (heartImages[i] == null) continue;

                int heartHalfThreshold = (i + 1) * 2;
                if (currentHalfHearts >= heartHalfThreshold)
                {
                    heartImages[i].sprite = fullHeartSprite;
                }
                else if (currentHalfHearts == heartHalfThreshold - 1)
                {
                    heartImages[i].sprite = halfHeartSprite;
                }
                else
                {
                    heartImages[i].sprite = emptyHeartSprite;
                }
            }
        }

        private void UpdatePortraits(CharacterBase active)
        {
            bool lumaActive = active != null && active.GetCharacterType() == CharacterType.Luma;

            if (lumaPortraitImage != null)
            {
                lumaPortraitImage.rectTransform.localScale = Vector3.one * (lumaActive ? activePortraitScale : inactivePortraitScale);
                lumaPortraitImage.color = lumaActive ? activePortraitTint : inactivePortraitTint;
            }
            if (noxPortraitImage != null)
            {
                noxPortraitImage.rectTransform.localScale = Vector3.one * (!lumaActive ? activePortraitScale : inactivePortraitScale);
                noxPortraitImage.color = !lumaActive ? activePortraitTint : inactivePortraitTint;
            }

            if (statusHintText != null && (GameManager.Instance == null || !GameManager.Instance.IsLevelCompleted))
            {
                statusHintText.text = lumaActive
                    ? "Aktif: LUMA (Nox süzülüyor)  |  [E] Bloom  |  [Space] Zıpla/Süzül  |  [Tab] Nox  |  [Esc] Menü"
                    : "Aktif: NOX (Luma süzülüyor)  |  [E] Ignite |  [Shift] Slide/Dash   |  [Tab] Luma  |  [Esc] Menü";
            }
        }

        private void HandleLevelCompleted()
        {
            SetPauseVisible(false);
            SetGuideVisible(false);
            _targetEnergy = 1f;
            if (GameManager.Instance == null) return;

            int sparks = GameManager.Instance.SparksCollectedThisLevel;
            int totalSparks = GameManager.Instance.TotalSparksInLevel;
            string elapsedStr = ProgressManager.FormatTime(GameManager.Instance.LevelElapsedTime);

            if (!GameManager.Instance.HasNextLevel && finalePanel != null)
            {
                if (levelCompleteBanner != null) levelCompleteBanner.SetActive(false);
                finalePanel.SetActive(true);

                if (finaleStatsText != null)
                {
                    int totalLevels = GameManager.Instance.TotalLevels;
                    int allSparks = ProgressManager.GetTotalSparksCollected(totalLevels);
                    int maxAllSparks = totalLevels * 3;
                    int completedCount = ProgressManager.GetTotalCompletedLevels(totalLevels);
                    string totalTimeStr = ProgressManager.FormatTime(ProgressManager.GetTotalBestTime(totalLevels));

                    finaleStatsText.text =
                        $"Bölüm 10 Kıvılcımları: {sparks} / {totalSparks}   |   Süre: {elapsedStr}\n" +
                        $"Toplam Kıvılcım: {allSparks} / {maxAllSparks}   |   Tamamlanan Bölüm: {completedCount} / {totalLevels}\n" +
                        $"Toplam En İyi Süre: {totalTimeStr}";
                }
            }
            else
            {
                if (levelCompleteBanner != null)
                {
                    levelCompleteBanner.SetActive(true);
                }
                if (levelCompleteStatsText != null)
                {
                    levelCompleteStatsText.text = $"Kıvılcımlar: {sparks} / {totalSparks}   |   Süre: {elapsedStr}";
                }
                if (nextLevelButtonLabel != null)
                {
                    nextLevelButtonLabel.text = GameManager.Instance.HasNextLevel
                        ? "Sonraki Bölüm ->"
                        : "Baştan Oyna";
                }
            }

            if (statusHintText != null)
            {
                statusHintText.text = GameManager.Instance.HasNextLevel
                    ? "Bölüm Tamamlandı! Ok işaretinden geç veya Sonraki Bölüm'e tıkla."
                    : "Tebrikler! Tüm Bölümler Tamamlandı!";
            }
        }

        private void OnClickNextLevel()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadNextLevel();
            }
        }

        private void OnClickFinaleMainMenu()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadMainMenu();
            }
        }

        private void OnClickFinaleReplay()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartFromLevel1();
            }
        }

        private void OnClickRestartLevel()
        {
            _pauseVisible = false;
            _guideVisible = false;
            SyncTimeScale();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.RestartCurrentLevel();
            }
        }

        private void OnClickPauseMainMenu()
        {
            _pauseVisible = false;
            _guideVisible = false;
            SyncTimeScale();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadMainMenu();
            }
        }

        private void OnClickLumaPortrait()
        {
            if (characterSwitcher != null)
                characterSwitcher.SelectCharacter(CharacterType.Luma);
        }

        private void OnClickNoxPortrait()
        {
            if (characterSwitcher != null)
                characterSwitcher.SelectCharacter(CharacterType.Nox);
        }

        public void ToggleMobileControls()
        {
            _mobileVisible = !_mobileVisible;
            if (mobileControlsRoot != null)
            {
                mobileControlsRoot.SetActive(_mobileVisible);
            }
        }

        public void ToggleGuide()
        {
            SetGuideVisible(!_guideVisible);
        }

        public void CloseGuide()
        {
            SetGuideVisible(false);
        }

        public void TogglePause()
        {
            if (pausePanel == null) return;
            SetPauseVisible(!_pauseVisible);
        }

        public void OpenPause()
        {
            SetPauseVisible(true);
        }

        public void ClosePause()
        {
            SetPauseVisible(false);
        }

        private void SetGuideVisible(bool visible)
        {
            if (visible && _pauseVisible)
            {
                _pauseVisible = false;
                if (pausePanel != null) pausePanel.SetActive(false);
            }
            _guideVisible = visible;
            if (guidePanel != null)
            {
                guidePanel.SetActive(visible);
            }
            SyncTimeScale();
        }

        private void SetPauseVisible(bool visible)
        {
            if (visible && _guideVisible)
            {
                _guideVisible = false;
                if (guidePanel != null) guidePanel.SetActive(false);
            }
            _pauseVisible = visible;
            if (pausePanel != null)
            {
                pausePanel.SetActive(visible);
            }
            if (visible)
            {
                SyncAudioUiFromPlayer();
            }
            SyncTimeScale();
        }

        private void SyncTimeScale()
        {
            Time.timeScale = (_guideVisible || _pauseVisible) ? 0f : 1f;
        }

        private void SyncAudioUiFromPlayer()
        {
            float musicVol = BackgroundMusicPlayer.Instance != null
                ? BackgroundMusicPlayer.Instance.Volume
                : BackgroundMusicPlayer.SavedMusicVolume;
            float sfxVol = BackgroundMusicPlayer.Instance != null
                ? BackgroundMusicPlayer.Instance.SfxVolume
                : BackgroundMusicPlayer.SavedSfxVolume;
            bool muted = BackgroundMusicPlayer.Instance != null
                ? BackgroundMusicPlayer.Instance.IsMuted
                : BackgroundMusicPlayer.SavedMuted;

            if (musicVolumeSlider != null)
                musicVolumeSlider.SetValueWithoutNotify(musicVol);
            if (sfxVolumeSlider != null)
                sfxVolumeSlider.SetValueWithoutNotify(sfxVol);

            if (musicVolumeValueText != null)
                musicVolumeValueText.text = $"%{Mathf.RoundToInt(musicVol * 100f)}";
            if (sfxVolumeValueText != null)
                sfxVolumeValueText.text = $"%{Mathf.RoundToInt(sfxVol * 100f)}";
            if (muteToggleLabel != null)
                muteToggleLabel.text = muted ? "SES: KAPALI" : "SES: AÇIK";
        }

        private void HandleMusicSliderChanged(float val)
        {
            float clamped = Mathf.Clamp01(val);
            if (BackgroundMusicPlayer.Instance != null)
            {
                BackgroundMusicPlayer.Instance.SetVolume(clamped);
            }
            else
            {
                PlayerPrefs.SetFloat("MI_MusicVolume", clamped);
                PlayerPrefs.Save();
            }

            if (musicVolumeValueText != null)
                musicVolumeValueText.text = $"%{Mathf.RoundToInt(clamped * 100f)}";
        }

        private void HandleSfxSliderChanged(float val)
        {
            float clamped = Mathf.Clamp01(val);
            if (BackgroundMusicPlayer.Instance != null)
            {
                BackgroundMusicPlayer.Instance.SetSfxVolume(clamped);
            }
            else
            {
                PlayerPrefs.SetFloat("MI_SfxVolume", clamped);
                PlayerPrefs.Save();
            }

            if (sfxVolumeValueText != null)
                sfxVolumeValueText.text = $"%{Mathf.RoundToInt(clamped * 100f)}";
        }

        private void OnClickToggleMute()
        {
            bool nextMuted;
            if (BackgroundMusicPlayer.Instance != null)
            {
                nextMuted = !BackgroundMusicPlayer.Instance.IsMuted;
                BackgroundMusicPlayer.Instance.SetMuted(nextMuted);
            }
            else
            {
                nextMuted = !BackgroundMusicPlayer.SavedMuted;
                PlayerPrefs.SetInt("MI_AudioMuted", nextMuted ? 1 : 0);
                PlayerPrefs.Save();
            }

            SyncAudioUiFromPlayer();
        }

        private void HandleHotkeys()
        {
            bool hPressed = false;
            bool escPressed = false;
            bool enterPressed = false;
            bool rPressed = false;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.hKey.wasPressedThisFrame) hPressed = true;
                if (kb.escapeKey.wasPressedThisFrame) escPressed = true;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) enterPressed = true;
                if (kb.rKey.wasPressedThisFrame) rPressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.H)) hPressed = true;
            if (Input.GetKeyDown(KeyCode.Escape)) escPressed = true;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) enterPressed = true;
            if (Input.GetKeyDown(KeyCode.R)) rPressed = true;
#endif
            bool levelCompleted = GameManager.Instance != null && GameManager.Instance.IsLevelCompleted;

            if (hPressed && guidePanel != null)
            {
                ToggleGuide();
            }
            else if (escPressed)
            {
                if (_guideVisible)
                {
                    CloseGuide();
                }
                else if (!levelCompleted && pausePanel != null)
                {
                    TogglePause();
                }
            }
            else if (_guideVisible && enterPressed)
            {
                CloseGuide();
            }
            else if (rPressed && !levelCompleted && !_guideVisible)
            {
                OnClickRestartLevel();
            }
        }
    }
}
