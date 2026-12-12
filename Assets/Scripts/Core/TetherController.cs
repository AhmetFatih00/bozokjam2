using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Resonant Tether connecting Luma and Nox: renders a flowing LineRenderer energy ribbon
    /// between both spirits and enforces the maximum separation distance.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public class TetherController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Vector3 anchorOffset = new Vector3(0f, 0.15f, 0f);

        [Header("Tether Physics Limits")]
        [Tooltip("Maximum distance in Unity units allowed between Luma and Nox.")]
        [SerializeField] private float maxDistance = 12f;
        [Range(0.5f, 0.98f)]
        [SerializeField] private float pullStartRatio = 0.78f;
        [SerializeField] private float inactivePullStrength = 7.5f;

        [Header("Visual Energy Ribbon")]
        [SerializeField] private int lineSegments = 18;
        [SerializeField] private float waveAmplitude = 0.14f;
        [SerializeField] private float waveFrequency = 2.5f;
        [SerializeField] private float waveSpeed = 4.2f;
        [SerializeField] private float uvScrollSpeed = 1.4f;
        [SerializeField] private Color relaxedStartColor = new Color(0.55f, 0.92f, 0.98f, 0.95f);
        [SerializeField] private Color relaxedEndColor = new Color(0.74f, 0.60f, 0.98f, 0.95f);
        [SerializeField] private Color strainedColor = new Color(0.98f, 0.80f, 0.45f, 1.0f);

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

            if (_lineRenderer.material != null)
            {
                _runtimeMaterial = _lineRenderer.material;
            }
        }

        private void FixedUpdate()
        {
            if (characterSwitcher == null || characterSwitcher.Luma == null || characterSwitcher.Nox == null)
                return;

            CharacterBase active = characterSwitcher.ActiveCharacter != null ? characterSwitcher.ActiveCharacter : characterSwitcher.Luma;
            CharacterBase inactive = characterSwitcher.InactiveCharacter != null ? characterSwitcher.InactiveCharacter : characterSwitcher.Nox;

            Vector2 activePos = active.Body.position;
            Vector2 inactivePos = inactive.Body.position;
            Vector2 delta = activePos - inactivePos;
            float dist = delta.magnitude;
            CurrentDistance = dist;

            if (dist <= 0.001f) return;

            Vector2 dirToActive = delta / dist;
            float startPullDist = maxDistance * pullStartRatio;

            // Gently tug the inactive spirit when nearing the tether boundary.
            if (dist > startPullDist)
            {
                float pullFactor = Mathf.InverseLerp(startPullDist, maxDistance, dist);
                inactive.Body.AddForce(dirToActive * (inactivePullStrength * pullFactor), ForceMode2D.Force);
            }

            // Hard constraint at maxDistance so spirits never separate beyond the resonant bond.
            if (dist > maxDistance)
            {
                float excess = dist - maxDistance;
                active.Body.position -= dirToActive * (excess * 0.55f);
                inactive.Body.position += dirToActive * (excess * 0.45f);

                // Cancel outward radial velocity on active spirit.
                float outwardVel = Vector2.Dot(active.Body.linearVelocity, dirToActive);
                if (outwardVel > 0f)
                {
                    active.Body.linearVelocity -= dirToActive * outwardVel;
                }
            }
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

            Vector3 dir = (p1 - p0);
            Vector3 perp = dir.sqrMagnitude > 0.0001f
                ? new Vector3(-dir.y, dir.x, 0f).normalized
                : Vector3.up;

            // Wave flattens out as the tether becomes taut.
            float tension = NormalizedTension;
            float currentAmp = waveAmplitude * (1f - tension * 0.8f);

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 basePos = Vector3.Lerp(p0, p1, t);
                float envelope = Mathf.Sin(t * Mathf.PI);
                float wave = Mathf.Sin(t * Mathf.PI * waveFrequency + Time.time * waveSpeed) * currentAmp * envelope;
                _lineRenderer.SetPosition(i, basePos + perp * wave);
            }

            // Color shifts toward warm gold tension warning near maxDistance.
            float warningBlend = Mathf.InverseLerp(0.75f, 1f, tension);
            _lineRenderer.startColor = Color.Lerp(relaxedStartColor, strainedColor, warningBlend);
            _lineRenderer.endColor = Color.Lerp(relaxedEndColor, strainedColor, warningBlend);

            if (_runtimeMaterial != null)
            {
                Vector2 offset = _runtimeMaterial.mainTextureOffset;
                offset.x -= uvScrollSpeed * Time.deltaTime;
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
