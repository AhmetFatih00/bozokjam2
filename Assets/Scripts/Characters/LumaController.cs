using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Luma (The Light Spirit): dreamy hovering glide movement, gentle damped airborne glide when holding Jump,
    /// and Bloom Cast (E) to grow FloraBridges, light LanternCheckpoints, and heal Nox.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class LumaController : CharacterBase
    {
        private const string StepSfxResourcePath = "Audio/LumaStep";
        private static AudioClip _defaultStepClip;
        private static bool _stepClipLoaded;

        [Header("Luma Glide Settings")]
        [SerializeField] private float glideFallSpeed = 1.45f;
        [SerializeField] private float glideDamping = 9.0f;

        [Header("Bloom Cast Ability (E)")]
        [SerializeField] private float abilityRadius = 2.6f;
        [SerializeField] private float abilityCooldown = 0.45f;
        [SerializeField] private float abilityEnergyCost = 15f;
        [SerializeField] private float healNoxRadius = 2.6f;
        [SerializeField] private int healAmountHalfHearts = 2;
        [SerializeField] private float healCooldown = 2.5f;
        [SerializeField] private GameObject bloomVfxPrefab;

        [Header("Audio")]
        [Tooltip("Optional override sound for Luma's footsteps. If empty, automatically loads Resources/Audio/LumaStep.")]
        [SerializeField] private AudioClip stepSfx;
        [SerializeField, Range(0f, 1f)] private float stepSfxVolume = 0.7f;
        [SerializeField, Range(0.12f, 1f)] private float stepInterval = 0.34f;

        private float _abilityCooldownTimer;
        private float _healCooldownTimer;
        private float _stepTimer;

        public override CharacterType GetCharacterType() => CharacterType.Luma;

        protected override void Awake()
        {
            moveSpeed = 5.9f;
            accelResponse = 6.8f;
            decelResponse = 4.6f;
            airControlMultiplier = 0.92f;
            jumpForce = 9.0f;
            apexHangThreshold = 1.9f;
            apexGravityMultiplier = 0.62f;

            activeHoverBaseY = 0.08f;
            activeHoverBobAmplitude = 0.095f;
            activeHoverBobFrequency = 2.6f;
            activeMoveTiltAngle = 12f;
            idleBreathScaleAmplitude = 0.03f;
            jumpStretchScale = new Vector2(0.88f, 1.15f);
            landSquashScale = new Vector2(1.13f, 0.88f);

            base.Awake();
        }

        protected override void Update()
        {
            if (_abilityCooldownTimer > 0f) _abilityCooldownTimer -= Time.deltaTime;
            if (_healCooldownTimer > 0f) _healCooldownTimer -= Time.deltaTime;
            base.Update();
            UpdateFootstepSfx();
        }

        private void UpdateFootstepSfx()
        {
            if (_stepTimer > 0f)
            {
                _stepTimer -= Time.deltaTime;
            }

            bool isWalking = IsControlActive && IsGrounded && Time.timeScale > 0f
                && Mathf.Abs(MoveInput) > 0.1f
                && Rb != null && Mathf.Abs(Rb.linearVelocity.x) > 0.6f;

            if (isWalking && _stepTimer <= 0f)
            {
                PlayStepSfx();
                _stepTimer = Mathf.Max(0.12f, stepInterval);
            }
        }

        private void PlayStepSfx()
        {
            AudioClip clipToPlay = stepSfx;
            if (clipToPlay == null)
            {
                if (!_stepClipLoaded)
                {
                    _stepClipLoaded = true;
                    _defaultStepClip = Resources.Load<AudioClip>(StepSfxResourcePath);
                    if (_defaultStepClip == null)
                    {
                        Debug.LogWarning($"[LumaController] Step AudioClip not found at Resources/{StepSfxResourcePath}.");
                    }
                }
                clipToPlay = _defaultStepClip;
            }

            if (clipToPlay != null)
            {
                BackgroundMusicPlayer.PlaySfx(clipToPlay, stepSfxVolume);
            }
        }

        protected override void HandleActiveFixedUpdate()
        {
            base.HandleActiveFixedUpdate();

            // Smoothly ease descent toward gentle glide fall speed when holding Jump.
            if (!IsGrounded && GameInput.Instance != null && GameInput.Instance.JumpHeld && Rb.linearVelocity.y < 0f)
            {
                float nextY = Mathf.Lerp(Rb.linearVelocity.y, -glideFallSpeed, 1f - Mathf.Exp(-glideDamping * Time.fixedDeltaTime));
                Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, Mathf.Max(nextY, -glideFallSpeed));
            }
        }

        protected override void OnAbilityPressed()
        {
            if (_abilityCooldownTimer > 0f) return;

            if (GameManager.Instance != null && !GameManager.Instance.TryConsumeAbilityEnergy(abilityEnergyCost))
                return;

            _abilityCooldownTimer = abilityCooldown;

            ImpulseVisualScale(new Vector2(1.14f, 1.12f));
            if (SheetAnimator != null)
            {
                SheetAnimator.PlayActionOnce(0.45f);
            }

            if (bloomVfxPrefab != null)
            {
                Instantiate(bloomVfxPrefab, transform.position, Quaternion.identity);
            }

            // 1. Trigger nearby FloraSprouts and LanternCheckpoints (and reject Nox-only rune switches).
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, abilityRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                ILumaInteractable interactable = hits[i].GetComponent<ILumaInteractable>();
                if (interactable == null)
                    interactable = hits[i].GetComponentInParent<ILumaInteractable>();

                if (interactable != null && interactable.CanLumaInteract())
                {
                    interactable.OnLumaBloomCast(this);
                }
                else
                {
                    SpiritRuneSwitch sw = hits[i].GetComponent<SpiritRuneSwitch>();
                    if (sw == null) sw = hits[i].GetComponentInParent<SpiritRuneSwitch>();
                    if (sw != null && !sw.IsActivated && sw.RequiredSpirit != SpiritRuneSwitch.SwitchSpirit.LumaBloom)
                    {
                        sw.PlayWrongSpiritFeedback();
                    }
                }

                // 2. Heal shared health when close to Nox and hurt.
                NoxController nox = hits[i].GetComponent<NoxController>();
                if (nox != null && _healCooldownTimer <= 0f && GameManager.Instance != null &&
                    GameManager.Instance.CurrentHalfHearts < GameManager.Instance.MaxHalfHearts)
                {
                    float dist = Vector2.Distance(transform.position, nox.transform.position);
                    if (dist <= healNoxRadius)
                    {
                        GameManager.Instance.Heal(healAmountHalfHearts);
                        _healCooldownTimer = healCooldown;
                        if (bloomVfxPrefab != null)
                        {
                            Instantiate(bloomVfxPrefab, nox.transform.position, Quaternion.identity);
                        }
                    }
                }
            }
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(0.55f, 0.92f, 0.72f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, abilityRadius);
        }
    }
}
