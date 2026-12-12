using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MatchstickAndInk
{
    /// <summary>
    /// Adds smooth hover grow/float and click press-sink motion to menu buttons.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class MenuButtonJuice : MonoBehaviour,
        IPointerEnterHandler,
        IPointerExitHandler,
        IPointerDownHandler,
        IPointerUpHandler
    {
        [Header("Hover")]
        [SerializeField] private float hoverScale = 1.06f;
        [SerializeField] private float hoverLiftY = 3.5f;
        [SerializeField] private float hoverFloatAmplitude = 1.2f;
        [SerializeField] private float hoverFloatSpeed = 3.6f;

        [Header("Press")]
        [SerializeField] private float pressScale = 0.93f;
        [SerializeField] private float pressSinkY = -4.5f;

        [Header("Transition")]
        [SerializeField] private float smoothSpeed = 16f;

        private RectTransform _rectTransform;
        private Selectable _selectable;
        private Vector3 _baseScale;
        private Vector2 _baseAnchoredPos;
        private bool _initialized;
        private bool _isHovered;
        private bool _isPressed;
        private float _hoverPhaseOffset;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        private void OnEnable()
        {
            InitializeIfNeeded();
        }

        private void OnDisable()
        {
            _isHovered = false;
            _isPressed = false;
            if (_initialized && _rectTransform != null)
            {
                _rectTransform.localScale = _baseScale;
                _rectTransform.anchoredPosition = _baseAnchoredPos;
            }
        }

        private void InitializeIfNeeded()
        {
            if (_initialized)
                return;

            _rectTransform = GetComponent<RectTransform>();
            _selectable = GetComponent<Selectable>();
            _baseScale = _rectTransform.localScale;
            _baseAnchoredPos = _rectTransform.anchoredPosition;
            _initialized = true;
        }

        private bool IsInteractable()
        {
            return _selectable == null || _selectable.IsInteractable();
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!IsInteractable())
                return;

            _isHovered = true;
            _hoverPhaseOffset = Time.unscaledTime;
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _isHovered = false;
            _isPressed = false;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!IsInteractable())
                return;

            _isPressed = true;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            _isPressed = false;
        }

        private void Update()
        {
            if (!_initialized)
                return;

            if (!IsInteractable())
            {
                _isHovered = false;
                _isPressed = false;
            }

            Vector3 targetScale = _baseScale;
            Vector2 targetPos = _baseAnchoredPos;

            if (_isPressed)
            {
                targetScale = _baseScale * pressScale;
                targetPos = _baseAnchoredPos + new Vector2(0f, pressSinkY);
            }
            else if (_isHovered)
            {
                targetScale = _baseScale * hoverScale;
                float bob = Mathf.Sin((Time.unscaledTime - _hoverPhaseOffset) * hoverFloatSpeed) * hoverFloatAmplitude;
                targetPos = _baseAnchoredPos + new Vector2(0f, hoverLiftY + bob);
            }

            float t = 1f - Mathf.Exp(-smoothSpeed * Time.unscaledDeltaTime);
            _rectTransform.localScale = Vector3.Lerp(_rectTransform.localScale, targetScale, t);
            _rectTransform.anchoredPosition = Vector2.Lerp(_rectTransform.anchoredPosition, targetPos, t);
        }
    }
}
