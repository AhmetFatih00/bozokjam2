using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MatchstickAndInk
{
    /// <summary>
    /// Lanternpost checkpoint: lit by Luma's Bloom Cast, turns on a warm URP 2D Point Light,
    /// updates the respawn anchor, restores shared hearts, and optionally marks the Level Goal.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    [RequireComponent(typeof(SpriteRenderer))]
    public partial class LanternCheckpoint : MonoBehaviour, ILumaInteractable
    {
        private const string LightSfxResourcePath = "Audio/LanternLight";
        private static AudioClip _defaultLightClip;
        private static bool _lightClipLoaded;

        [Header("Lantern Visuals")]
        [SerializeField] private Sprite offSprite;
        [SerializeField] private Sprite onSprite;
        [SerializeField] private Light2D pointLight;
        [SerializeField] private float litLightIntensity = 1.8f;
        [SerializeField] private float litLightRadius = 5.5f;
        [SerializeField] private Color litLightColor = new Color(1.0f, 0.86f, 0.55f, 1f);
        [SerializeField] private GameObject lightVfxPrefab;

        [Header("Checkpoint & Goal Behaviour")]
        [SerializeField] private bool isLevelGoal;
        [SerializeField] private Transform respawnAnchor;
        [SerializeField] private bool fullHealOnActivate = true;

        [Header("Audio")]
        [Tooltip("Optional override sound when the lantern is lit. If empty, automatically loads Resources/Audio/LanternLight.")]
        [SerializeField] private AudioClip lightSfx;
        [SerializeField, Range(0f, 1f)] private float lightSfxVolume = 0.85f;

        private SpriteRenderer _sr;
        private bool _isLit;

        public bool IsLit => _isLit;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (offSprite != null)
            {
                _sr.sprite = offSprite;
            }

            if (pointLight != null)
            {
                pointLight.lightType = Light2D.LightType.Point;
                pointLight.color = litLightColor;
                pointLight.pointLightOuterRadius = litLightRadius;
                pointLight.intensity = 0f;
            }
        }

        public bool CanLumaInteract()
        {
            return !_isLit;
        }

        public void OnLumaBloomCast(LumaController luma)
        {
            if (_isLit) return;
            _isLit = true;
            PlayLightSfx();

            if (onSprite != null)
            {
                _sr.sprite = onSprite;
            }

            if (lightVfxPrefab != null)
            {
                Instantiate(lightVfxPrefab, transform.position + Vector3.up * 0.6f, Quaternion.identity);
            }

            if (pointLight != null)
            {
                StartCoroutine(FadeLightInRoutine());
            }

            if (GameManager.Instance != null)
            {
                Vector3 anchor = respawnAnchor != null ? respawnAnchor.position : transform.position;
                GameManager.Instance.SetCheckpoint(anchor);

                if (fullHealOnActivate)
                {
                    GameManager.Instance.FullHeal();
                    GameManager.Instance.RefillAbilityEnergy();
                }

                if (isLevelGoal)
                {
                    GameManager.Instance.CompleteLevel();
                }
            }
        }

        private void PlayLightSfx()
        {
            AudioClip clipToPlay = lightSfx;
            if (clipToPlay == null)
            {
                if (!_lightClipLoaded)
                {
                    _lightClipLoaded = true;
                    _defaultLightClip = Resources.Load<AudioClip>(LightSfxResourcePath);
                    if (_defaultLightClip == null)
                    {
                        Debug.LogWarning($"[LanternCheckpoint] Light AudioClip not found at Resources/{LightSfxResourcePath}.");
                    }
                }
                clipToPlay = _defaultLightClip;
            }

            if (clipToPlay != null)
            {
                BackgroundMusicPlayer.PlaySfx(clipToPlay, lightSfxVolume);
            }
        }

        private IEnumerator FadeLightInRoutine()
        {
            float elapsed = 0f;
            float duration = 0.4f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                pointLight.intensity = Mathf.Lerp(0f, litLightIntensity, t);
                yield return null;
            }
            pointLight.intensity = litLightIntensity;
        }
    }
}
