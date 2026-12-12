using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Rising turquoise/sage wind column that lifts Luma smoothly upward (strongest while gliding),
    /// while heavy liquid-ink Nox remains unaffected.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class WindUpdraftZone : MonoBehaviour
    {
        [Header("Luma Lift Physics")]
        [SerializeField] private float lumaGlideLiftSpeed = 6.2f;
        [SerializeField] private float lumaPassiveLiftSpeed = 3.2f;
        [SerializeField] private float liftResponsiveness = 9.0f;

        [Header("Rising Wisp Visuals")]
        [SerializeField] private Sprite wispSprite;
        [SerializeField] private int wispCount = 8;
        [SerializeField] private float columnWidth = 2.2f;
        [SerializeField] private float columnHeight = 5.0f;

        private struct WispMote
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public float YNorm;
            public float Speed;
            public float BaseX;
            public float Phase;
            public Color BaseColor;
        }

        private WispMote[] _wisps;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Start()
        {
            if (wispSprite == null || wispCount <= 0) return;

            _wisps = new WispMote[wispCount];
            for (int i = 0; i < wispCount; i++)
            {
                GameObject go = new GameObject($"WindWisp_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = wispSprite;
                sr.sortingOrder = 4;

                Color col = (i % 2 == 0)
                    ? new Color(0.55f, 0.96f, 0.88f, 0.65f)
                    : new Color(0.76f, 0.98f, 0.82f, 0.55f);
                sr.color = col;

                float sc = Random.Range(0.22f, 0.42f);
                go.transform.localScale = new Vector3(sc * 0.7f, sc * 1.45f, 1f);

                _wisps[i] = new WispMote
                {
                    Transform = go.transform,
                    Renderer = sr,
                    YNorm = i / (float)wispCount,
                    Speed = Random.Range(0.32f, 0.52f),
                    BaseX = Random.Range(-columnWidth * 0.36f, columnWidth * 0.36f),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    BaseColor = col
                };
            }
        }

        private void Update()
        {
            if (_wisps == null) return;

            float dt = Time.deltaTime;
            float t = Time.time;

            for (int i = 0; i < _wisps.Length; i++)
            {
                WispMote w = _wisps[i];
                if (w.Transform == null) continue;

                w.YNorm = (w.YNorm + w.Speed * dt) % 1f;
                float xOff = w.BaseX + Mathf.Sin(t * 2.8f + w.Phase) * 0.22f;
                w.Transform.localPosition = new Vector3(xOff, w.YNorm * columnHeight, 0f);

                if (w.Renderer != null)
                {
                    float edgeAlpha = Mathf.Sin(w.YNorm * Mathf.PI);
                    Color c = w.BaseColor;
                    c.a = w.BaseColor.a * edgeAlpha;
                    w.Renderer.color = c;
                }

                _wisps[i] = w;
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other == null) return;

            LumaController luma = other.GetComponent<LumaController>();
            if (luma == null) luma = other.GetComponentInParent<LumaController>();
            if (luma == null || luma.IsCompanionGliding || luma.Body == null)
                return;

            bool jumpHeld = GameInput.Instance != null && GameInput.Instance.JumpHeld;
            float targetVy = (jumpHeld || luma.Body.linearVelocity.y > 0.25f)
                ? lumaGlideLiftSpeed
                : lumaPassiveLiftSpeed;

            float nextY = Mathf.Lerp(luma.Body.linearVelocity.y, targetVy, 1f - Mathf.Exp(-liftResponsiveness * Time.fixedDeltaTime));
            luma.Body.linearVelocity = new Vector2(luma.Body.linearVelocity.x, nextY);
        }
    }
}
