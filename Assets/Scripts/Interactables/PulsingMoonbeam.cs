using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MatchstickAndInk
{
    /// <summary>
    /// Rhythmic Moonbeam hazard that cycles cleanly between active, dimmed off,
    /// and a flickering pre-activation warning tell so Nox can time Slide/Dashes through it.
    /// </summary>
    [RequireComponent(typeof(HazardZone), typeof(Collider2D))]
    public class PulsingMoonbeam : MonoBehaviour
    {
        [Header("Cycle Timing")]
        [SerializeField] private float activeDuration = 2.1f;
        [SerializeField] private float inactiveDuration = 1.9f;
        [SerializeField] private float warningDuration = 0.55f;
        [SerializeField] private float phaseOffset = 0f;

        private Collider2D _col;
        private HazardZone _hazardZone;
        private SpriteRenderer _outerSr;
        private SpriteRenderer _coreSr;
        private Light2D _light;
        private Color _outerBase = new Color(0.46f, 0.38f, 0.98f, 0.96f);
        private Color _coreBase = new Color(0.82f, 0.92f, 1.0f, 0.95f);

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            _hazardZone = GetComponent<HazardZone>();
            _outerSr = GetComponent<SpriteRenderer>();
            if (_outerSr != null) _outerBase = _outerSr.color;

            Transform core = transform.Find("MoonbeamCore");
            if (core != null)
            {
                _coreSr = core.GetComponent<SpriteRenderer>();
                if (_coreSr != null) _coreBase = _coreSr.color;
            }

            _light = GetComponentInChildren<Light2D>();
        }

        private void Update()
        {
            if (_hazardZone != null && _hazardZone.IsSuppressed)
            {
                if (_col != null) _col.enabled = false;
                if (_outerSr != null)
                {
                    Color c = _outerBase;
                    c.a = _outerBase.a * 0.12f;
                    _outerSr.color = c;
                }
                if (_coreSr != null)
                {
                    Color c = _coreBase;
                    c.a = _coreBase.a * 0.10f;
                    _coreSr.color = c;
                }
                if (_light != null) _light.intensity = 0.08f;
                return;
            }

            float cycle = Mathf.Max(0.4f, activeDuration + inactiveDuration);
            float t = Mathf.Repeat(Time.time + phaseOffset, cycle);
            bool isActive = t < activeDuration;

            if (_col != null)
            {
                _col.enabled = isActive;
            }

            float alphaScale;
            float lightIntensity;

            if (isActive)
            {
                alphaScale = 1.0f;
                lightIntensity = 1.65f;
            }
            else
            {
                float inactiveElapsed = t - activeDuration;
                float remaining = inactiveDuration - inactiveElapsed;
                if (remaining <= warningDuration)
                {
                    float flicker = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f);
                    alphaScale = Mathf.Lerp(0.24f, 0.56f, flicker);
                    lightIntensity = Mathf.Lerp(0.35f, 0.85f, flicker);
                }
                else
                {
                    alphaScale = 0.14f;
                    lightIntensity = 0.20f;
                }
            }

            if (_outerSr != null)
            {
                Color c = _outerBase;
                c.a = _outerBase.a * alphaScale;
                _outerSr.color = c;
            }
            if (_coreSr != null)
            {
                Color c = _coreBase;
                c.a = _coreBase.a * alphaScale;
                _coreSr.color = c;
            }
            if (_light != null)
            {
                _light.intensity = lightIntensity;
            }
        }
    }
}
