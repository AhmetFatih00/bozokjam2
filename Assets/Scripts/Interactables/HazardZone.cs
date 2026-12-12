using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MatchstickAndInk
{
    /// <summary>
    /// Configurable environmental hazard zone (DeepWater, Moonbeam, DarkBrambles)
    /// that selectively damages, respawns, or repels Luma and/or Nox based on Inspector settings.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class HazardZone : MonoBehaviour
    {
        public enum HazardType
        {
            DeepWater,
            Moonbeam,
            DarkBrambles
        }

        [Header("Hazard Configuration")]
        [SerializeField] private HazardType hazardType = HazardType.DeepWater;
        [SerializeField] private bool affectsLuma = false;
        [SerializeField] private bool affectsNox = true;
        [SerializeField] private bool respawnOnTouch;

        [Header("Damage & Knockback")]
        [SerializeField] private int damageHalfHearts = 1;
        [SerializeField] private float damageCooldown = 0.9f;
        [SerializeField] private bool pushBackAffectedCharacter = true;
        [SerializeField] private Vector2 knockbackBias = new Vector2(-1f, 0.7f);

        private readonly Dictionary<CharacterBase, float> _lastHitTime = new Dictionary<CharacterBase, float>();
        private SpriteRenderer _sr;
        private Light2D _childLight;
        private Color _baseColor = Color.white;

        public HazardType Type => hazardType;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            ApplyDefaultsForType();
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _baseColor = _sr.color;
            _childLight = GetComponentInChildren<Light2D>();
        }

        public void Configure(HazardType type, bool hurtLuma, bool hurtNox, int damageHalf = 1, bool respawn = false)
        {
            hazardType = type;
            affectsLuma = hurtLuma;
            affectsNox = hurtNox;
            damageHalfHearts = damageHalf;
            respawnOnTouch = respawn;
        }

        private void ApplyDefaultsForType()
        {
            switch (hazardType)
            {
                case HazardType.DeepWater:
                    affectsLuma = true;
                    affectsNox = true;
                    respawnOnTouch = true;
                    break;
                case HazardType.Moonbeam:
                    affectsLuma = false;
                    affectsNox = true;
                    respawnOnTouch = false;
                    break;
                case HazardType.DarkBrambles:
                    affectsLuma = true;
                    affectsNox = false;
                    respawnOnTouch = false;
                    break;
            }
        }

        private void Update()
        {
            if (hazardType != HazardType.Moonbeam) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3.2f);
            if (_sr != null)
            {
                Color c = _baseColor;
                c.a = Mathf.Lerp(0.84f, 1.0f, pulse);
                _sr.color = c;
            }
            if (_childLight != null)
            {
                _childLight.intensity = Mathf.Lerp(1.2f, 1.9f, pulse);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryHarmCharacter(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryHarmCharacter(other);
        }

        private void TryHarmCharacter(Collider2D other)
        {
            if (other == null) return;

            CharacterBase character = other.GetComponent<CharacterBase>();
            if (character == null) character = other.GetComponentInParent<CharacterBase>();
            if (character == null || character.IsCompanionGliding) return;

            CharacterType type = character.GetCharacterType();
            if (type == CharacterType.Luma && !affectsLuma) return;
            if (type == CharacterType.Nox && !affectsNox) return;

            if (_lastHitTime.TryGetValue(character, out float lastTime) && Time.time - lastTime < damageCooldown)
                return;

            _lastHitTime[character] = Time.time;

            if (respawnOnTouch && GameManager.Instance != null)
            {
                int beforeHealth = GameManager.Instance.CurrentHalfHearts;
                GameManager.Instance.TakeDamage(damageHalfHearts);
                if (beforeHealth - damageHalfHearts > 0)
                {
                    GameManager.Instance.RespawnCharacters(false);
                }
                return;
            }

            Vector2 kb = Vector2.zero;
            if (pushBackAffectedCharacter)
            {
                float awayX = Mathf.Sign(character.transform.position.x - transform.position.x);
                if (Mathf.Approximately(awayX, 0f)) awayX = knockbackBias.x;
                kb = new Vector2(awayX, Mathf.Max(0.5f, knockbackBias.y)).normalized;
            }

            character.TakeDamage(damageHalfHearts, kb);
        }
    }
}
