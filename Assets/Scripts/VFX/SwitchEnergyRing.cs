using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Procedural expanding energy ring spawned on spirit switch (Tab) to accentuate the Resonant Tether bond.
    /// </summary>
    public class SwitchEnergyRing : MonoBehaviour
    {
        private const int Segments = 32;

        private LineRenderer _lr;
        private Color _baseColor;
        private float _startRadius;
        private float _endRadius;
        private float _startWidth;
        private float _duration;
        private float _elapsed;

        public static void Spawn(Vector3 worldPos, Color color, float startRadius = 0.25f, float endRadius = 1.45f,
            float duration = 0.34f, float startWidth = 0.14f, Material lineMat = null)
        {
            GameObject go = new GameObject("SwitchEnergyRing");
            go.transform.position = worldPos;

            LineRenderer lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.loop = true;
            lr.positionCount = Segments;
            lr.numCapVertices = 2;
            lr.sortingOrder = 8;
            lr.sharedMaterial = lineMat != null ? lineMat : new Material(Shader.Find("Sprites/Default"));

            SwitchEnergyRing ring = go.AddComponent<SwitchEnergyRing>();
            ring.Initialize(lr, color, startRadius, endRadius, duration, startWidth);
        }

        private void Initialize(LineRenderer lr, Color color, float startRadius, float endRadius, float duration, float startWidth)
        {
            _lr = lr;
            _baseColor = color;
            _startRadius = startRadius;
            _endRadius = endRadius;
            _duration = Mathf.Max(0.08f, duration);
            _startWidth = startWidth;
            ApplyGeometry(_startRadius, _startWidth, _baseColor.a);
        }

        private void Update()
        {
            _elapsed += Time.unscaledDeltaTime;
            float rawT = Mathf.Clamp01(_elapsed / _duration);
            float easeOut = 1f - Mathf.Pow(1f - rawT, 3f);

            float radius = Mathf.Lerp(_startRadius, _endRadius, easeOut);
            float width = Mathf.Lerp(_startWidth, 0.015f, rawT);
            float alpha = _baseColor.a * (1f - rawT * rawT);

            ApplyGeometry(radius, width, alpha);

            if (_elapsed >= _duration)
            {
                Destroy(gameObject);
            }
        }

        private void ApplyGeometry(float radius, float width, float alpha)
        {
            if (_lr == null) return;

            _lr.startWidth = width;
            _lr.endWidth = width;
            Color c = _baseColor;
            c.a = alpha;
            _lr.startColor = c;
            _lr.endColor = c;

            float step = (Mathf.PI * 2f) / Segments;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * step;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f));
            }
        }
    }
}
