using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Smoothly follows the currently active character (Luma or Nox) with directional look-ahead
    /// and glides cleanly between spirits when switching.
    /// </summary>
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Vector3 followOffset = new Vector3(0f, 1.15f, -10f);

        [Header("Smoothing & Look-Ahead")]
        [SerializeField] private float smoothTime = 0.22f;
        [SerializeField] private float switchSmoothTime = 0.35f;
        [SerializeField] private float lookAheadX = 1.4f;
        [SerializeField] private float lookAheadSmooth = 4f;

        [Header("Optional Level Bounds")]
        [SerializeField] private bool useBounds;
        [SerializeField] private Vector2 minBounds = new Vector2(-10f, -6f);
        [SerializeField] private Vector2 maxBounds = new Vector2(60f, 12f);

        private Vector3 _velocity;
        private float _currentLookAhead;
        private float _switchTimer;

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

        private void HandleCharacterChanged(CharacterBase active)
        {
            _switchTimer = 0.5f;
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

            if (useBounds)
            {
                targetPos.x = Mathf.Clamp(targetPos.x, minBounds.x, maxBounds.x);
                targetPos.y = Mathf.Clamp(targetPos.y, minBounds.y, maxBounds.y);
            }

            float activeSmooth = _switchTimer > 0f ? switchSmoothTime : smoothTime;
            if (_switchTimer > 0f) _switchTimer -= Time.deltaTime;

            transform.position = Vector3.SmoothDamp(transform.position, targetPos, ref _velocity, activeSmooth);
        }
    }
}
