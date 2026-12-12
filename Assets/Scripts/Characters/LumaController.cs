using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Luma (The Light Spirit): floaty movement, slow airborne glide when holding Jump,
    /// and Bloom Cast (E) to grow FloraBridges, light LanternCheckpoints, and heal Nox.
    /// </summary>
    public class LumaController : CharacterBase
    {
        [Header("Luma Glide Settings")]
        [SerializeField] private float glideFallSpeed = 1.75f;

        [Header("Bloom Cast Ability (E)")]
        [SerializeField] private float abilityRadius = 2.6f;
        [SerializeField] private float abilityCooldown = 0.45f;
        [SerializeField] private float abilityEnergyCost = 15f;
        [SerializeField] private float healNoxRadius = 2.6f;
        [SerializeField] private int healAmountHalfHearts = 2;
        [SerializeField] private float healCooldown = 2.5f;
        [SerializeField] private GameObject bloomVfxPrefab;

        private float _abilityCooldownTimer;
        private float _healCooldownTimer;

        public override CharacterType GetCharacterType() => CharacterType.Luma;

        protected override void Awake()
        {
            moveSpeed = 5.6f;
            acceleration = 32f;
            deceleration = 36f;
            jumpForce = 9.8f;
            base.Awake();
        }

        protected override void Update()
        {
            if (_abilityCooldownTimer > 0f) _abilityCooldownTimer -= Time.deltaTime;
            if (_healCooldownTimer > 0f) _healCooldownTimer -= Time.deltaTime;
            base.Update();
        }

        protected override void HandleActiveFixedUpdate()
        {
            base.HandleActiveFixedUpdate();

            // Gentle glide when Jump is held while descending.
            if (!IsGrounded && GameInput.Instance != null && GameInput.Instance.JumpHeld && Rb.linearVelocity.y < -glideFallSpeed)
            {
                Rb.linearVelocity = new Vector2(Rb.linearVelocity.x, -glideFallSpeed);
            }
        }

        protected override void OnAbilityPressed()
        {
            if (_abilityCooldownTimer > 0f) return;
            _abilityCooldownTimer = abilityCooldown;

            if (GameManager.Instance != null)
            {
                GameManager.Instance.ConsumeAbilityEnergy(abilityEnergyCost);
            }

            if (SheetAnimator != null)
            {
                SheetAnimator.PlayActionOnce(0.45f);
            }

            if (bloomVfxPrefab != null)
            {
                Instantiate(bloomVfxPrefab, transform.position, Quaternion.identity);
            }

            // 1. Trigger nearby FloraSprouts and LanternCheckpoints.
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
