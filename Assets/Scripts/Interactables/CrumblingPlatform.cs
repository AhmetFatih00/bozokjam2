using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Inkstone platform that trembles briefly under foot, crumbles into ink bursts, and reforms after a delay.
    /// </summary>
    [RequireComponent(typeof(Collider2D), typeof(SpriteRenderer))]
    public class CrumblingPlatform : MonoBehaviour
    {
        [Header("Timing & Feedback")]
        [SerializeField] private float crumbleDelay = 0.95f;
        [SerializeField] private float respawnDelay = 2.8f;
        [SerializeField] private GameObject crumbleVfxPrefab;
        [SerializeField] private Color warningTint = new Color(0.86f, 0.62f, 1.0f, 1f);

        private Collider2D _col;
        private SpriteRenderer _sr;
        private Vector3 _originPos;
        private Vector3 _originScale;
        private Color _originColor;
        private bool _isTriggered;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _sr = GetComponent<SpriteRenderer>();
            _originPos = transform.position;
            _originScale = transform.localScale;
            _originColor = _sr != null ? _sr.color : Color.white;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            TryTrigger(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            TryTrigger(collision);
        }

        private void TryTrigger(Collision2D collision)
        {
            if (_isTriggered || collision == null || collision.collider == null || _col == null)
                return;

            CharacterBase character = collision.collider.GetComponent<CharacterBase>();
            if (character == null) character = collision.collider.GetComponentInParent<CharacterBase>();
            if (character == null || character.IsCompanionGliding)
                return;

            if (collision.collider.bounds.min.y >= _col.bounds.center.y - 0.12f)
            {
                _isTriggered = true;
                StartCoroutine(CrumbleAndRespawnRoutine());
            }
        }

        private IEnumerator CrumbleAndRespawnRoutine()
        {
            float elapsed = 0f;
            while (elapsed < crumbleDelay)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, crumbleDelay));
                float shake = Mathf.Lerp(0.02f, 0.085f, t);
                transform.position = _originPos + new Vector3(
                    Mathf.Sin(Time.time * 58f) * shake,
                    Mathf.Cos(Time.time * 47f) * shake * 0.4f,
                    0f);
                if (_sr != null)
                {
                    _sr.color = Color.Lerp(_originColor, warningTint, Mathf.PingPong(t * 6f, 1f));
                }
                yield return null;
            }

            transform.position = _originPos;
            _col.enabled = false;

            if (crumbleVfxPrefab != null)
            {
                Instantiate(crumbleVfxPrefab, _originPos, Quaternion.identity);
            }
            if (GameFeelController.Instance != null)
            {
                GameFeelController.Instance.TriggerImpact(0.10f, 0.08f, 0f);
            }

            float fadeOut = 0.22f;
            elapsed = 0f;
            while (elapsed < fadeOut)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / fadeOut);
                transform.localScale = Vector3.Lerp(_originScale, _originScale * 0.72f, t);
                if (_sr != null)
                {
                    Color c = warningTint;
                    c.a = 1f - t;
                    _sr.color = c;
                }
                yield return null;
            }

            if (_sr != null) _sr.enabled = false;
            yield return new WaitForSeconds(respawnDelay);

            if (_sr != null) _sr.enabled = true;
            float fadeIn = 0.28f;
            elapsed = 0f;
            while (elapsed < fadeIn)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / fadeIn));
                transform.localScale = Vector3.Lerp(_originScale * 0.65f, _originScale, t);
                if (_sr != null)
                {
                    Color c = _originColor;
                    c.a = t;
                    _sr.color = c;
                }
                yield return null;
            }

            transform.position = _originPos;
            transform.localScale = _originScale;
            if (_sr != null) _sr.color = _originColor;
            _col.enabled = true;
            _isTriggered = false;
        }
    }
}
