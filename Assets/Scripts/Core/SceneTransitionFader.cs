using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MatchstickAndInk
{
    /// <summary>
    /// Smooth midnight-ink full-screen fade transition coordinator persisted across scene loads.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class SceneTransitionFader : MonoBehaviour
    {
        public static SceneTransitionFader Instance { get; private set; }

        [SerializeField] private float fadeOutDuration = 0.32f;
        [SerializeField] private float fadeInDuration = 0.38f;
        [SerializeField] private Color fadeColor = new Color(0.05f, 0.08f, 0.14f, 1f);

        private Image _overlayImage;
        private bool _isTransitioning;

        public static void LoadSceneWithFade(string sceneName)
        {
            EnsureInstance().BeginLoad(sceneName, -1);
        }

        public static void LoadSceneWithFade(int buildIndex)
        {
            EnsureInstance().BeginLoad(null, buildIndex);
        }

        private static SceneTransitionFader EnsureInstance()
        {
            if (Instance != null) return Instance;

            GameObject go = new GameObject("SceneTransitionFader");
            Instance = go.AddComponent<SceneTransitionFader>();
            if (Instance._overlayImage == null)
            {
                Instance.BuildOverlay();
            }
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (_overlayImage == null)
            {
                BuildOverlay();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void BuildOverlay()
        {
            if (_overlayImage != null) return;

            Canvas canvas = GetComponent<Canvas>();
            if (canvas == null) canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 999;

            CanvasScaler scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            GameObject panel = new GameObject("FadeOverlay");
            panel.transform.SetParent(transform, false);
            RectTransform rt = panel.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            _overlayImage = panel.AddComponent<Image>();
            _overlayImage.color = new Color(fadeColor.r, fadeColor.g, fadeColor.b, 0f);
            _overlayImage.raycastTarget = false;
        }

        private void BeginLoad(string sceneName, int buildIndex)
        {
            if (_isTransitioning) return;
            StartCoroutine(TransitionRoutine(sceneName, buildIndex));
        }

        private IEnumerator TransitionRoutine(string sceneName, int buildIndex)
        {
            _isTransitioning = true;
            _overlayImage.raycastTarget = true;

            yield return FadeAlphaRoutine(0f, 1f, fadeOutDuration);

            Time.timeScale = 1f;
            if (!string.IsNullOrEmpty(sceneName))
            {
                SceneManager.LoadScene(sceneName);
            }
            else
            {
                SceneManager.LoadScene(buildIndex);
            }

            yield return null;

            yield return FadeAlphaRoutine(1f, 0f, fadeInDuration);

            _overlayImage.raycastTarget = false;
            _isTransitioning = false;
        }

        private IEnumerator FadeAlphaRoutine(float fromAlpha, float toAlpha, float duration)
        {
            float elapsed = 0f;
            Color c = fadeColor;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
                c.a = Mathf.Lerp(fromAlpha, toAlpha, t);
                _overlayImage.color = c;
                yield return null;
            }
            c.a = toAlpha;
            _overlayImage.color = c;
        }
    }
}
