using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Nox (The Ink Spirit): fluid agile liquid-ink movement, elastic Bounce Jump, eased Slide/Dash (Shift)
    /// that breaks obstacles on impact, and Ignite (E) to burn WoodenBarriers and DarkBrambles.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class NoxController : CharacterBase
    {
        private const string JumpSfxResourcePath = "Audio/NoxJump";
        private static AudioClip _defaultJumpClip;
        private static bool _jumpClipLoaded;

        [Header("Slide / Dash (Shift)")]
        [SerializeField] private float dashSpeed = 15.5f;
        [SerializeField] private float dashDuration = 0.24f;
        [SerializeField] private float dashCooldown = 0.65f;
        [SerializeField] private float dashHitRadius = 0.9f;
        [SerializeField] private float dashEnergyCost = 12f;
        [SerializeField] private GameObject inkSplashVfxPrefab;

        [Header("Ignite Ability (E)")]
        [SerializeField] private float igniteRadius = 2.5f;
        [SerializeField] private float igniteCooldown = 0.5f;
        [SerializeField] private float igniteEnergyCost = 15f;
        [SerializeField] private GameObject igniteVfxPrefab;

        [Header("Audio")]
        [Tooltip("Optional override sound for Nox's jump. If empty, automatically loads Resources/Audio/NoxJump.")]
        [SerializeField] private AudioClip jumpSfx;
        [SerializeField, Range(0f, 1f)] private float jumpSfxVolume = 0.85f;

        private float _dashTimer;
        private float _dashCooldownTimer;
        private float _igniteCooldownTimer;
        private float _dashDir;

        public bool IsDashing => _dashTimer > 0f;

        public override CharacterType GetCharacterType() => CharacterType.Nox;

        protected override void Awake()
        {
            moveSpeed = 7.4f;
            accelResponse = 10.5f;
            decelResponse = 8.2f;
            airControlMultiplier = 0.90f;
            jumpForce = 12.6f;
            apexHangThreshold = 1.5f;
            apexGravityMultiplier = 0.78f;

            activeHoverBaseY = 0f;
            activeHoverBobAmplitude = 0f;
            activeMoveTiltAngle = 8f;
            idleBreathScaleAmplitude = 0.04f;
            idleBreathFrequency = 3.2f;
            jumpStretchScale = new Vector2(0.80f, 1.24f);
            landSquashScale = new Vector2(1.24f, 0.78f);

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

        protected override void UpdateAirGravity()
        {
            if (IsDashing)
                return;

            base.UpdateAirGravity();
        }

        protected override void HandleActiveFixedUpdate()
        {
            if (IsDashing)
            {
                float progress = 1f - (_dashTimer / Mathf.Max(0.01f, dashDuration));
                float currentSpeed = progress > 0.70f
                    ? Mathf.Lerp(dashSpeed, moveSpeed * 1.15f, Mathf.SmoothStep(0f, 1f, (progress - 0.70f) / 0.30f))
                    : dashSpeed;
                Rb.linearVelocity = new Vector2(_dashDir * currentSpeed, 0f);
                return;
            }

            base.HandleActiveFixedUpdate();
        }

        protected override void PerformJump()
        {
            base.PerformJump();
            PlayJumpSfx();
        }

        private void PlayJumpSfx()
        {
            AudioClip clipToPlay = jumpSfx;
            if (clipToPlay == null)
            {
                if (!_jumpClipLoaded)
                {
                    _jumpClipLoaded = true;
                    _defaultJumpClip = Resources.Load<AudioClip>(JumpSfxResourcePath);
                    if (_defaultJumpClip == null)
                    {
                        Debug.LogWarning($"[NoxController] Jump AudioClip not found at Resources/{JumpSfxResourcePath}.");
                    }
                }
                clipToPlay = _defaultJumpClip;
            }

            if (clipToPlay != null)
            {
                BackgroundMusicPlayer.PlaySfx(clipToPlay, jumpSfxVolume);
            }
        }

        protected override void OnDashPressed()
        {
            if (IsDashing || _dashCooldownTimer > 0f) return;

            if (GameManager.Instance != null && !GameManager.Instance.TryConsumeAbilityEnergy(dashEnergyCost))
                return;

            _dashDir = Mathf.Abs(MoveInput) > 0.1f ? Mathf.Sign(MoveInput) : (IsFacingRight ? 1f : -1f);
            IsFacingRight = _dashDir > 0f;

            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;
            Rb.gravityScale = 0.15f;
            Rb.linearVelocity = new Vector2(_dashDir * dashSpeed, 0f);
            ImpulseVisualScale(new Vector2(1.26f, 0.78f));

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

            if (GameManager.Instance != null && !GameManager.Instance.TryConsumeAbilityEnergy(igniteEnergyCost))
                return;

            _igniteCooldownTimer = igniteCooldown;

            ImpulseVisualScale(new Vector2(1.18f, 1.15f));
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
                else
                {
                    SpiritRuneSwitch sw = hits[i].GetComponent<SpiritRuneSwitch>();
                    if (sw == null) sw = hits[i].GetComponentInParent<SpiritRuneSwitch>();
                    if (sw != null && !sw.IsActivated && sw.RequiredSpirit != SpiritRuneSwitch.SwitchSpirit.NoxIgnite)
                    {
                        sw.PlayWrongSpiritFeedback();
                    }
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
