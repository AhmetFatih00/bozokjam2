using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Frame-by-frame sprite sheet player for watercolor 2D strips with speed-scaled gliding loops,
    /// velocity-driven jump/apex/glide phases, and soft landing poses.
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
        [SerializeField] private float idleFps = 10f;
        [SerializeField] private float moveFps = 13f;
        [SerializeField] private float jumpFps = 11f;
        [SerializeField] private float actionFps = 12f;

        [Header("Optional Unity Animator Sync")]
        [SerializeField] private Animator optionalAnimator;

        private SpriteRenderer _spriteRenderer;
        private AnimState _currentState = AnimState.Idle;
        private int _frameIndex;
        private float _timer;
        private float _actionLockUntil;
        private float _landPoseUntil;
        private float _absHorizontalSpeed;
        private float _velocityY;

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

            if (state == AnimState.Jump || state == AnimState.Action)
                _landPoseUntil = 0f;

            if (_currentState == state) return;
            _currentState = state;
            _frameIndex = 0;
            _timer = 0f;
            ApplyCurrentFrame();
        }

        public void PlayActionOnce(float minDuration = 0.4f)
        {
            _landPoseUntil = 0f;
            _actionLockUntil = Time.time + minDuration;
            _currentState = AnimState.Action;
            _frameIndex = 0;
            _timer = 0f;
            ApplyCurrentFrame();
        }

        public void TriggerLandPose(float duration = 0.11f)
        {
            if (_currentState == AnimState.Action || _currentState == AnimState.Jump)
                return;
            if (jumpFrames == null || jumpFrames.Length == 0)
                return;

            _landPoseUntil = Time.time + duration;
            ApplyCurrentFrame();
        }

        public void UpdateParameters(float absHorizontalSpeed, bool isGrounded, float velocityY)
        {
            _absHorizontalSpeed = absHorizontalSpeed;
            _velocityY = velocityY;

            if (optionalAnimator == null || optionalAnimator.runtimeAnimatorController == null)
                return;

            optionalAnimator.SetFloat(HashSpeed, absHorizontalSpeed);
            optionalAnimator.SetBool(HashGrounded, isGrounded);
            optionalAnimator.SetFloat(HashVelY, velocityY);
        }

        private void Update()
        {
            if (Time.time < _landPoseUntil && _currentState != AnimState.Action && _currentState != AnimState.Jump)
            {
                if (jumpFrames != null && jumpFrames.Length > 0 && _spriteRenderer != null)
                {
                    _spriteRenderer.sprite = jumpFrames[jumpFrames.Length - 1];
                    return;
                }
            }
            else if (_landPoseUntil > 0f && Time.time >= _landPoseUntil)
            {
                _landPoseUntil = 0f;
                ApplyCurrentFrame();
            }

            Sprite[] activeFrames = ResolveFrames(_currentState);
            if (activeFrames == null || activeFrames.Length == 0)
                return;

            float fps = GetEffectiveFps(_currentState);
            if (fps <= 0f) return;

            if (_currentState == AnimState.Jump && activeFrames.Length >= 5)
            {
                GetJumpPhaseRange(activeFrames.Length, out int rangeStart, out int rangeEnd);
                if (_frameIndex < rangeStart || _frameIndex > rangeEnd)
                {
                    _frameIndex = rangeStart;
                    _timer = 0f;
                    ApplyCurrentFrame();
                }

                _timer += Time.deltaTime;
                float jumpFrameTime = 1f / fps;
                if (_timer >= jumpFrameTime)
                {
                    _timer -= jumpFrameTime;
                    int span = rangeEnd - rangeStart + 1;
                    _frameIndex = span > 1
                        ? rangeStart + ((_frameIndex - rangeStart + 1) % span)
                        : rangeStart;
                    ApplyCurrentFrame();
                }
                return;
            }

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

        private void GetJumpPhaseRange(int frameCount, out int start, out int end)
        {
            if (_velocityY > 2.0f)
            {
                start = 0;
                end = 1;
            }
            else if (_velocityY >= -1.5f)
            {
                start = 2;
                end = frameCount >= 8 ? 3 : 2;
            }
            else
            {
                if (frameCount >= 8)
                {
                    start = 4;
                    end = 6;
                }
                else
                {
                    start = 3;
                    end = 3;
                }
            }

            start = Mathf.Clamp(start, 0, frameCount - 1);
            end = Mathf.Clamp(end, start, frameCount - 1);
        }

        private void ApplyCurrentFrame()
        {
            if (_spriteRenderer == null) return;
            if (Time.time < _landPoseUntil && _currentState != AnimState.Action && _currentState != AnimState.Jump &&
                jumpFrames != null && jumpFrames.Length > 0)
            {
                _spriteRenderer.sprite = jumpFrames[jumpFrames.Length - 1];
                return;
            }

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

        private float GetEffectiveFps(AnimState state)
        {
            switch (state)
            {
                case AnimState.Move:
                    return moveFps * Mathf.Lerp(0.75f, 1.30f, Mathf.Clamp01(_absHorizontalSpeed / 7.5f));
                case AnimState.Jump:
                    return jumpFps;
                case AnimState.Action:
                    return actionFps;
                default:
                    return idleFps;
            }
        }
    }
}
