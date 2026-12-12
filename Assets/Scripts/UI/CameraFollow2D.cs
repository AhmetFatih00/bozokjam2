using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Smoothly follows the currently active character (Luma or Nox) with directional look-ahead,
    /// viewport-aware level bounds clamping, Perlin micro-shake, and clean switching between spirits.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 1.55f, -10f);

        [Header("Smoothing & Look-Ahead")]
        [SerializeField] private float smoothTime = 0.18f;
        [SerializeField] private float switchSmoothTime = 0.35f;
        [SerializeField] private float lookAheadX = 1.6f;
        [SerializeField] private float lookAheadSmooth = 4f;

        [Header("Level Bounds")]
        [SerializeField] private bool useBounds = true;
        [SerializeField] private bool clampToViewportExtents = true;
        [SerializeField] private Vector2 minBounds = new Vector2(-14.5f, -3.2f);
        [SerializeField] private Vector2 maxBounds = new Vector2(65.5f, 10.5f);

        private Camera _cam;
        private Vector3 _basePosition;
        private Vector3 _velocity;
        private float _currentLookAhead;
        private float _switchTimer;
        private float _shakeIntensity;
        private float _shakeTimer;
        private float _shakeDuration;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
            _basePosition = transform.position;
        }

        private void OnEnable()
        {
            if (characterSwitcher != null)
            {
                characterSwitcher.OnActiveCharacterChanged += HandleCharacterChanged;
            }
        }

        private void OnDisable()
        {
            if (characterSwitcher != null)
            {
                characterSwitcher.OnActiveCharacterChanged -= HandleCharacterChanged;
            }
        }

        private void Start()
        {
            SnapToActiveCharacter();
        }

        private void HandleCharacterChanged(CharacterBase active)
        {
            _switchTimer = 0.5f;
        }

        public void AddShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeDuration = Mathf.Max(_shakeDuration, duration);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void SnapToActiveCharacter()
        {
            if (characterSwitcher == null) return;
            CharacterBase target = characterSwitcher.ActiveCharacter != null
                ? characterSwitcher.ActiveCharacter
                : (CharacterBase)characterSwitcher.Luma;
            if (target == null) return;

            _currentLookAhead = target.IsFacingRight ? lookAheadX : -lookAheadX;
            Vector3 targetPos = target.transform.position + followOffset + new Vector3(_currentLookAhead, 0f, 0f);
            targetPos.z = followOffset.z;
            _basePosition = ClampToBounds(targetPos);
            transform.position = _basePosition;
            _velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (characterSwitcher != null && characterSwitcher.ActiveCharacter != null)
            {
                CharacterBase target = characterSwitcher.ActiveCharacter;
                float desiredLookAhead = target.IsFacingRight ? lookAheadX : -lookAheadX;
                _currentLookAhead = Mathf.Lerp(_currentLookAhead, desiredLookAhead, lookAheadSmooth * Time.deltaTime);

                Vector3 targetPos = target.transform.position + followOffset + new Vector3(_currentLookAhead, 0f, 0f);
                targetPos.z = followOffset.z;
                targetPos = ClampToBounds(targetPos);

                float activeSmooth = _switchTimer > 0f ? switchSmoothTime : smoothTime;
                if (_switchTimer > 0f) _switchTimer -= Time.deltaTime;

                _basePosition = Vector3.SmoothDamp(_basePosition, targetPos, ref _velocity, activeSmooth);
            }

            Vector3 shakeOffset = Vector3.zero;
            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float damping = _shakeDuration > 0.001f ? Mathf.Clamp01(_shakeTimer / _shakeDuration) : 0f;
                float t = Time.unscaledTime * 34f;
                float ox = (Mathf.PerlinNoise(t, 1.7f) - 0.5f) * 2f;
                float oy = (Mathf.PerlinNoise(9.3f, t) - 0.5f) * 2f;
                shakeOffset = new Vector3(ox, oy, 0f) * (_shakeIntensity * damping);
                if (_shakeTimer <= 0f)
                {
                    _shakeIntensity = 0f;
                    _shakeDuration = 0f;
                }
            }

            transform.position = _basePosition + shakeOffset;
        }

        private Vector3 ClampToBounds(Vector3 targetPos)
        {
            if (!useBounds) return targetPos;

            float minX = minBounds.x;
            float maxX = maxBounds.x;
            float minY = minBounds.y;
            float maxY = maxBounds.y;

            if (clampToViewportExtents && _cam != null && _cam.orthographic)
            {
                float halfH = _cam.orthographicSize;
                float halfW = halfH * _cam.aspect;
                minX += halfW;
                maxX -= halfW;
                minY += halfH;
                maxY -= halfH;
            }

            targetPos.x = minX <= maxX ? Mathf.Clamp(targetPos.x, minX, maxX) : (minX + maxX) * 0.5f;
            targetPos.y = minY <= maxY ? Mathf.Clamp(targetPos.y, minY, maxY) : (minY + maxY) * 0.5f;
            return targetPos;
        }
    }
}
