using System.Collections.Generic;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Configurable environmental hazard zone (DeepWater, Moonbeam, DarkBrambles)
    /// that selectively damages and repels Luma and/or Nox based on Inspector settings.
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

        [Header("Damage & Knockback")]
        [SerializeField] private int damageHalfHearts = 1;
        [SerializeField] private float damageCooldown = 0.9f;
        [SerializeField] private bool pushBackAffectedCharacter = true;
        [SerializeField] private Vector2 knockbackBias = new Vector2(-1f, 0.7f);

        private readonly Dictionary<CharacterBase, float> _lastHitTime = new Dictionary<CharacterBase, float>();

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
        }

        public void Configure(HazardType type, bool hurtLuma, bool hurtNox, int damageHalf = 1)
        {
            hazardType = type;
            affectsLuma = hurtLuma;
            affectsNox = hurtNox;
            damageHalfHearts = damageHalf;
        }

        private void ApplyDefaultsForType()
        {
            switch (hazardType)
            {
                case HazardType.DeepWater:
                case HazardType.Moonbeam:
                    affectsLuma = false;
                    affectsNox = true;
                    break;
                case HazardType.DarkBrambles:
                    affectsLuma = true;
                    affectsNox = false;
                    break;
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
            if (character == null) return;

            CharacterType type = character.GetCharacterType();
            if (type == CharacterType.Luma && !affectsLuma) return;
            if (type == CharacterType.Nox && !affectsNox) return;

            if (_lastHitTime.TryGetValue(character, out float lastTime) && Time.time - lastTime < damageCooldown)
                return;

            _lastHitTime[character] = Time.time;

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
