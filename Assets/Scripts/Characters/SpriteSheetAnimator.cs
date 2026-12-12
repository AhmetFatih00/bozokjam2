using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Lightweight frame-by-frame sprite sheet player for watercolor 2D strips.
    /// Automatically falls back to available strips if optional animation frames are not assigned yet.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteSheetAnimator : MonoBehaviour
    {
        public enum AnimState
        {
            Idle,
            Move,
            Jump,
            Action
        }

        [Header("Sprite Frames")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] moveFrames;
        [SerializeField] private Sprite[] jumpFrames;
        [SerializeField] private Sprite[] actionFrames;

        [Header("Playback Settings")]
        [SerializeField] private float idleFps = 6f;
        [SerializeField] private float moveFps = 10f;
        [SerializeField] private float jumpFps = 10f;
        [SerializeField] private float actionFps = 12f;

        [Header("Optional Unity Animator Sync")]
        [SerializeField] private Animator optionalAnimator;

        private SpriteRenderer _spriteRenderer;
        private AnimState _currentState = AnimState.Idle;
        private int _frameIndex;
        private float _timer;
        private float _actionLockUntil;

        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashGrounded = Animator.StringToHash("IsGrounded");
        private static readonly int HashVelY = Animator.StringToHash("VelocityY");

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void SetFrames(Sprite[] idle, Sprite[] move, Sprite[] jump, Sprite[] action)
        {
            idleFrames = idle;
            moveFrames = move;
            jumpFrames = jump;
            actionFrames = action;
            ApplyCurrentFrame();
        }

        public void PlayState(AnimState state)
        {
            if (Time.time < _actionLockUntil && state != AnimState.Action)
                return;

            if (_currentState == state) return;
            _currentState = state;
            _frameIndex = 0;
            _timer = 0f;
            ApplyCurrentFrame();
        }

        public void PlayActionOnce(float minDuration = 0.4f)
        {
            _actionLockUntil = Time.time + minDuration;
            _currentState = AnimState.Action;
            _frameIndex = 0;
            _timer = 0f;
            ApplyCurrentFrame();
        }

        public void UpdateParameters(float absHorizontalSpeed, bool isGrounded, float velocityY)
        {
            if (optionalAnimator == null || optionalAnimator.runtimeAnimatorController == null)
                return;

            optionalAnimator.SetFloat(HashSpeed, absHorizontalSpeed);
            optionalAnimator.SetBool(HashGrounded, isGrounded);
            optionalAnimator.SetFloat(HashVelY, velocityY);
        }

        private void Update()
        {
            Sprite[] activeFrames = ResolveFrames(_currentState);
            if (activeFrames == null || activeFrames.Length == 0)
                return;

            float fps = GetFps(_currentState);
            if (fps <= 0f) return;

            _timer += Time.deltaTime;
            float frameTime = 1f / fps;
            if (_timer >= frameTime)
            {
                _timer -= frameTime;
                if (_currentState == AnimState.Action)
                {
                    if (_frameIndex < activeFrames.Length - 1)
                        _frameIndex++;
                }
                else
                {
                    _frameIndex = (_frameIndex + 1) % activeFrames.Length;
                }
                ApplyCurrentFrame();
            }
        }

        private void ApplyCurrentFrame()
        {
            if (_spriteRenderer == null) return;
            Sprite[] frames = ResolveFrames(_currentState);
            if (frames != null && frames.Length > 0)
            {
                _spriteRenderer.sprite = frames[Mathf.Clamp(_frameIndex, 0, frames.Length - 1)];
            }
        }

        private Sprite[] ResolveFrames(AnimState state)
        {
            switch (state)
            {
                case AnimState.Action:
                    if (actionFrames != null && actionFrames.Length > 0) return actionFrames;
                    break;
                case AnimState.Jump:
                    if (jumpFrames != null && jumpFrames.Length > 0) return jumpFrames;
                    break;
                case AnimState.Move:
                    if (moveFrames != null && moveFrames.Length > 0) return moveFrames;
                    break;
                case AnimState.Idle:
                    if (idleFrames != null && idleFrames.Length > 0) return idleFrames;
                    break;
            }

            if (idleFrames != null && idleFrames.Length > 0) return idleFrames;
            if (moveFrames != null && moveFrames.Length > 0) return moveFrames;
            if (jumpFrames != null && jumpFrames.Length > 0) return jumpFrames;
            return actionFrames;
        }

        private float GetFps(AnimState state)
        {
            switch (state)
            {
                case AnimState.Move: return moveFps;
                case AnimState.Jump: return jumpFps;
                case AnimState.Action: return actionFps;
                default: return idleFps;
            }
        }
    }
}
