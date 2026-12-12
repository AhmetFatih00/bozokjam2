using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Shared destructible obstacle for WoodenBarrier and DarkBrambles.
    /// Destroyed by Nox's Ignite (E) or Slide/Dash (Shift); optionally hurts Luma on touch.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    [RequireComponent(typeof(SpriteRenderer))]
    public partial class DestructibleObstacle : MonoBehaviour, INoxDestroyable
    {
        private const string BushBreakResourcePath = "Audio/BushBreak";
        private static AudioClip _defaultBushBreakClip;
        private static bool _bushBreakClipLoaded;

        public enum ObstacleKind
        {
            WoodenBarrier,
            DarkBrambles
        }

        [Header("Obstacle Type & Visuals")]
        [SerializeField] private ObstacleKind obstacleKind = ObstacleKind.WoodenBarrier;
        [SerializeField] private Sprite intactSprite;
        [SerializeField] private Sprite burningSprite;
        [SerializeField] private Collider2D solidCollider;

        [Header("Luma Interaction")]
        [Tooltip("True for DarkBrambles (hurts Luma); false for WoodenBarrier (simply blocks Luma).")]
        [SerializeField] private bool damagesLumaOnTouch;
        [SerializeField] private int lumaDamageHalfHearts = 1;

        [Header("Destruction FX")]
        [SerializeField] private float burnDuration = 0.45f;
        [SerializeField] private Color igniteTint = new Color(0.75f, 0.55f, 1.0f, 1f);
        [SerializeField] private GameObject inkSplashVfxPrefab;
        [SerializeField] private GameObject magicBurstVfxPrefab;

        [Header("Audio")]
        [Tooltip("Optional override sound when destroyed. If empty, DarkBrambles automatically plays Resources/Audio/BushBreak.")]
        [SerializeField] private AudioClip destroySfx;
        [SerializeField, Range(0f, 1f)] private float destroySfxVolume = 0.85f;

        private SpriteRenderer _sr;
        private bool _isDestroyed;

        public ObstacleKind Kind => obstacleKind;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (intactSprite != null)
            {
                _sr.sprite = intactSprite;
            }
            if (solidCollider == null)
            {
                solidCollider = GetComponent<Collider2D>();
            }
        }

        public bool CanNoxDestroy()
        {
            return !_isDestroyed;
        }

        public void OnNoxDestroy(NoxController nox, bool viaDash)
        {
            if (_isDestroyed) return;
            _isDestroyed = true;
            if (GameFeelController.Instance != null)
            {
                GameFeelController.Instance.TriggerImpact(viaDash ? 0.24f : 0.18f, viaDash ? 0.16f : 0.13f, viaDash ? 0.042f : 0.032f);
            }
            PlayDestroySfx();
            StartCoroutine(BurnAndDestroyRoutine(viaDash));
        }

        private void PlayDestroySfx()
        {
            AudioClip clipToPlay = destroySfx;
            if (clipToPlay == null && obstacleKind == ObstacleKind.DarkBrambles)
            {
                if (!_bushBreakClipLoaded)
                {
                    _bushBreakClipLoaded = true;
                    _defaultBushBreakClip = Resources.Load<AudioClip>(BushBreakResourcePath);
                    if (_defaultBushBreakClip == null)
                    {
                        Debug.LogWarning($"[DestructibleObstacle] Bush break AudioClip not found at Resources/{BushBreakResourcePath}.");
                    }
                }
                clipToPlay = _defaultBushBreakClip;
            }

            if (clipToPlay != null)
            {
                BackgroundMusicPlayer.PlaySfx(clipToPlay, destroySfxVolume);
            }
        }

        private IEnumerator BurnAndDestroyRoutine(bool viaDash)
        {
            foreach (Collider2D c in GetComponents<Collider2D>())
            {
                c.enabled = false;
            }

            if (burningSprite != null)
            {
                _sr.sprite = burningSprite;
            }

            if (inkSplashVfxPrefab != null)
            {
                Instantiate(inkSplashVfxPrefab, transform.position, Quaternion.identity);
            }
            if (magicBurstVfxPrefab != null)
            {
                Instantiate(magicBurstVfxPrefab, transform.position + Vector3.up * 0.25f, Quaternion.identity);
            }

            Vector3 originPos = transform.position;
            Vector3 startScale = transform.localScale;
            Color baseColor = burningSprite != null ? Color.white : igniteTint;

            float duration = viaDash ? burnDuration * 0.65f : burnDuration;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.05f, duration));

                // Subtle jitter while burning/shattering.
                float jitter = (1f - t) * 0.06f;
                transform.position = originPos + new Vector3(
                    Mathf.Sin(Time.time * 55f) * jitter,
                    Mathf.Cos(Time.time * 48f) * jitter * 0.5f,
                    0f
                );

                Color c = baseColor;
                c.a = 1f - t * t;
                _sr.color = c;
                transform.localScale = Vector3.Lerp(startScale, startScale * 1.12f, t);
                yield return null;
            }

            Destroy(gameObject);
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            HandleContact(collision.collider);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            HandleContact(collision.collider);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            HandleContact(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            HandleContact(other);
        }

        private void HandleContact(Collider2D other)
        {
            if (_isDestroyed || other == null) return;

            NoxController nox = other.GetComponent<NoxController>();
            if (nox == null) nox = other.GetComponentInParent<NoxController>();
            if (nox != null && nox.IsDashing)
            {
                OnNoxDestroy(nox, true);
                return;
            }

            if (damagesLumaOnTouch)
            {
                LumaController luma = other.GetComponent<LumaController>();
                if (luma == null) luma = other.GetComponentInParent<LumaController>();
                if (luma != null && !luma.IsCompanionGliding)
                {
                    Vector2 kb = (luma.transform.position - transform.position).normalized;
                    luma.TakeDamage(lumaDamageHalfHearts, kb);
                }
            }
        }
    }
}
