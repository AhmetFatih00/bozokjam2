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
    /// live Resonant Tether tension bar, level completion banner, and toggleable mobile controls.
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

        [Header("Controls & Abilities Guide")]
        [SerializeField] private GameObject guidePanel;
        [SerializeField] private Button openGuideButton;
        [SerializeField] private Button closeGuideButton;
        [SerializeField] private bool showGuideOnStartIfDirectLevel1;

        private bool _mobileVisible;
        private bool _guideVisible;
        private float _displayedEnergy = 1f;
        private float _targetEnergy = 1f;
        private int _lastDisplayedHalfHearts = -1;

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
            if (guidePanel != null)
            {
                guidePanel.SetActive(false);
            }
            if (tetherFillImage != null)
            {
                tetherFillImage.fillAmount = 1f;
                tetherFillImage.color = energyFullColor;
            }
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged += UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged += HandleAbilityEnergyChanged;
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
            if (openGuideButton != null)
                openGuideButton.onClick.AddListener(ToggleGuide);
            if (closeGuideButton != null)
                closeGuideButton.onClick.AddListener(CloseGuide);
        }

        private void OnDisable()
        {
            if (_guideVisible)
            {
                SetGuideVisible(false);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged -= UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged -= HandleAbilityEnergyChanged;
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
            if (openGuideButton != null)
                openGuideButton.onClick.RemoveListener(ToggleGuide);
            if (closeGuideButton != null)
                closeGuideButton.onClick.RemoveListener(CloseGuide);
        }

        private void OnDestroy()
        {
            if (_guideVisible)
            {
                SetGuideVisible(false);
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged -= UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged -= HandleAbilityEnergyChanged;
                GameManager.Instance.OnLevelCompleted -= HandleLevelCompleted;

                GameManager.Instance.OnHealthChanged += UpdateHearts;
                GameManager.Instance.OnAbilityEnergyChanged += HandleAbilityEnergyChanged;
                GameManager.Instance.OnLevelCompleted += HandleLevelCompleted;

                UpdateHearts(GameManager.Instance.CurrentHalfHearts, GameManager.Instance.MaxHalfHearts);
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

            if (showGuideOnStartIfDirectLevel1 && !MainMenuController.HasSeenMainMenu && guidePanel != null)
            {
                SetGuideVisible(true);
            }
        }

        private void Update()
        {
            HandleGuideHotkeys();

            if (GameManager.Instance != null && _lastDisplayedHalfHearts != GameManager.Instance.CurrentHalfHearts)
            {
                UpdateHearts(GameManager.Instance.CurrentHalfHearts, GameManager.Instance.MaxHalfHearts);
            }

            if (tetherFillImage != null)
            {
                _displayedEnergy = Mathf.MoveTowards(_displayedEnergy, _targetEnergy, 2.2f * Time.deltaTime);
                tetherFillImage.fillAmount = Mathf.Clamp01(_displayedEnergy);
                tetherFillImage.color = _displayedEnergy >= 0.5f
                    ? Color.Lerp(energyMidColor, energyFullColor, (_displayedEnergy - 0.5f) * 2f)
                    : Color.Lerp(energyLowColor, energyMidColor, _displayedEnergy * 2f);
            }
        }

        private void HandleAbilityEnergyChanged(float current, float max)
        {
            _targetEnergy = max > 0.01f ? Mathf.Clamp01(current / max) : 0f;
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
                    ? "Aktif: LUMA (Nox arkanda süzülüyor)  |  [E] Bloom  |  [Space] Zıpla/Süzül  |  [Tab] Nox"
                    : "Aktif: NOX (Luma arkanda süzülüyor)  |  [E] Ignite |  [Shift] Slide/Dash   |  [Tab] Luma";
            }
        }

        private void HandleLevelCompleted()
        {
            _targetEnergy = 1f;
            if (levelCompleteBanner != null)
            {
                levelCompleteBanner.SetActive(true);
            }
            if (nextLevelButtonLabel != null && GameManager.Instance != null)
            {
                nextLevelButtonLabel.text = GameManager.Instance.HasNextLevel
                    ? "Sonraki Bölüm ->"
                    : "Baştan Oyna";
            }
            if (statusHintText != null)
            {
                statusHintText.text = GameManager.Instance != null && GameManager.Instance.HasNextLevel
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

        private void SetGuideVisible(bool visible)
        {
            _guideVisible = visible;
            if (guidePanel != null)
            {
                guidePanel.SetActive(visible);
            }
            Time.timeScale = visible ? 0f : 1f;
        }

        private void HandleGuideHotkeys()
        {
            if (guidePanel == null) return;

            bool hPressed = false;
            bool closePressed = false;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.hKey.wasPressedThisFrame) hPressed = true;
                if (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
                    closePressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.H)) hPressed = true;
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                closePressed = true;
#endif
            if (hPressed)
            {
                ToggleGuide();
            }
            else if (_guideVisible && closePressed)
            {
                CloseGuide();
            }
        }
    }
}
