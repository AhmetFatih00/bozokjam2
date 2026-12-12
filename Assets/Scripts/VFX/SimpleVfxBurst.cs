using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Lightweight self-destroying watercolor VFX burst for ink splashes, bloom sparkles, and magic flares.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SimpleVfxBurst : MonoBehaviour
    {
        [SerializeField] private float lifetime = 0.45f;
        [SerializeField] private float startScale = 0.4f;
        [SerializeField] private float endScale = 1.25f;
        [SerializeField] private float spinSpeed = 35f;
        [SerializeField] private Vector2 driftVelocity = new Vector2(0f, 0.5f);

        private SpriteRenderer _sr;
        private Color _initialColor;
        private float _elapsed;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _initialColor = _sr.color;
            transform.localScale = Vector3.one * startScale;
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, lifetime));
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, ease);
            transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);
            transform.position += (Vector3)(driftVelocity * Time.deltaTime);

            Color c = _initialColor;
            c.a = _initialColor.a * (1f - t * t);
            _sr.color = c;

            if (_elapsed >= lifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
