using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace MatchstickAndInk
{
    /// <summary>
    /// Controls the title / controls briefing screen (MainMenu.unity) before launching Level1_Tutorial.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class MainMenuController : MonoBehaviour
    {
        public static bool HasSeenMainMenu { get; private set; }

        [SerializeField] private Button startButton;
        [SerializeField] private string firstLevelSceneName = "Level1_Tutorial";

        private void Awake()
        {
            Time.timeScale = 1f;
        }

        private void OnEnable()
        {
            if (startButton != null)
            {
                startButton.onClick.AddListener(StartGame);
            }
        }

        private void OnDisable()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(StartGame);
            }
        }

        private void Update()
        {
            bool enterPressed = false;
#if ENABLE_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            {
                enterPressed = true;
            }
#else
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                enterPressed = true;
            }
#endif
            if (enterPressed)
            {
                StartGame();
            }
        }

        public void StartGame()
        {
            HasSeenMainMenu = true;
            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(firstLevelSceneName))
            {
                SceneManager.LoadScene(firstLevelSceneName);
            }
            else if (SceneManager.sceneCountInBuildSettings > 1)
            {
                SceneManager.LoadScene(1);
            }
        }
    }
}
