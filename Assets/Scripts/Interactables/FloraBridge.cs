using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Interactive seed/sprout that blooms into a walkable VineBridge when Luma uses Bloom Cast.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    [RequireComponent(typeof(SpriteRenderer))]
    public partial class FloraBridge : MonoBehaviour, ILumaInteractable
    {
        private const string OpenSfxResourcePath = "Audio/VineBridgeOpen";
        private static AudioClip _defaultOpenClip;
        private static bool _openClipLoaded;

        [Header("Sprites & Colliders")]
        [SerializeField] private Sprite sproutSprite;
        [SerializeField] private Sprite bridgeSprite;
        [Tooltip("Solid walkable collider enabled once the bridge finishes blooming.")]
        [SerializeField] private Collider2D bridgeSolidCollider;
        [Tooltip("Trigger collider used so Luma's OverlapCircle detects the sprout easily.")]
        [SerializeField] private Collider2D interactTrigger;

        [Header("Growth Animation")]
        [SerializeField] private float growDuration = 0.45f;
        [SerializeField] private Vector3 sproutScale = new Vector3(0.75f, 0.75f, 1f);
        [SerializeField] private Vector3 bridgeTargetScale = Vector3.one;
        [SerializeField] private Vector3 bridgeOffset = new Vector3(0f, 0.25f, 0f);
        [SerializeField] private GameObject bloomVfxPrefab;

        [Header("Audio")]
        [Tooltip("Optional override sound when the vine bridge opens. If empty, automatically loads Resources/Audio/VineBridgeOpen.")]
        [SerializeField] private AudioClip openSfx;
        [SerializeField, Range(0f, 1f)] private float openSfxVolume = 0.85f;

        private SpriteRenderer _sr;
        private bool _isGrown;
        private bool _isGrowing;

        public bool IsGrown => _isGrown;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (sproutSprite != null)
            {
                _sr.sprite = sproutSprite;
            }
            transform.localScale = sproutScale;

            if (bridgeSolidCollider != null)
            {
                bridgeSolidCollider.enabled = false;
            }
            if (interactTrigger != null)
            {
                interactTrigger.isTrigger = true;
                interactTrigger.enabled = true;
            }
        }

        public bool CanLumaInteract()
        {
            return !_isGrown && !_isGrowing;
        }

        public void OnLumaBloomCast(LumaController luma)
        {
            if (luma == null || !luma.IsControlActive || luma.IsCompanionGliding || !CanLumaInteract())
                return;
            PlayOpenSfx();
            StartCoroutine(GrowBridgeRoutine());
        }

        private void PlayOpenSfx()
        {
            AudioClip clipToPlay = openSfx;
            if (clipToPlay == null)
            {
                if (!_openClipLoaded)
                {
                    _openClipLoaded = true;
                    _defaultOpenClip = Resources.Load<AudioClip>(OpenSfxResourcePath);
                    if (_defaultOpenClip == null)
                    {
                        Debug.LogWarning($"[FloraBridge] Open AudioClip not found at Resources/{OpenSfxResourcePath}.");
                    }
                }
                clipToPlay = _defaultOpenClip;
            }

            if (clipToPlay != null)
            {
                BackgroundMusicPlayer.PlaySfx(clipToPlay, openSfxVolume);
            }
        }

        private IEnumerator GrowBridgeRoutine()
        {
            _isGrowing = true;

            if (bloomVfxPrefab != null)
            {
                Instantiate(bloomVfxPrefab, transform.position + bridgeOffset, Quaternion.identity);
            }

            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + bridgeOffset;

            // Brief shrink pulse before blooming into the full vine bridge.
            float half = growDuration * 0.28f;
            float elapsed = 0f;
            while (elapsed < half)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, half));
                transform.localScale = Vector3.Lerp(sproutScale, sproutScale * 0.65f, t);
                yield return null;
            }

            if (bridgeSprite != null)
            {
                _sr.sprite = bridgeSprite;
            }
            if (bridgeSolidCollider != null)
            {
                bridgeSolidCollider.enabled = true;
            }

            float expandDuration = growDuration * 0.72f;
            elapsed = 0f;
            while (elapsed < expandDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, expandDuration));
                // Smooth overshoot curve for organic watercolor bloom feel.
                float overshoot = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
                float ease = 1f - Mathf.Pow(1f - t, 3f);

                transform.position = Vector3.Lerp(startPos, endPos, ease);
                transform.localScale = Vector3.Lerp(sproutScale * 0.5f, bridgeTargetScale, ease) * overshoot;
                yield return null;
            }

            transform.position = endPos;
            transform.localScale = bridgeTargetScale;
            _isGrown = true;
            _isGrowing = false;
        }
    }
}
