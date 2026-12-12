using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Emits soft watercolor motes (pollen sparks for Luma, ink droplets for Nox)
    /// while moving, gliding, or dashing.
    /// </summary>
    public class SpiritTrailEmitter : MonoBehaviour
    {
        [Header("Mote Visuals")]
        [SerializeField] private Sprite[] moteSprites;
        [SerializeField] private Color primaryTint = new Color(0.75f, 0.96f, 1.0f, 0.85f);
        [SerializeField] private Color secondaryTint = new Color(1.0f, 0.92f, 0.68f, 0.80f);
        [SerializeField] private int sortingOrder = 5;

        [Header("Emission")]
        [SerializeField] private float emitInterval = 0.085f;
        [SerializeField] private float fastEmitInterval = 0.042f;
        [SerializeField] private float minSpeedToEmit = 0.65f;
        [SerializeField] private float moteLifetime = 0.55f;
        [SerializeField] private Vector2 moteScaleRange = new Vector2(0.16f, 0.30f);
        [Tooltip("Negative pushes motes gently upward (pollen); positive pulls downward (ink droplets).")]
        [SerializeField] private float gravityAccel = -0.45f;
        [SerializeField] private Vector3 emitOffset = new Vector3(0f, 0.1f, 0f);

        private CharacterBase _character;
        private NoxController _nox;
        private float _emitTimer;

        private void Awake()
        {
            _character = GetComponent<CharacterBase>();
            _nox = GetComponent<NoxController>();
        }

        private void Update()
        {
            if (_character == null || _character.Body == null || moteSprites == null || moteSprites.Length == 0)
                return;

            Vector2 vel = _character.Body.linearVelocity;
            float speed = vel.magnitude;
            bool isDashing = _nox != null && _nox.IsDashing;
            bool shouldEmit = speed >= minSpeedToEmit || isDashing || _character.IsCompanionGliding;

            if (!shouldEmit)
            {
                _emitTimer = Mathf.Min(_emitTimer, emitInterval * 0.5f);
                return;
            }

            _emitTimer -= Time.deltaTime;
            if (_emitTimer > 0f) return;

            bool fast = isDashing || !_character.IsGrounded || speed > 5.5f;
            _emitTimer = fast ? fastEmitInterval : emitInterval;

            SpawnMote(vel, isDashing);
        }

        private void SpawnMote(Vector2 characterVel, bool isDashing)
        {
            Sprite sprite = moteSprites[Random.Range(0, moteSprites.Length)];
            if (sprite == null) return;

            GameObject go = new GameObject("TrailMote");
            Vector3 jitter = new Vector3(Random.Range(-0.18f, 0.18f), Random.Range(-0.14f, 0.16f), 0f);
            go.transform.position = transform.position + emitOffset + jitter;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            Color tint = Color.Lerp(primaryTint, secondaryTint, Random.value);

            float scale = Random.Range(moteScaleRange.x, moteScaleRange.y) * (isDashing ? 1.25f : 1f);
            go.transform.localScale = Vector3.one * scale;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

            Vector2 drift = -characterVel * Random.Range(0.08f, 0.18f) +
                            new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(-0.2f, 0.45f));

            TrailMote mote = go.AddComponent<TrailMote>();
            mote.Initialize(sr, tint, drift, gravityAccel, Random.Range(-90f, 90f), moteLifetime * (isDashing ? 0.85f : 1f));
        }

        private class TrailMote : MonoBehaviour
        {
            private SpriteRenderer _sr;
            private Color _baseColor;
            private Vector2 _velocity;
            private float _gravity;
            private float _spinSpeed;
            private float _lifetime;
            private float _elapsed;
            private Vector3 _startScale;

            public void Initialize(SpriteRenderer sr, Color color, Vector2 velocity, float gravity, float spinSpeed, float lifetime)
            {
                _sr = sr;
                _baseColor = color;
                _velocity = velocity;
                _gravity = gravity;
                _spinSpeed = spinSpeed;
                _lifetime = Mathf.Max(0.1f, lifetime);
                _startScale = transform.localScale;
                _sr.color = color;
            }

            private void Update()
            {
                _elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_elapsed / _lifetime);

                _velocity.y -= _gravity * Time.deltaTime;
                transform.position += (Vector3)(_velocity * Time.deltaTime);
                transform.Rotate(0f, 0f, _spinSpeed * Time.deltaTime);

                float scaleMult = Mathf.Lerp(1f, 0.22f, t);
                transform.localScale = _startScale * scaleMult;

                if (_sr != null)
                {
                    Color c = _baseColor;
                    c.a = _baseColor.a * (1f - t * t);
                    _sr.color = c;
                }

                if (_elapsed >= _lifetime)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
