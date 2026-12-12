using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Ancient stone seal gate opened when linked SpiritRuneSwitches (Luma Bloom and/or Nox Ignite) are activated.
    /// </summary>
    public class RuneGate : MonoBehaviour
    {
        [Header("Gate Configuration")]
        [SerializeField] private int requiredSwitches = 1;
        [SerializeField] private float openDistanceY = 3.6f;
        [SerializeField] private float openDuration = 0.7f;
        [SerializeField] private SpriteRenderer[] runePipRenderers;
        [SerializeField] private GameObject openVfxPrefab;
        [SerializeField] private Color unlitPipColor = new Color(0.32f, 0.36f, 0.48f, 0.85f);
        [SerializeField] private Color litPipColor = new Color(1.0f, 0.88f, 0.46f, 1.0f);

        private readonly HashSet<SpiritRuneSwitch> _activatedSwitches = new HashSet<SpiritRuneSwitch>();
        private bool _isOpened;

        private void Awake()
        {
            RefreshRunePips();
        }

        public void NotifySwitchActivated(SpiritRuneSwitch runeSwitch)
        {
            if (_isOpened || runeSwitch == null)
                return;

            _activatedSwitches.Add(runeSwitch);
            RefreshRunePips();

            if (_activatedSwitches.Count >= Mathf.Max(1, requiredSwitches))
            {
                _isOpened = true;
                StartCoroutine(OpenRoutine());
            }
        }

        private void RefreshRunePips()
        {
            if (runePipRenderers == null) return;

            for (int i = 0; i < runePipRenderers.Length; i++)
            {
                if (runePipRenderers[i] != null)
                {
                    runePipRenderers[i].color = i < _activatedSwitches.Count ? litPipColor : unlitPipColor;
                }
            }
        }

        private IEnumerator OpenRoutine()
        {
            foreach (Collider2D col in GetComponentsInChildren<Collider2D>())
            {
                col.enabled = false;
            }

            if (openVfxPrefab != null)
            {
                Instantiate(openVfxPrefab, transform.position + Vector3.up * 1.2f, Quaternion.identity);
            }
            if (GameFeelController.Instance != null)
            {
                GameFeelController.Instance.TriggerImpact(0.22f, 0.24f, 0.03f);
            }

            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + Vector3.down * openDistanceY;
            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
            Color[] startColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                startColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
            }

            float elapsed = 0f;
            while (elapsed < openDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.1f, openDuration)));
                transform.position = Vector3.Lerp(startPos, endPos, t);
                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        Color c = startColors[i];
                        c.a = startColors[i].a * (1f - t);
                        renderers[i].color = c;
                    }
                }
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
