using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Collectible Light Spark orb (3 per level) encouraging exploration with both Luma and Nox.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LightSparkCollectible : MonoBehaviour
    {
        [Header("Visuals & Motion")]
        [SerializeField] private Transform outerVisual;
        [SerializeField] private Transform innerVisual;
        [SerializeField] private GameObject collectVfxPrefab;
        [SerializeField] private float hoverAmplitude = 0.16f;
        [SerializeField] private float hoverSpeed = 2.6f;
        [SerializeField] private float innerSpinSpeed = 65f;

        private Vector3 _basePos;
        private Vector3 _baseScale;
        private float _phase;
        private bool _collected;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;

            _basePos = transform.position;
            _baseScale = transform.localScale;
            _phase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (_collected) return;

            float wave = Mathf.Sin(Time.time * hoverSpeed + _phase);
            transform.position = _basePos + new Vector3(0f, wave * hoverAmplitude, 0f);

            float pulse = 1f + 0.08f * Mathf.Sin(Time.time * hoverSpeed * 1.4f + _phase);
            transform.localScale = _baseScale * pulse;

            if (innerVisual != null)
            {
                innerVisual.Rotate(0f, 0f, innerSpinSpeed * Time.deltaTime);
            }
            if (outerVisual != null)
            {
                outerVisual.Rotate(0f, 0f, -innerSpinSpeed * 0.35f * Time.deltaTime);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || other == null) return;

            CharacterBase character = other.GetComponent<CharacterBase>();
            if (character == null) character = other.GetComponentInParent<CharacterBase>();
            if (character == null || character.IsCompanionGliding) return;

            _collected = true;
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

            if (collectVfxPrefab != null)
            {
                Instantiate(collectVfxPrefab, transform.position, Quaternion.identity);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.CollectSpark();
                GameManager.Instance.RestoreAbilityEnergy(25f);
            }

            StartCoroutine(CollectRoutine());
        }

        private IEnumerator CollectRoutine()
        {
            Vector3 startPos = transform.position;
            Vector3 startScale = transform.localScale;
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();

            float duration = 0.28f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position = startPos + Vector3.up * (0.55f * t);
                transform.localScale = Vector3.Lerp(startScale, startScale * 1.65f, t);

                float alpha = 1f - t * t;
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        Color c = renderers[i].color;
                        c.a = alpha;
                        renderers[i].color = c;
                    }
                }
                yield return null;
            }

            Destroy(gameObject);
        }
    }
}
