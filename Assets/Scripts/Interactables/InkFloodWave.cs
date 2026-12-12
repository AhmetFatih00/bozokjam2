using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MatchstickAndInk
{
    /// <summary>
    /// Advancing watercolor Ink Tidal Wave for the Level 10 Ori-style escape finale.
    /// Surges from the left with rubber-banded pace, rises along vertical climbs, resets safely behind
    /// active checkpoints on respawn, and dissolves into golden-violet mist when the summit is lit.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class InkFloodWave : MonoBehaviour
    {
        [Header("Pursuit Pacing")]
        [SerializeField] private float minChaseSpeed = 2.05f;
        [SerializeField] private float baseChaseSpeed = 2.75f;
        [SerializeField] private float catchUpSpeed = 4.85f;
        [SerializeField] private float closeRangeDistance = 8.5f;
        [SerializeField] private float farRangeDistance = 20.5f;
        [SerializeField] private float verticalFollowSpeed = 2.4f;
        [SerializeField] private float triggerStartX = -0.8f;
        [SerializeField] private float fallbackStartDelay = 3.6f;

        [Header("Fairness & Respawn")]
        [SerializeField] private float checkpointSafeLead = 15.0f;
        [SerializeField] private float respawnPauseDuration = 1.65f;
        [SerializeField] private int hitDamageHalfHearts = 2;
        [SerializeField] private float hitCooldown = 1.1f;

        [Header("Visuals & Audio")]
        [SerializeField] private Transform primaryWaveVisual;
        [SerializeField] private Transform crestWaveVisual;
        [SerializeField] private Light2D waveLight;
        [SerializeField] private GameObject splashVfxPrefab;

        private CharacterSwitcher _switcher;
        private UIManager _ui;
        private CameraFollow2D _camFollow;
        private Collider2D _col;

        private bool _chaseActive;
        private bool _dissolving;
        private float _elapsedSinceStart;
        private float _pauseTimer;
        private float _lastHitTime = -10f;
        private float _baseY;
        private Vector3 _primaryBaseLocal;
        private Vector3 _crestBaseLocal;

        private void Awake()
        {
            _col = GetComponent<Collider2D>();
            if (_col != null) _col.isTrigger = true;
            _baseY = transform.position.y;

            if (primaryWaveVisual != null) _primaryBaseLocal = primaryWaveVisual.localPosition;
            if (crestWaveVisual != null) _crestBaseLocal = crestWaveVisual.localPosition;
        }

        private void Start()
        {
            _switcher = FindAnyObjectByType<CharacterSwitcher>();
            _ui = FindAnyObjectByType<UIManager>();
            Camera mainCam = Camera.main;
            if (mainCam != null) _camFollow = mainCam.GetComponent<CameraFollow2D>();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCharactersRespawned += HandleCharactersRespawned;
                GameManager.Instance.OnLevelCompleted += HandleLevelCompleted;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnCharactersRespawned -= HandleCharactersRespawned;
                GameManager.Instance.OnLevelCompleted -= HandleLevelCompleted;
            }
            if (_ui != null)
            {
                _ui.SetInkFloodWarning(0f);
            }
        }

        private void Update()
        {
            AnimateWaveVisuals();

            if (_dissolving)
                return;

            _elapsedSinceStart += Time.deltaTime;
            CharacterBase target = _switcher != null ? _switcher.ActiveCharacter : null;

            if (!_chaseActive)
            {
                UpdateProximityFeedback(target);
                bool playerAdvanced = target != null && target.transform.position.x > triggerStartX;
                if (playerAdvanced || _elapsedSinceStart >= fallbackStartDelay)
                {
                    _chaseActive = true;
                }
                else
                {
                    return;
                }
            }

            if (ResonanceEclipseController.Instance != null && ResonanceEclipseController.Instance.IsEclipseActive)
            {
                return;
            }

            if (_pauseTimer > 0f)
            {
                _pauseTimer -= Time.deltaTime;
                UpdateProximityFeedback(target);
                return;
            }

            float currentSpeed = baseChaseSpeed;
            if (target != null)
            {
                float dist = target.transform.position.x - GetWaveFrontWorldX();
                if (dist < closeRangeDistance)
                {
                    float t = Mathf.Clamp01(dist / Mathf.Max(0.5f, closeRangeDistance));
                    currentSpeed = Mathf.Lerp(minChaseSpeed, baseChaseSpeed, t);
                }
                else if (dist > farRangeDistance)
                {
                    float t = Mathf.Clamp01((dist - farRangeDistance) / 14f);
                    currentSpeed = Mathf.Lerp(baseChaseSpeed, catchUpSpeed, t);
                }

                float desiredY = Mathf.Max(_baseY, target.transform.position.y + 0.5f);
                float nextY = Mathf.MoveTowards(transform.position.y, desiredY, verticalFollowSpeed * Time.deltaTime);
                transform.position = new Vector3(transform.position.x + currentSpeed * Time.deltaTime, nextY, transform.position.z);
            }
            else
            {
                transform.position += Vector3.right * (currentSpeed * Time.deltaTime);
            }

            UpdateProximityFeedback(target);
        }

        private float GetWaveFrontWorldX()
        {
            if (_col != null)
                return _col.bounds.max.x;
            return transform.position.x + 12f;
        }

        private void AnimateWaveVisuals()
        {
            float t = Time.unscaledTime;
            if (primaryWaveVisual != null)
            {
                primaryWaveVisual.localPosition = _primaryBaseLocal + new Vector3(
                    Mathf.Sin(t * 2.1f) * 0.14f,
                    Mathf.Cos(t * 1.6f) * 0.35f,
                    0f);
            }
            if (crestWaveVisual != null)
            {
                crestWaveVisual.localPosition = _crestBaseLocal + new Vector3(
                    Mathf.Cos(t * 2.9f) * 0.22f,
                    Mathf.Sin(t * 2.4f) * 0.55f,
                    0f);
            }
            if (waveLight != null && !_dissolving)
            {
                waveLight.intensity = Mathf.Lerp(1.35f, 1.85f, 0.5f + 0.5f * Mathf.Sin(t * 3.4f));
            }
        }

        private void UpdateProximityFeedback(CharacterBase target)
        {
            if (target == null) return;

            float dist = target.transform.position.x - GetWaveFrontWorldX();
            float warn = 1f - Mathf.Clamp01((dist - 3.0f) / 22.0f);
            if (_ui != null)
            {
                _ui.SetInkFloodWarning(warn);
            }

            if (_camFollow != null && dist < 6.5f && Time.frameCount % 12 == 0)
            {
                _camFollow.AddShake(0.06f * warn, 0.14f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            TryEngulf(other);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            TryEngulf(other);
        }

        private void TryEngulf(Collider2D other)
        {
            if (_dissolving || other == null || Time.time - _lastHitTime < hitCooldown)
                return;

            CharacterBase character = other.GetComponent<CharacterBase>();
            if (character == null) character = other.GetComponentInParent<CharacterBase>();
            if (character == null || character.IsCompanionGliding || character.IsEclipseLocked)
                return;

            _lastHitTime = Time.time;

            if (splashVfxPrefab != null)
            {
                Instantiate(splashVfxPrefab, character.transform.position, Quaternion.identity);
            }

            if (GameManager.Instance != null)
            {
                int before = GameManager.Instance.CurrentHalfHearts;
                GameManager.Instance.TakeDamage(hitDamageHalfHearts);
                if (before - hitDamageHalfHearts > 0)
                {
                    GameManager.Instance.RespawnCharacters(false);
                }
            }
        }

        private void HandleCharactersRespawned(Vector3 checkpointPos)
        {
            if (_dissolving) return;

            float frontOffset = GetWaveFrontWorldX() - transform.position.x;
            float targetWaveX = checkpointPos.x - checkpointSafeLead - frontOffset;
            float safeX = Mathf.Min(transform.position.x, targetWaveX);
            float safeY = Mathf.Max(_baseY, checkpointPos.y + 0.5f);
            transform.position = new Vector3(safeX, safeY, transform.position.z);
            _pauseTimer = respawnPauseDuration;

            if (_ui != null) _ui.SetInkFloodWarning(0f);
        }

        private void HandleLevelCompleted()
        {
            if (_dissolving) return;
            _dissolving = true;
            if (_col != null) _col.enabled = false;
            if (_ui != null) _ui.HideInkFloodBar();
            StartCoroutine(DissolveRoutine());
        }

        private IEnumerator DissolveRoutine()
        {
            SwitchEnergyRing.Spawn(new Vector3(GetWaveFrontWorldX(), transform.position.y, 0f),
                new Color(1.0f, 0.90f, 0.52f, 0.9f), 0.5f, 6.0f, 0.65f, 0.25f);

            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
            Color[] startColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                startColors[i] = renderers[i] != null ? renderers[i].color : Color.white;
            }

            float startLight = waveLight != null ? waveLight.intensity : 0f;
            float elapsed = 0f;
            const float duration = 0.85f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                transform.position += Vector3.left * (4.2f * Time.deltaTime);

                for (int i = 0; i < renderers.Length; i++)
                {
                    if (renderers[i] != null)
                    {
                        Color c = startColors[i];
                        c.a = startColors[i].a * (1f - t);
                        renderers[i].color = c;
                    }
                }
                if (waveLight != null)
                {
                    waveLight.intensity = Mathf.Lerp(startLight, 0f, t);
                }
                yield return null;
            }

            gameObject.SetActive(false);
        }
    }
}
