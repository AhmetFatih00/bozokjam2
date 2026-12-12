using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Gentle viewport-wrapped ambient fireflies and glowing watercolor pollen motes for living atmosphere.
    /// </summary>
    public class AmbientFireflies : MonoBehaviour
    {
        [SerializeField] private Sprite[] moteSprites;
        [SerializeField] private int count = 24;
        [SerializeField] private float areaHalfWidth = 13f;
        [SerializeField] private float areaHalfHeight = 6.5f;
        [SerializeField] private int sortingOrder = 4;

        [Header("Biome Appearance")]
        [SerializeField] private Color primaryColor = new Color(1.0f, 0.90f, 0.58f, 1f);
        [SerializeField] private Color secondaryColor = new Color(0.66f, 0.94f, 1.0f, 1f);
        [SerializeField] private float minScale = 0.10f;
        [SerializeField] private float maxScale = 0.24f;
        [SerializeField] private float minAlpha = 0.28f;
        [SerializeField] private float maxAlpha = 0.56f;
        [SerializeField] private float pulseSpeedMultiplier = 1.0f;

        private struct FireflyMote
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public Vector2 LocalPos;
            public Vector2 BaseVelocity;
            public float Phase;
            public float PulseSpeed;
            public float DriftAmplitude;
            public float BaseScale;
            public Color BaseColor;
        }

        private FireflyMote[] _motes;
        private Camera _cam;
        private Vector3 _lastCamPos;

        private void Start()
        {
            _cam = Camera.main;
            _lastCamPos = _cam != null ? _cam.transform.position : Vector3.zero;
            if (moteSprites == null || moteSprites.Length == 0 || count <= 0)
                return;

            _motes = new FireflyMote[count];
            for (int i = 0; i < count; i++)
            {
                Sprite sp = moteSprites[i % moteSprites.Length];
                if (sp == null) continue;

                GameObject go = new GameObject($"Firefly_{i}");
                go.transform.SetParent(transform, false);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = sortingOrder;

                bool warm = i % 2 == 0;
                Color baseTint = warm ? primaryColor : secondaryColor;
                Color col = new Color(baseTint.r, baseTint.g, baseTint.b, Random.Range(minAlpha, maxAlpha));
                sr.color = col;

                float scale = Random.Range(minScale, maxScale);
                go.transform.localScale = Vector3.one * scale;

                Vector2 local = new Vector2(
                    Random.Range(-areaHalfWidth, areaHalfWidth),
                    Random.Range(-areaHalfHeight, areaHalfHeight));
                go.transform.position = new Vector3(_lastCamPos.x + local.x, _lastCamPos.y + local.y, 0f);

                _motes[i] = new FireflyMote
                {
                    Transform = go.transform,
                    Renderer = sr,
                    LocalPos = local,
                    BaseVelocity = new Vector2(Random.Range(-0.28f, 0.28f), Random.Range(0.08f, 0.28f)),
                    Phase = Random.Range(0f, Mathf.PI * 2f),
                    PulseSpeed = Random.Range(1.2f, 2.5f) * Mathf.Max(0.25f, pulseSpeedMultiplier),
                    DriftAmplitude = Random.Range(0.20f, 0.55f),
                    BaseScale = scale,
                    BaseColor = col
                };
            }
        }

        private void LateUpdate()
        {
            if (_motes == null) return;

            if (_cam == null) _cam = Camera.main;
            Vector3 camPos = _cam != null ? _cam.transform.position : _lastCamPos;
            Vector2 camDelta = new Vector2(camPos.x - _lastCamPos.x, camPos.y - _lastCamPos.y);
            _lastCamPos = camPos;

            float dt = Time.deltaTime;
            float t = Time.time;

            for (int i = 0; i < _motes.Length; i++)
            {
                if (_motes[i].Transform == null) continue;

                FireflyMote m = _motes[i];
                m.LocalPos -= camDelta * 0.25f;
                m.LocalPos.x += (m.BaseVelocity.x + Mathf.Sin(t * 0.9f + m.Phase) * m.DriftAmplitude) * dt;
                m.LocalPos.y += (m.BaseVelocity.y + Mathf.Cos(t * 1.1f + m.Phase) * m.DriftAmplitude * 0.6f) * dt;

                if (m.LocalPos.x > areaHalfWidth) m.LocalPos.x -= areaHalfWidth * 2f;
                else if (m.LocalPos.x < -areaHalfWidth) m.LocalPos.x += areaHalfWidth * 2f;

                if (m.LocalPos.y > areaHalfHeight) m.LocalPos.y -= areaHalfHeight * 2f;
                else if (m.LocalPos.y < -areaHalfHeight) m.LocalPos.y += areaHalfHeight * 2f;

                m.Transform.position = new Vector3(camPos.x + m.LocalPos.x, camPos.y + m.LocalPos.y, 0f);

                float pulse = 0.5f + 0.5f * Mathf.Sin(t * m.PulseSpeed + m.Phase);
                m.Transform.localScale = Vector3.one * (m.BaseScale * Mathf.Lerp(0.75f, 1.25f, pulse));

                if (m.Renderer != null)
                {
                    Color c = m.BaseColor;
                    c.a = m.BaseColor.a * Mathf.Lerp(0.35f, 1.0f, pulse);
                    m.Renderer.color = c;
                }

                _motes[i] = m;
            }
        }
    }
}
