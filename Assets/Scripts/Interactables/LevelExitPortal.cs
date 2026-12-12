using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// In-world floating directional arrow portal at the end of each level:
    /// completes the level (refilling the ability bar) and advances to the next level.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class LevelExitPortal : MonoBehaviour
    {
        [Header("Visual Bobbing")]
        [SerializeField] private Transform arrowVisual;
        [SerializeField] private float bobAmplitudeX = 0.16f;
        [SerializeField] private float bobAmplitudeY = 0.08f;
        [SerializeField] private float bobSpeed = 2.8f;

        [Header("Transition Timing")]
        [SerializeField] private float transitionDelay = 1.1f;

        private Vector3 _arrowBaseLocalPos;
        private bool _triggered;

        private void Reset()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;

            if (arrowVisual == null && transform.childCount > 0)
            {
                arrowVisual = transform.GetChild(0);
            }
            if (arrowVisual != null)
            {
                _arrowBaseLocalPos = arrowVisual.localPosition;
            }
        }

        private void Update()
        {
            if (arrowVisual == null) return;

            float waveX = Mathf.Sin(Time.time * bobSpeed) * bobAmplitudeX;
            float waveY = Mathf.Cos(Time.time * bobSpeed * 1.3f) * bobAmplitudeY;
            arrowVisual.localPosition = _arrowBaseLocalPos + new Vector3(waveX, waveY, 0f);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_triggered || other == null) return;

            CharacterBase character = other.GetComponent<CharacterBase>();
            if (character == null || character.IsCompanionGliding) return;

            _triggered = true;
            StartCoroutine(TransitionRoutine());
        }

        private IEnumerator TransitionRoutine()
        {
            bool hasNext = true;
            if (GameManager.Instance != null)
            {
                GameManager.Instance.CompleteLevel();
                hasNext = GameManager.Instance.HasNextLevel;
            }

            if (!hasNext)
            {
                yield break;
            }

            yield return new WaitForSeconds(transitionDelay);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoadNextLevel();
            }
        }
    }
}
