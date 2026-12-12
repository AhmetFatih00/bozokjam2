using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Smoothly follows the currently active character (Luma or Nox) with directional look-ahead,
    /// viewport-aware level bounds clamping, and clean switching between spirits.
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
        private Vector3 _velocity;
        private float _currentLookAhead;
        private float _switchTimer;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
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
            transform.position = ClampToBounds(targetPos);
            _velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (characterSwitcher == null || characterSwitcher.ActiveCharacter == null)
                return;

            CharacterBase target = characterSwitcher.ActiveCharacter;
            float desiredLookAhead = target.IsFacingRight ? lookAheadX : -lookAheadX;
            _currentLookAhead = Mathf.Lerp(_currentLookAhead, desiredLookAhead, lookAheadSmooth * Time.deltaTime);

            Vector3 targetPos = target.transform.position + followOffset + new Vector3(_currentLookAhead, 0f, 0f);
            targetPos.z = followOffset.z;
            targetPos = ClampToBounds(targetPos);

            float activeSmooth = _switchTimer > 0f ? switchSmoothTime : smoothTime;
            if (_switchTimer > 0f) _switchTimer -= Time.deltaTime;

            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref _velocity, activeSmooth);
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
