using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Resonant Tether connecting Luma and Nox: renders a luminous bluish elastic rope
    /// between both spirits that dynamically stretches, narrows, and tautens with distance.
    /// </summary>
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(LineRenderer))]
    public class TetherController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Vector3 anchorOffset = new Vector3(0f, 0.15f, 0f);

        [Header("Tether Distance & Elasticity")]
        [Tooltip("Maximum distance in Unity units for full tension readout.")]
        [SerializeField] private float maxDistance = 8.5f;
        [SerializeField] private float relaxedDistance = 2.2f;

        [Header("Bluish Elastic Rope Visuals")]
        [SerializeField] private int lineSegments = 24;
        [SerializeField] private float relaxedWidth = 0.26f;
        [SerializeField] private float stretchedWidth = 0.14f;
        [SerializeField] private float maxCatenarySag = 0.42f;
        [SerializeField] private float waveAmplitude = 0.08f;
        [SerializeField] private float waveFrequency = 2.5f;
        [SerializeField] private float waveSpeed = 4.2f;
        [SerializeField] private float uvScrollSpeed = 1.4f;
        [SerializeField] private Color relaxedStartColor = new Color(0.38f, 0.86f, 1.0f, 0.96f);
        [SerializeField] private Color relaxedEndColor = new Color(0.18f, 0.54f, 0.98f, 0.95f);
        [SerializeField] private Color strainedColor = new Color(0.58f, 0.95f, 1.0f, 1.0f);

        private LineRenderer _lineRenderer;
        private Material _runtimeMaterial;

        public float CurrentDistance { get; private set; }
        public float MaxDistance => maxDistance;
        public float NormalizedTension => maxDistance > 0.01f ? Mathf.Clamp01(CurrentDistance / maxDistance) : 0f;

        private void Awake()
        {
            _lineRenderer = GetComponent<LineRenderer>();
            _lineRenderer.useWorldSpace = true;
            _lineRenderer.positionCount = Mathf.Max(2, lineSegments);
            _lineRenderer.textureMode = LineTextureMode.Tile;
            _lineRenderer.numCapVertices = 6;
            _lineRenderer.numCornerVertices = 4;

            if (_lineRenderer.material != null)
            {
                _runtimeMaterial = _lineRenderer.material;
            }
        }

        private void FixedUpdate()
        {
            if (characterSwitcher == null || characterSwitcher.Luma == null || characterSwitcher.Nox == null)
                return;

            Vector2 lumaPos = characterSwitcher.Luma.Body != null
                ? characterSwitcher.Luma.Body.position
                : (Vector2)characterSwitcher.Luma.transform.position;
            Vector2 noxPos = characterSwitcher.Nox.Body != null
                ? characterSwitcher.Nox.Body.position
                : (Vector2)characterSwitcher.Nox.transform.position;

            CurrentDistance = Vector2.Distance(lumaPos, noxPos);
        }

        private void LateUpdate()
        {
            if (characterSwitcher == null || characterSwitcher.Luma == null || characterSwitcher.Nox == null)
                return;

            Vector3 p0 = GetSpiritAnchor(characterSwitcher.Luma);
            Vector3 p1 = GetSpiritAnchor(characterSwitcher.Nox);
            CurrentDistance = Vector3.Distance(p0, p1);

            int count = Mathf.Max(2, lineSegments);
            if (_lineRenderer.positionCount != count)
                _lineRenderer.positionCount = count;

            float stretchT = Mathf.Clamp01(Mathf.InverseLerp(relaxedDistance, maxDistance * 0.85f, CurrentDistance));
            float width = Mathf.Lerp(relaxedWidth, stretchedWidth, stretchT);
            _lineRenderer.startWidth = width;
            _lineRenderer.endWidth = width;

            Vector3 dir = p1 - p0;
            Vector3 perp = dir.sqrMagnitude > 0.0001f
                ? new Vector3(-dir.y, dir.x, 0f).normalized
                : Vector3.up;

            // Elastic sag softens when close and pulls taut as the rope stretches.
            float sag = Mathf.Lerp(maxCatenarySag, 0.02f, stretchT);
            float currentAmp = waveAmplitude * (1f - stretchT * 0.65f);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 basePos = Vector3.Lerp(p0, p1, t);
                float envelope = Mathf.Sin(t * Mathf.PI);
                float catenary = -sag * envelope;
                float wave = Mathf.Sin(t * Mathf.PI * waveFrequency + Time.time * waveSpeed) * currentAmp * envelope;
                _lineRenderer.SetPosition(i, basePos + Vector3.up * catenary + perp * wave);
            }

            // Smoothly shift across luminous blue tones as the elastic rope stretches.
            _lineRenderer.startColor = Color.Lerp(relaxedStartColor, strainedColor, stretchT);
            _lineRenderer.endColor = Color.Lerp(relaxedEndColor, strainedColor, stretchT * 0.85f);

            if (_runtimeMaterial != null)
            {
                Vector2 offset = _runtimeMaterial.mainTextureOffset;
                offset.x -= uvScrollSpeed * Mathf.Lerp(1f, 2.2f, stretchT) * Time.deltaTime;
                _runtimeMaterial.mainTextureOffset = offset;
            }
        }

        private Vector3 GetSpiritAnchor(CharacterBase spirit)
        {
            Collider2D col = spirit.GetComponent<Collider2D>();
            if (col != null)
                return col.bounds.center;
            return spirit.transform.position + anchorOffset;
        }
    }
}
