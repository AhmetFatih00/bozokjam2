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

        protected Rigidbody2D Rb;
        protected Collider2D Col;
        protected SpriteRenderer Sr;
        protected SpriteSheetAnimator SheetAnimator;

        protected float MoveInput;
        protected float CoyoteTimer;
        protected float JumpBufferTimer;
        protected float InvulnerableTimer;
        protected float ExternalControlLockTimer;

        public bool IsControlActive { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsFacingRight { get; protected set; } = true;
        public Rigidbody2D Body => Rb;

        public abstract CharacterType GetCharacterType();

        protected virtual void Awake()
        {
            Rb = GetComponent<Rigidbody2D>();
            Col = GetComponent<Collider2D>();
            Sr = GetComponent<SpriteRenderer>();
            SheetAnimator = GetComponent<SpriteSheetAnimator>();

            Rb.freezeRotation = true;
            Rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        public virtual void SetControlActive(bool active)
        {
            IsControlActive = active;
            if (!active)
            {
                MoveInput = 0f;
                JumpBufferTimer = 0f;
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
            UpdateAnimations();
        }

        protected virtual void FixedUpdate()
        {
            if (IsControlActive)
            {
                HandleActiveFixedUpdate();
            }
            else
            {
                // Inactive character remains grounded under gravity and gently settles horizontally.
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
            Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, jumpForce);
        }

        protected virtual void OnAbilityPressed() { }
        protected virtual void OnDashPressed() { }

        private void UpdateGroundCheck()
        {
            Vector2 center = (Vector2)transform.position + groundCheckOffset;
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, groundCheckSize, 0f, groundLayer);
            bool grounded = false;
            for (int i = 0; i < hits.Length; i++)
            {
                if (hits[i] != Col && !hits[i].isTrigger)
                {
                    grounded = true;
                    break;
                }
            }

            IsGrounded = grounded;
            CoyoteTimer = grounded ? coyoteTime : Mathf.Max(0f, CoyoteTimer - Time.deltaTime);
        }

        private void UpdateFacing()
        {
            if (Mathf.Abs(MoveInput) > 0.08f)
            {
                IsFacingRight = MoveInput > 0f;
            }

            if (Sr != null)
            {
                Sr.flipX = spriteFacesRightByDefault ? !IsFacingRight : IsFacingRight;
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
                SheetAnimator.PlayState(SpriteSheetAnimator.AnimState.Idle);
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
