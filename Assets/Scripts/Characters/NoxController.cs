using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Nox (The Ink Spirit): snappy movement, high Bounce Jump, Slide/Dash (Shift) that breaks
    /// obstacles on impact, and Ignite (E) to burn WoodenBarriers and DarkBrambles.
    /// </summary>
    public class NoxController : CharacterBase
    {
        [Header("Slide / Dash (Shift)")]
        [SerializeField] private float dashSpeed = 15.5f;
        [SerializeField] private float dashDuration = 0.22f;
        [SerializeField] private float dashCooldown = 0.65f;
        [SerializeField] private float dashHitRadius = 0.9f;
        [SerializeField] private float dashEnergyCost = 12f;
        [SerializeField] private GameObject inkSplashVfxPrefab;

        [Header("Ignite Ability (E)")]
        [SerializeField] private float igniteRadius = 2.5f;
        [SerializeField] private float igniteCooldown = 0.5f;
        [SerializeField] private float igniteEnergyCost = 15f;
        [SerializeField] private GameObject igniteVfxPrefab;

        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _igniteCooldownTimer;
        private float _dashDir;

        public bool IsDashing => _dashTimer > 0f;

        public override CharacterType GetCharacterType() => CharacterType.Nox;

        protected override void Awake()
        {
            moveSpeed = 7.4f;
            acceleration = 55f;
            deceleration = 65f;
            jumpForce = 13.4f;
            base.Awake();
        }

        public override void SetControlActive(bool active)
        {
            if (!active)
            {
                _dashTimer = 0f;
            }
            base.SetControlActive(active);
        }

        protected override void Update()
        {
            if (_dashCooldownTimer > 0f) _dashCooldownTimer -= Time.deltaTime;
            if (_igniteCooldownTimer > 0f) _igniteCooldownTimer -= Time.deltaTime;

            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.deltaTime;
                DestroyOverlappingObstaclesDuringDash();
                if (_dashTimer <= 0f)
                {
                    Rb.gravityScale = DefaultGravityScale;
                }
            }

            base.Update();
        }

        protected override void HandleActiveFixedUpdate()
        {
            if (IsDashing)
            {
                Rb.linearVelocity = new Vector2(_dashDir * dashSpeed, 0f);
                return;
            }

            base.HandleActiveFixedUpdate();
        }

        protected override void OnDashPressed()
        {
            if (IsDashing || _dashCooldownTimer > 0f) return;

            _dashDir = Mathf.Abs(MoveInput) > 0.1f ? Mathf.Sign(MoveInput) : (IsFacingRight ? 1f : -1f);
            IsFacingRight = _dashDir > 0f;

            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ConsumeAbilityEnergy(dashEnergyCost);
            }
            Rb.gravityScale = 0.15f;
            Rb.linearVelocity = new Vector2(_dashDir * dashSpeed, 0f);

            if (SheetAnimator != null)
            {
                SheetAnimator.PlayState(SpriteSheetAnimator.AnimState.Move);
            }

            if (inkSplashVfxPrefab != null)
            {
                Instantiate(inkSplashVfxPrefab, transform.position, Quaternion.identity);
            }
        }

        protected override void OnAbilityPressed()
        {
            if (_igniteCooldownTimer > 0f) return;
            _igniteCooldownTimer = igniteCooldown;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ConsumeAbilityEnergy(igniteEnergyCost);
            }

            if (SheetAnimator != null)
            {
                SheetAnimator.PlayActionOnce(0.45f);
            }

            if (igniteVfxPrefab != null)
            {
                Instantiate(igniteVfxPrefab, transform.position, Quaternion.identity);
            }
            if (inkSplashVfxPrefab != null)
            {
                Instantiate(inkSplashVfxPrefab, transform.position, Quaternion.identity);
            }

            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, igniteRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                INoxDestroyable destroyable = hits[i].GetComponent<INoxDestroyable>();
                if (destroyable == null)
                    destroyable = hits[i].GetComponentInParent<INoxDestroyable>();

                if (destroyable != null && destroyable.CanNoxDestroy())
                {
                    destroyable.OnNoxDestroy(this, false);
                }
            }
        }

        private void DestroyOverlappingObstaclesDuringDash()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, dashHitRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                INoxDestroyable destroyable = hits[i].GetComponent<INoxDestroyable>();
                if (destroyable == null)
                    destroyable = hits[i].GetComponentInParent<INoxDestroyable>();

                if (destroyable != null && destroyable.CanNoxDestroy())
                {
                    destroyable.OnNoxDestroy(this, true);
                }
            }
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(0.55f, 0.45f, 0.95f, 0.85f);
            Gizmos.DrawWireSphere(transform.position, igniteRadius);
        }
    }
}
