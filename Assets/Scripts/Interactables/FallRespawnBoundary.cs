using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Safety catch boundary below the level: if either spirit falls below the playable area,
    /// applies a small penalty and returns both spirits cleanly to the active checkpoint.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class FallRespawnBoundary : MonoBehaviour
    {
        [SerializeField] private int fallDamageHalfHearts = 1;
        [SerializeField] private float triggerCooldown = 0.6f;

        private float _lastTriggerTime = -10f;

        private void Reset()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (Time.time - _lastTriggerTime < triggerCooldown) return;
            if (other == null) return;
            CharacterBase character = other.GetComponent<CharacterBase>();
            if (character == null || character.IsCompanionGliding) return;

            _lastTriggerTime = Time.time;
            if (GameManager.Instance == null) return;

            int beforeHealth = GameManager.Instance.CurrentHalfHearts;
            GameManager.Instance.TakeDamage(fallDamageHalfHearts);

            // If TakeDamage didn't already trigger a full health-zero respawn, return spirits to checkpoint now.
            if (beforeHealth - fallDamageHalfHearts > 0)
            {
                GameManager.Instance.RespawnCharacters(false);
            }
        }
    }
}
