using System.Collections.Generic;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Smoothly oscillating kinematic platform (horizontal, vertical, or elliptical)
    /// that cleanly carries Luma and Nox without slipping.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class MovingPlatform : MonoBehaviour
    {
        [Header("Motion Path")]
        [SerializeField] private Vector2 moveOffset = new Vector2(3.5f, 0f);
        [SerializeField] private float speed = 1.4f;
        [SerializeField] private float phaseOffset = 0f;
        [SerializeField] private bool circularOrbit = false;

        private Rigidbody2D _rb;
        private Collider2D _col;
        private Vector2 _originPos;
        private Vector2 _lastPos;
        private readonly HashSet<CharacterBase> _riderCharacters = new HashSet<CharacterBase>();

        public Vector2 PlatformVelocity { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _col = GetComponent<Collider2D>();
            _rb.bodyType = RigidbodyType2D.Kinematic;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _originPos = _rb.position;
            _lastPos = _originPos;
        }

        private void FixedUpdate()
        {
            float t = Time.fixedTime * speed + phaseOffset;
            Vector2 offset = circularOrbit
                ? new Vector2(Mathf.Cos(t) * moveOffset.x, Mathf.Sin(t) * moveOffset.y)
                : moveOffset * Mathf.Sin(t);

            Vector2 nextPos = _originPos + offset;
            Vector2 delta = nextPos - _lastPos;
            PlatformVelocity = Time.fixedDeltaTime > 0f ? delta / Time.fixedDeltaTime : Vector2.zero;
            _rb.MovePosition(nextPos);

            CollectOverheadRiders();

            if (_riderCharacters.Count > 0)
            {
                foreach (CharacterBase character in _riderCharacters)
                {
                    if (character == null || character.IsCompanionGliding || character.IsJumpSuppressed || character.Body == null)
                        continue;

                    Rigidbody2D rider = character.Body;
                    if (rider.linearVelocity.y > PlatformVelocity.y + 1.6f)
                        continue;

                    if (delta.sqrMagnitude > 0f)
                    {
                        rider.position += delta;
                    }

                    if (delta.y < 0f && rider.linearVelocity.y < PlatformVelocity.y)
                    {
                        rider.linearVelocity = new Vector2(rider.linearVelocity.x, Mathf.Max(rider.linearVelocity.y, PlatformVelocity.y - 0.15f));
                    }
                }
            }

            _riderCharacters.Clear();
            _lastPos = nextPos;
        }

        private void CollectOverheadRiders()
        {
            if (_col == null) return;

            Vector2 center = new Vector2(_col.bounds.center.x, _col.bounds.max.y + 0.10f);
            Vector2 size = new Vector2(_col.bounds.size.x * 0.94f, 0.24f);
            Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null || hit == _col || hit.isTrigger)
                    continue;

                CharacterBase character = hit.GetComponent<CharacterBase>();
                if (character == null) character = hit.GetComponentInParent<CharacterBase>();
                if (character == null || character.IsCompanionGliding || character.IsJumpSuppressed || character.Body == null)
                    continue;

                if (hit.bounds.min.y >= _col.bounds.center.y - 0.12f)
                {
                    _riderCharacters.Add(character);
                }
            }
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision == null || collision.collider == null || _col == null)
                return;

            CharacterBase character = collision.collider.GetComponent<CharacterBase>();
            if (character == null) character = collision.collider.GetComponentInParent<CharacterBase>();
            if (character == null || character.IsCompanionGliding || character.IsJumpSuppressed || character.Body == null)
                return;

            if (collision.collider.bounds.min.y >= _col.bounds.center.y - 0.12f)
            {
                _riderCharacters.Add(character);
            }
        }
    }
}
