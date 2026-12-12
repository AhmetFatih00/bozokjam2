using UnityEngine;
using UnityEngine.UI;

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

        [Header("Tether Tension Bar")]
        [SerializeField] private Image tetherFillImage;
        [SerializeField] private Color tetherRelaxedColor = new Color(0.56f, 0.90f, 0.96f, 1f);
        [SerializeField] private Color tetherStrainedColor = new Color(0.98f, 0.76f, 0.40f, 1f);

        [Header("Mobile Touch Controls")]
        [SerializeField] private GameObject mobileControlsRoot;
        [SerializeField] private bool showMobileControlsOnStart;
        [SerializeField] private Button toggleMobileButton;

        [Header("Level Complete Banner")]
        [SerializeField] private GameObject levelCompleteBanner;
        [SerializeField] private Text statusHintText;

        private bool _mobileVisible;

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
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged += UpdateHearts;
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
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnHealthChanged -= UpdateHearts;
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
        }

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                UpdateHearts(GameManager.Instance.CurrentHalfHearts, GameManager.Instance.MaxHalfHearts);
            }
            if (characterSwitcher != null && characterSwitcher.ActiveCharacter != null)
            {
                UpdatePortraits(characterSwitcher.ActiveCharacter);
            }
        }

        private void Update()
        {
            if (tetherController != null && tetherFillImage != null)
            {
                float tension = tetherController.NormalizedTension;
                tetherFillImage.fillAmount = Mathf.Clamp01(tension);
                tetherFillImage.color = Color.Lerp(tetherRelaxedColor, tetherStrainedColor, Mathf.InverseLerp(0.65f, 1f, tension));
            }
        }

        private void UpdateHearts(int currentHalfHearts, int maxHalfHearts)
        {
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
                    ? "Aktif: LUMA  |  [E] Bloom  |  [Space Hold] Suzul  |  [Tab] Nox"
                    : "Aktif: NOX   |  [E] Ignite |  [Shift] Slide/Dash   |  [Tab] Luma";
            }
        }

        private void HandleLevelCompleted()
        {
            if (levelCompleteBanner != null)
            {
                levelCompleteBanner.SetActive(true);
            }
            if (statusHintText != null)
            {
                statusHintText.text = "Seviye Tamamlandi! Isik ve Murekkep uyum icinde.";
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
    }
}
