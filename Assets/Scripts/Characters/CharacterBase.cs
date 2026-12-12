using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Shared 2D platformer movement, smooth gliding acceleration, apex hang gravity, coyote time,
    /// jump buffering, procedural secondary visual motion, and damage base class.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public abstract class CharacterBase : MonoBehaviour
    {
        [Header("Movement & Jump")]
        [SerializeField] protected float moveSpeed = 6f;
        [SerializeField] protected float accelResponse = 8.5f;
        [SerializeField] protected float decelResponse = 6.5f;
        [SerializeField] protected float airControlMultiplier = 0.88f;
        [SerializeField] protected float jumpForce = 11f;
        [SerializeField] protected float apexHangThreshold = 1.6f;
        [SerializeField] protected float apexGravityMultiplier = 0.72f;
        [SerializeField] protected float jumpCutMultiplier = 0.58f;
        [SerializeField] protected float coyoteTime = 0.12f;
        [SerializeField] protected float jumpBufferTime = 0.12f;

        [Header("Ground Detection")]
        [SerializeField] protected LayerMask groundLayer = ~0;
        [SerializeField] protected Vector2 groundCheckOffset = new Vector2(0f, -0.58f);
        [SerializeField] protected Vector2 groundCheckSize = new Vector2(0.75f, 0.16f);

        [Header("Damage & Invulnerability")]
        [SerializeField] protected float invulnerabilityDuration = 1.0f;
        [SerializeField] protected float knockbackHorizontal = 5.5f;
        [SerializeField] protected float knockbackVertical = 5.0f;

        [Header("Visuals & Secondary Motion")]
        [SerializeField] protected bool spriteFacesRightByDefault = true;
        [SerializeField] protected float activeHoverBaseY = 0f;
        [SerializeField] protected float activeHoverBobAmplitude = 0f;
        [SerializeField] protected float activeHoverBobFrequency = 2.6f;
        [SerializeField] protected float idleBreathScaleAmplitude = 0.025f;
        [SerializeField] protected float idleBreathFrequency = 2.8f;
        [SerializeField] protected float activeMoveTiltAngle = 9f;
        [SerializeField] protected float visualTiltSpeed = 10f;
        [SerializeField] protected float visualScaleReturnSpeed = 12f;
        [SerializeField] protected Vector2 jumpStretchScale = new Vector2(0.86f, 1.16f);
        [SerializeField] protected Vector2 landSquashScale = new Vector2(1.16f, 0.85f);

        [Header("Companion Gliding Follow")]
        [SerializeField] protected float companionFollowDistance = 2.0f;
        [SerializeField] protected float companionHoverHeight = 0.85f;
        [SerializeField] protected float companionFollowResponse = 4.6f;
        [SerializeField] protected float companionVelLerp = 7.5f;
        [SerializeField] protected float companionMaxSpeed = 14.5f;
        [SerializeField] protected float companionBobAmplitude = 0.22f;
        [SerializeField] protected float companionBobFrequency = 2.4f;
        [SerializeField] protected float companionMaxLeashDistance = 7.5f;
        [SerializeField] protected float companionTiltAngle = 10f;

        protected Rigidbody2D Rb;
        protected Collider2D Col;
        protected SpriteRenderer Sr;
        protected SpriteSheetAnimator SheetAnimator;
        protected Transform VisualTransform;
        protected float DefaultGravityScale;

        protected float MoveInput;
        protected float CoyoteTimer;
        protected float JumpBufferTimer;
        protected float InvulnerableTimer;
        protected float ExternalControlLockTimer;

        private CharacterBase _followTarget;
        private float _companionHoverPhase;
        private Vector2 _visualScale = Vector2.one;
        private bool _wasGrounded = true;
        private float _lastAirVelocityY;
        private MovingPlatform _currentPlatform;
        private float _jumpSuppressTimer;

        public bool IsControlActive { get; private set; }
        public bool IsCompanionGliding { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsJumpSuppressed => _jumpSuppressTimer > 0f;
        public bool IsEclipseLocked { get; private set; }
        public bool IsFacingRight { get; protected set; } = true;
        public Rigidbody2D Body => Rb;

        public abstract CharacterType GetCharacterType();

        public void SetCompanionTarget(CharacterBase leader) => _followTarget = leader;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<Collider2D>();
            VisualTransform = transform.Find("Visual");
            if (VisualTransform == null) VisualTransform = transform;
            Sr = GetComponentInChildren<SpriteRenderer>();
            SheetAnimator = GetComponentInChildren<SpriteSheetAnimator>();

            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            DefaultGravityScale = Rb.gravityScale;
            _companionHoverPhase = Random.Range(0f, Mathf.PI * 2f);
            _visualScale = Vector2.one;
        }

        public virtual void SetControlActive(bool active)
        {
            IsControlActive = active;
            if (!active)
            {
                MoveInput = 0f;
                JumpBufferTimer = 0f;
                IsCompanionGliding = true;
                _currentPlatform = null;
                if (Rb != null)
                {
                    Rb.gravityScale = 0f;
                    Rb.linearVelocity = new Vector2(Rb.linearVelocity.x * 0.5f, Mathf.Max(0f, Rb.linearVelocity.y * 0.3f));
                }
                if (Col != null)
                {
                    Col.isTrigger = true;
                }
            }
            else
            {
                IsCompanionGliding = false;
                if (Rb != null)
                {
                    Rb.gravityScale = DefaultGravityScale;
                }
                transform.rotation = Quaternion.identity;

                if (Col != null)
                {
                    Collider2D leaderCol = _followTarget != null ? _followTarget.Col : null;
                    for (int step = 0; step < 6; step++)
                    {
                        Collider2D[] overlaps = Physics2D.OverlapCircleAll(transform.position, 0.32f, groundLayer);
                        bool blocked = false;
                        for (int i = 0; i < overlaps.Length; i++)
                        {
                            if (overlaps[i] != Col && overlaps[i] != leaderCol && !overlaps[i].isTrigger)
                            {
                                blocked = true;
                                break;
                            }
                        }
                        if (!blocked) break;
                        transform.position += Vector3.up * 0.25f;
                    }
                    Col.isTrigger = false;
                }
            }
        }

        public virtual void TeleportTo(Vector3 position)
        {
            _currentPlatform = null;
            _jumpSuppressTimer = 0f;
            if (IsEclipseLocked)
            {
                IsEclipseLocked = false;
                ExternalControlLockTimer = 0f;
            }
            Rb.linearVelocity = Vector2.zero;
            transform.position = position;
            _visualScale = Vector2.one;
            if (VisualTransform != null && VisualTransform != transform)
            {
                VisualTransform.localPosition = Vector3.zero;
                VisualTransform.localRotation = Quaternion.identity;
                VisualTransform.localScale = Vector3.one;
            }
        }

        public virtual void TakeDamage(int halfHearts, Vector2 knockbackDir)
        {
            if (InvulnerableTimer > 0f) return;

            InvulnerableTimer = invulnerabilityDuration;
            ExternalControlLockTimer = 0.18f;
            _jumpSuppressTimer = 0.16f;
            _currentPlatform = null;

            float dirX = Mathf.Abs(knockbackDir.x) > 0.05f ? Mathf.Sign(knockbackDir.x) : (IsFacingRight ? -1f : 1f);
            Rb.linearVelocity = new Vector2(dirX * knockbackHorizontal, Mathf.Max(knockbackVertical, knockbackDir.y * knockbackVertical));
            ImpulseVisualScale(new Vector2(0.84f, 1.18f));
            if (GameFeelController.Instance != null)
            {
                GameFeelController.Instance.TriggerImpact(0.28f, 0.20f, 0.045f);
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TakeDamage(halfHearts);
            }
        }

        public void SetEclipseLock(bool locked)
        {
            IsEclipseLocked = locked;
            _currentPlatform = null;
            if (locked)
            {
                MoveInput = 0f;
                JumpBufferTimer = 0f;
                ExternalControlLockTimer = 999f;
                InvulnerableTimer = Mathf.Max(InvulnerableTimer, 1.5f);
                if (Rb != null)
                {
                    Rb.gravityScale = 0f;
                    Rb.linearVelocity = Vector2.zero;
                }
                if (Col != null) Col.isTrigger = true;
            }
            else
            {
                ExternalControlLockTimer = 0f;
                InvulnerableTimer = Mathf.Max(InvulnerableTimer, 0.65f);
                if (Rb != null)
                {
                    Rb.gravityScale = IsCompanionGliding ? 0f : DefaultGravityScale;
                    Rb.linearVelocity = Vector2.zero;
                }
                if (Col != null) Col.isTrigger = IsCompanionGliding;
                ImpulseVisualScale(new Vector2(1.12f, 1.12f));
            }
        }

        public void TriggerEclipseActionPose(float duration = 0.6f)
        {
            if (SheetAnimator != null)
            {
                SheetAnimator.PlayActionOnce(duration);
            }
            ImpulseVisualScale(new Vector2(1.22f, 1.22f));
        }

        protected void ImpulseVisualScale(Vector2 scale)
        {
            _visualScale = scale;
        }

        protected virtual void Update()
        {
            _jumpSuppressTimer = Mathf.Max(0f, _jumpSuppressTimer - Time.deltaTime);
            UpdateGroundCheck();
            float platformVelY = _currentPlatform != null ? _currentPlatform.PlatformVelocity.y : 0f;
            if (!_wasGrounded && IsGrounded && (_lastAirVelocityY - platformVelY) < -2.2f)
            {
                ImpulseVisualScale(landSquashScale);
                if (SheetAnimator != null)
                {
                    SheetAnimator.TriggerLandPose(0.11f);
                }
            }
            if (!IsGrounded && Rb != null)
            {
                _lastAirVelocityY = Rb.linearVelocity.y;
            }
            else if (IsGrounded)
            {
                _lastAirVelocityY = 0f;
            }
            _wasGrounded = IsGrounded;

            UpdateInvulnerabilityVisuals();

            if (ExternalControlLockTimer > 0f)
                ExternalControlLockTimer -= Time.deltaTime;

            if (IsControlActive && !IsEclipseLocked && GameInput.Instance != null)
            {
                MoveInput = GameInput.Instance.Horizontal;

                if (GameInput.Instance.JumpPressed)
                    JumpBufferTimer = jumpBufferTime;
                else
                    JumpBufferTimer -= Time.deltaTime;

                if (GameInput.Instance.AbilityPressed)
                    OnAbilityPressed();

                if (GameInput.Instance.DashPressed)
                    OnDashPressed();

                HandleActiveUpdate();
            }
            else
            {
                MoveInput = 0f;
                JumpBufferTimer = 0f;
            }

            UpdateFacing();
            UpdateVisualMotion();
            UpdateAnimations();
        }

        protected virtual void FixedUpdate()
        {
            if (IsEclipseLocked)
            {
                if (Rb != null) Rb.linearVelocity = Vector2.zero;
                return;
            }

            if (IsControlActive)
            {
                HandleActiveFixedUpdate();
            }
            else if (IsCompanionGliding && _followTarget != null)
            {
                float leaderFacing = _followTarget.IsFacingRight ? 1f : -1f;
                Vector2 leaderPos = _followTarget.Body != null
                    ? _followTarget.Body.position
                    : (Vector2)_followTarget.transform.position;

                float bob = Mathf.Sin(Time.time * companionBobFrequency + _companionHoverPhase) * companionBobAmplitude;
                Vector2 desiredPos = leaderPos + new Vector2(-leaderFacing * companionFollowDistance, companionHoverHeight + bob);
                desiredPos.y = Mathf.Max(desiredPos.y, leaderPos.y + 0.35f);

                Vector2 toTarget = desiredPos - Rb.position;
                Vector2 desiredVel = Vector2.ClampMagnitude(toTarget * companionFollowResponse, companionMaxSpeed);
                Rb.linearVelocity = Vector2.Lerp(Rb.linearVelocity, desiredVel, 1f - Mathf.Exp(-companionVelLerp * Time.fixedDeltaTime));

                Vector2 fromLeader = Rb.position - leaderPos;
                if (fromLeader.magnitude > companionMaxLeashDistance)
                {
                    Rb.position = leaderPos + fromLeader.normalized * companionMaxLeashDistance;
                }
            }
            else
            {
                // Fallback when no leader is assigned: smoothly settle horizontally.
                float nextX = Mathf.Lerp(Rb.linearVelocity.x, 0f, 1f - Mathf.Exp(-decelResponse * Time.fixedDeltaTime));
                Rb.linearVelocity = new Vector2(nextX, Rb.linearVelocity.y);
            }
        }

        protected virtual void HandleActiveUpdate() { }

        protected virtual void HandleActiveFixedUpdate()
        {
            if (ExternalControlLockTimer <= 0f)
            {
                float targetX = MoveInput * moveSpeed;
                float response = Mathf.Abs(targetX) > 0.01f ? accelResponse : decelResponse;
                if (!IsGrounded) response *= airControlMultiplier;
                float nextX = Mathf.Lerp(Rb.linearVelocity.x, targetX, 1f - Mathf.Exp(-response * Time.fixedDeltaTime));
                Rb.linearVelocity = new Vector2(nextX, Rb.linearVelocity.y);
            }

            UpdateAirGravity();

            if (IsGrounded && _currentPlatform != null && !IsJumpSuppressed && Rb != null)
            {
                if (Rb.linearVelocity.y > _currentPlatform.PlatformVelocity.y + 0.1f)
                {
                    Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, _currentPlatform.PlatformVelocity.y);
                }
            }

            if (JumpBufferTimer > 0f && CoyoteTimer > 0f)
            {
                PerformJump();
                JumpBufferTimer = 0f;
                CoyoteTimer = 0f;
            }
        }

        protected virtual void UpdateAirGravity()
        {
            if (!IsControlActive || IsCompanionGliding || ExternalControlLockTimer > 0f || Rb == null)
                return;

            if (IsGrounded)
            {
                Rb.gravityScale = DefaultGravityScale;
                return;
            }

            if (Mathf.Abs(Rb.linearVelocity.y) < apexHangThreshold)
            {
                Rb.gravityScale = DefaultGravityScale * apexGravityMultiplier;
            }
            else
            {
                bool jumpHeld = GameInput.Instance != null && GameInput.Instance.JumpHeld;
                if (!jumpHeld && Rb.linearVelocity.y > 2.8f)
                    Rb.gravityScale = DefaultGravityScale / Mathf.Max(0.25f, jumpCutMultiplier);
                else
                    Rb.gravityScale = DefaultGravityScale;
            }
        }

        protected virtual void PerformJump()
        {
            _jumpSuppressTimer = 0.14f;
            _currentPlatform = null;
            IsGrounded = false;
            Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, jumpForce);
            ImpulseVisualScale(jumpStretchScale);
        }

        protected virtual void OnAbilityPressed() { }
        protected virtual void OnDashPressed() { }

        private void UpdateGroundCheck()
        {
            if (_jumpSuppressTimer > 0f)
            {
                IsGrounded = false;
                _currentPlatform = null;
                CoyoteTimer = Mathf.Max(0f, CoyoteTimer - Time.deltaTime);
                return;
            }

            float boxHeight = _currentPlatform != null ? 0.22f : 0.16f;
            float footY;
            Vector2 center;
            Vector2 size;
            if (Col != null)
            {
                footY = Col.bounds.min.y;
                center = new Vector2(Col.bounds.center.x, footY - 0.04f);
                size = new Vector2(Mathf.Max(0.25f, Col.bounds.size.x * 0.56f), boxHeight);
            }
            else
            {
                center = (Vector2)transform.position + groundCheckOffset;
                size = new Vector2(groundCheckSize.x, boxHeight);
                footY = center.y + size.y * 0.5f;
            }

            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, groundLayer);
            bool grounded = false;
            MovingPlatform foundPlatform = null;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == Col || hit.isTrigger)
                    continue;

                if (hit is EdgeCollider2D)
                {
                    Vector2 closest = hit.ClosestPoint(center);
                    if (closest.y <= footY + 0.28f && Mathf.Abs(closest.x - center.x) <= size.x * 0.72f)
                    {
                        grounded = true;
                        foundPlatform = hit.GetComponent<MovingPlatform>();
                        if (foundPlatform == null) foundPlatform = hit.GetComponentInParent<MovingPlatform>();
                        break;
                    }
                    continue;
                }

                // Reject vertical walls / barriers whose top is high above the character's feet.
                if (hit.bounds.max.y > footY + 0.34f)
                    continue;

                grounded = true;
                foundPlatform = hit.GetComponent<MovingPlatform>();
                if (foundPlatform == null) foundPlatform = hit.GetComponentInParent<MovingPlatform>();
                break;
            }

            if (grounded && Rb != null)
            {
                float refVelY = foundPlatform != null ? foundPlatform.PlatformVelocity.y : 0f;
                if ((Rb.linearVelocity.y - refVelY) > 1.8f)
                {
                    grounded = false;
                    foundPlatform = null;
                }
            }

            _currentPlatform = grounded ? foundPlatform : null;
            IsGrounded = grounded;
            CoyoteTimer = grounded ? coyoteTime : Mathf.Max(0f, CoyoteTimer - Time.deltaTime);
        }

        private void UpdateFacing()
        {
            if (IsCompanionGliding && _followTarget != null)
            {
                if (Mathf.Abs(Rb.linearVelocity.x) > 0.35f)
                {
                    IsFacingRight = Rb.linearVelocity.x > 0f;
                }
                else
                {
                    IsFacingRight = _followTarget.IsFacingRight;
                }
            }
            else if (Mathf.Abs(MoveInput) > 0.08f)
            {
                IsFacingRight = MoveInput > 0f;
            }

            if (Sr != null)
            {
                Sr.flipX = spriteFacesRightByDefault ? !IsFacingRight : IsFacingRight;
            }
        }

        private void UpdateVisualMotion()
        {
            transform.rotation = Quaternion.identity;

            float maxTilt = IsCompanionGliding ? companionTiltAngle : activeMoveTiltAngle;
            float speedNorm = Mathf.Clamp(Rb.linearVelocity.x / Mathf.Max(1f, moveSpeed), -1.4f, 1.4f);
            float targetTilt = Mathf.Clamp(-speedNorm * maxTilt, -maxTilt, maxTilt);
            float tiltT = 1f - Mathf.Exp(-visualTiltSpeed * Time.deltaTime);

            Transform targetTf = VisualTransform != null ? VisualTransform : transform;
            if (targetTf == transform)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, targetTilt), tiltT);
                return;
            }

            targetTf.localRotation = Quaternion.Lerp(targetTf.localRotation, Quaternion.Euler(0f, 0f, targetTilt), tiltT);

            Vector3 desiredLocalPos = Vector3.zero;
            if (IsControlActive && activeHoverBobAmplitude > 0f)
            {
                float bobBoost = !IsGrounded ? 1.25f : (Mathf.Abs(Rb.linearVelocity.x) > 0.4f ? 1.1f : 1f);
                float bob = Mathf.Sin(Time.time * activeHoverBobFrequency + _companionHoverPhase) * activeHoverBobAmplitude * bobBoost;
                desiredLocalPos = new Vector3(0f, activeHoverBaseY + bob, 0f);
            }
            targetTf.localPosition = Vector3.Lerp(targetTf.localPosition, desiredLocalPos, 1f - Mathf.Exp(-8f * Time.deltaTime));

            float breath = Mathf.Sin(Time.time * idleBreathFrequency + _companionHoverPhase) * idleBreathScaleAmplitude;
            Vector2 restScale = new Vector2(1f - breath * 0.5f, 1f + breath);
            _visualScale = Vector2.Lerp(_visualScale, restScale, 1f - Mathf.Exp(-visualScaleReturnSpeed * Time.deltaTime));
            targetTf.localScale = new Vector3(_visualScale.x, _visualScale.y, 1f);
        }

        private void UpdateInvulnerabilityVisuals()
        {
            if (InvulnerableTimer > 0f)
            {
                InvulnerableTimer -= Time.deltaTime;
                if (Sr != null)
                {
                    float flash = Mathf.PingPong(Time.time * 14f, 1f);
                    Sr.color = Color.Lerp(new Color(1f, 0.55f, 0.55f, 0.55f), Color.white, flash);
                }
            }
            else if (Sr != null && Sr.color != Color.white)
            {
                Sr.color = Color.white;
            }
        }

        protected virtual void UpdateAnimations()
        {
            if (SheetAnimator == null) return;

            float absVx = Mathf.Abs(Rb.linearVelocity.x);
            float relVelY = Rb.linearVelocity.y - (_currentPlatform != null ? _currentPlatform.PlatformVelocity.y : 0f);
            SheetAnimator.UpdateParameters(absVx, IsGrounded, relVelY);

            if (!IsControlActive)
            {
                if (IsCompanionGliding)
                {
                    SheetAnimator.PlayState(Rb.linearVelocity.magnitude > 0.9f
                        ? SpriteSheetAnimator.AnimState.Move
                        : SpriteSheetAnimator.AnimState.Idle);
                }
                else
                {
                    SheetAnimator.PlayState(SpriteSheetAnimator.AnimState.Idle);
                }
                return;
            }

            if (!IsGrounded)
            {
                SheetAnimator.PlayState(SpriteSheetAnimator.AnimState.Jump);
            }
            else if (absVx > 0.35f)
            {
                SheetAnimator.PlayState(SpriteSheetAnimator.AnimState.Move);
            }
            else
            {
                SheetAnimator.PlayState(SpriteSheetAnimator.AnimState.Idle);
            }
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Vector2 center = Col != null
                ? new Vector2(Col.bounds.center.x, Col.bounds.min.y - 0.03f)
                : (Vector2)transform.position + groundCheckOffset;
            Vector2 size = Col != null
                ? new Vector2(Mathf.Max(0.25f, Col.bounds.size.x * 0.56f), 0.14f)
                : groundCheckSize;
            Gizmos.DrawWireCube(center, size);
        }
    }
}
