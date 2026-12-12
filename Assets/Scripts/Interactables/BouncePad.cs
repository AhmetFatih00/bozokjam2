using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Elastic ink spring pad that launches characters (especially agile Nox) skyward on contact.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class BouncePad : MonoBehaviour
    {
        [Header("Launch Velocities")]
        [SerializeField] private float noxBounceVelocity = 17.5f;
        [SerializeField] private float lumaBounceVelocity = 12.8f;
        [SerializeField] private float bounceCooldown = 0.16f;

        [Header("Visuals")]
        [SerializeField] private GameObject bounceVfxPrefab;
        [SerializeField] private Transform visualRoot;

        private float _lastBounceTime = -10f;
        private Vector3 _baseScale = Vector3.one;
        private Coroutine _springRoutine;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;

            if (visualRoot == null)
                visualRoot = transform.childCount > 0 ? transform.GetChild(0) : transform;
            if (visualRoot != null)
                _baseScale = visualRoot.localScale;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryBounce(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryBounce(other);
        }

        private void TryBounce(Collider2D other)
        {
            if (other == null || Time.time - _lastBounceTime < bounceCooldown)
                return;

            CharacterBase character = other.GetComponent<CharacterBase>();
            if (character == null) character = other.GetComponentInParent<CharacterBase>();
            if (character == null || character.IsCompanionGliding || character.Body == null)
                return;

            _lastBounceTime = Time.time;

            float launchVy = character.GetCharacterType() == CharacterType.Nox
                ? noxBounceVelocity
                : lumaBounceVelocity;

            character.Body.linearVelocity = new Vector2(character.Body.linearVelocity.x, launchVy);

            if (bounceVfxPrefab != null)
            {
                Instantiate(bounceVfxPrefab, transform.position + Vector3.up * 0.2f, Quaternion.identity);
            }
            if (GameFeelController.Instance != null)
            {
                GameFeelController.Instance.TriggerImpact(0.14f, 0.10f, 0.02f);
            }

            if (_springRoutine != null) StopCoroutine(_springRoutine);
            _springRoutine = StartCoroutine(SpringVisualRoutine());
        }

        private IEnumerator SpringVisualRoutine()
        {
            if (visualRoot == null) yield break;

            float t = 0f;
            float dur = 0.24f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float wave = Mathf.Sin(u * Mathf.PI);
                visualRoot.localScale = new Vector3(
                    _baseScale.x * Mathf.Lerp(1f, 0.78f, wave),
                    _baseScale.y * Mathf.Lerp(1f, 1.38f, wave),
                    _baseScale.z);
                yield return null;
            }
            visualRoot.localScale = _baseScale;
            _springRoutine = null;
        }
    }
}
