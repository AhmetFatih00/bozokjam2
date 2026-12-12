using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Shared 2D platformer movement, grounding, coyote time, jump buffering, and damage base class
    /// inherited by LumaController and NoxController.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(SpriteRenderer))]
    public abstract class CharacterBase : MonoBehaviour
    {
        [Header("Movement & Jump")]
        [SerializeField] protected float moveSpeed = 6f;
        [SerializeField] protected float acceleration = 45f;
        [SerializeField] protected float deceleration = 55f;
        [SerializeField] protected float jumpForce = 11f;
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

        [Header("Visuals")]
        [SerializeField] protected bool spriteFacesRightByDefault = true;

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
        protected float DefaultGravityScale;

        protected float MoveInput;
        protected float CoyoteTimer;
        protected float JumpBufferTimer;
        protected float InvulnerableTimer;
        protected float ExternalControlLockTimer;

        private CharacterBase _followTarget;
        private float _companionHoverPhase;

        public bool IsControlActive { get; private set; }
        public bool IsCompanionGliding { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsFacingRight { get; protected set; } = true;
        public Rigidbody2D Body => Rb;

        public abstract CharacterType GetCharacterType();

        public void SetCompanionTarget(CharacterBase leader) => _followTarget = leader;

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<Collider2D>();
            Sr = GetComponent<SpriteRenderer>();
            SheetAnimator = GetComponent<SpriteSheetAnimator>();

            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            DefaultGravityScale = Rb.gravityScale;
            _companionHoverPhase = Random.Range(0f, Mathf.PI * 2f);
        }

        public virtual void SetControlActive(bool active)
        {
            IsControlActive = active;
            if (!active)
            {
                MoveInput = 0f;
                JumpBufferTimer = 0f;
                IsCompanionGliding = true;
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
            Rb.linearVelocity = Vector2.zero;
            transform.position = position;
        }

        public virtual void TakeDamage(int halfHearts, Vector2 knockbackDir)
        {
            if (InvulnerableTimer > 0f) return;

            InvulnerableTimer = invulnerabilityDuration;
            ExternalControlLockTimer = 0.18f;

            float dirX = Mathf.Abs(knockbackDir.x) > 0.05f ? Mathf.Sign(knockbackDir.x) : (IsFacingRight ? -1f : 1f);
            Rb.linearVelocity = new Vector2(dirX * knockbackHorizontal, Mathf.Max(knockbackVertical, knockbackDir.y * knockbackVertical));

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TakeDamage(halfHearts);
            }
        }

        protected virtual void Update()
        {
            UpdateGroundCheck();
            UpdateInvulnerabilityVisuals();

            if (ExternalControlLockTimer > 0f)
                ExternalControlLockTimer -= Time.deltaTime;

            if (IsControlActive && GameInput.Instance != null)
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
            UpdateCompanionTilt();
            UpdateAnimations();
        }

        protected virtual void FixedUpdate()
        {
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
                // Fallback when no leader is assigned: gently settle horizontally.
                float nextX = Mathf.MoveTowards(Rb.linearVelocity.x, 0f, deceleration * Time.fixedDeltaTime);
                Rb.linearVelocity = new Vector2(nextX, Rb.linearVelocity.y);
            }
        }

        protected virtual void HandleActiveUpdate() { }

        protected virtual void HandleActiveFixedUpdate()
        {
            if (ExternalControlLockTimer <= 0f)
            {
                float targetX = MoveInput * moveSpeed;
                float rate = Mathf.Abs(targetX) > 0.01f ? acceleration : deceleration;
                float nextX = Mathf.MoveTowards(Rb.linearVelocity.x, targetX, rate * Time.fixedDeltaTime);
                Rb.linearVelocity = new Vector2(nextX, Rb.linearVelocity.y);
            }

            if (JumpBufferTimer > 0f && CoyoteTimer > 0f)
            {
                PerformJump();
                JumpBufferTimer = 0f;
                CoyoteTimer = 0f;
            }
        }

        protected virtual void PerformJump()
        {
            IsGrounded = false;
            Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, jumpForce);
        }

        protected virtual void OnAbilityPressed() { }
        protected virtual void OnDashPressed() { }

        private void UpdateGroundCheck()
        {
            if (Rb != null && Rb.linearVelocity.y > 0.35f)
            {
                IsGrounded = false;
                CoyoteTimer = Mathf.Max(0f, CoyoteTimer - Time.deltaTime);
                return;
            }

            float footY;
            Vector2 center;
            Vector2 size;
            if (Col != null)
            {
                footY = Col.bounds.min.y;
                center = new Vector2(Col.bounds.center.x, footY - 0.03f);
                size = new Vector2(Mathf.Max(0.25f, Col.bounds.size.x * 0.56f), 0.14f);
            }
            else
            {
                center = (Vector2)transform.position + groundCheckOffset;
                size = groundCheckSize;
                footY = center.y + size.y * 0.5f;
            }

            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, groundLayer);
            bool grounded = false;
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
                        break;
                    }
                    continue;
                }

                // Reject vertical walls / barriers whose top is high above the character's feet.
                if (hit.bounds.max.y > footY + 0.34f)
                    continue;

                grounded = true;
                break;
            }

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

        private void UpdateCompanionTilt()
        {
            if (IsCompanionGliding && _followTarget != null)
            {
                float tilt = Mathf.Clamp(-Rb.linearVelocity.x * 1.1f, -companionTiltAngle, companionTiltAngle);
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.Euler(0f, 0f, tilt), 10f * Time.deltaTime);
            }
            else if (IsControlActive)
            {
                transform.rotation = Quaternion.Lerp(transform.rotation, Quaternion.identity, 14f * Time.deltaTime);
            }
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
            SheetAnimator.UpdateParameters(absVx, IsGrounded, Rb.linearVelocity.y);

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
            Vector2 center = (Vector2)transform.position + groundCheckOffset;
            Gizmos.DrawWireCube(center, groundCheckSize);
        }
    }
}
