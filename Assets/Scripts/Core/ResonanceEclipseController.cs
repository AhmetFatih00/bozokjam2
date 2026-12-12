using System;
using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Coordinates the shared "Tutulma / Rezonans Patlaması" (R) super ability:
    /// when the top ability energy bar is completely full, Luma and Nox unite briefly at center,
    /// slow down time, wash the screen in watercolor gold-violet light, shatter dark thorns nearby,
    /// and suppress light/ice hazards for 3 seconds.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class ResonanceEclipseController : MonoBehaviour
    {
        public static ResonanceEclipseController Instance { get; private set; }

        [Header("References")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Sprite eclipseWaveSprite;
        [SerializeField] private GameObject bloomVfxPrefab;
        [SerializeField] private GameObject igniteVfxPrefab;

        [Header("Eclipse Parameters")]
        [SerializeField] private float eclipseRadius = 12f;
        [SerializeField] private float hazardSuppressDuration = 3.0f;
        [SerializeField] private float eclipseSlowMoScale = 0.42f;
        [SerializeField] private float unionDuration = 0.44f;
        [SerializeField] private float releaseDuration = 0.56f;

        private bool _isActive;
        private UIManager _cachedUi;

        public bool IsEclipseActive => _isActive;

        public event Action<float> OnEclipseScreenTintChanged;
        public event Action OnEclipseWaveTriggered;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (_isActive && Time.timeScale < 0.99f)
            {
                UIManager ui = ResolveUi();
                if (ui == null || !ui.IsPaused)
                {
                    Time.timeScale = 1f;
                }
            }
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (GameInput.Instance != null && GameInput.Instance.ResonancePressed)
            {
                TryTriggerEclipse();
            }
        }

        public bool TryTriggerEclipse()
        {
            if (_isActive || GameManager.Instance == null || GameManager.Instance.IsLevelCompleted)
                return false;

            UIManager ui = ResolveUi();
            if (ui != null && ui.IsPaused)
                return false;

            if (characterSwitcher == null || characterSwitcher.Luma == null || characterSwitcher.Nox == null)
                return false;

            if (!GameManager.Instance.IsResonanceReady)
            {
                GameManager.Instance.NotifyAbilityEnergyInsufficient();
                return false;
            }

            if (!GameManager.Instance.TryConsumeAbilityEnergy(GameManager.Instance.MaxAbilityEnergy))
                return false;

            StartCoroutine(EclipseSequenceRoutine());
            return true;
        }

        private UIManager ResolveUi()
        {
            if (_cachedUi == null)
            {
                _cachedUi = FindAnyObjectByType<UIManager>();
            }
            return _cachedUi;
        }

        private IEnumerator EclipseSequenceRoutine()
        {
            _isActive = true;

            LumaController luma = characterSwitcher.Luma;
            NoxController nox = characterSwitcher.Nox;
            CharacterBase active = characterSwitcher.ActiveCharacter;
            if (active == null) active = luma;

            Vector3 lumaStart = luma.transform.position;
            Vector3 noxStart = nox.transform.position;
            Vector3 unionPos = ResolveSafeUnionPosition(lumaStart, noxStart, active.transform.position);

            luma.SetEclipseLock(true);
            nox.SetEclipseLock(true);
            luma.TriggerEclipseActionPose(0.95f);
            nox.TriggerEclipseActionPose(0.95f);

            SwitchEnergyRing.Spawn(lumaStart + Vector3.up * 0.25f, new Color(1.0f, 0.88f, 0.46f, 0.9f), 0.25f, 1.55f, 0.36f, 0.14f);
            SwitchEnergyRing.Spawn(noxStart + Vector3.up * 0.25f, new Color(0.62f, 0.46f, 0.98f, 0.9f), 0.25f, 1.55f, 0.36f, 0.14f);

            // Phase 1: Pull both spirits together into union during gentle slow-mo.
            float elapsed = 0f;
            float phase1 = Mathf.Max(0.2f, unionDuration);
            while (elapsed < phase1)
            {
                if (!IsGamePaused())
                {
                    elapsed += Time.unscaledDeltaTime;
                    Time.timeScale = Mathf.Lerp(1f, eclipseSlowMoScale, Mathf.Clamp01(elapsed / (phase1 * 0.55f)));
                }

                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / phase1));
                float swirlAngle = t * Mathf.PI * 1.35f;
                float swirlRadius = (1f - t) * 0.65f;
                Vector3 orbitOffset = new Vector3(Mathf.Cos(swirlAngle), Mathf.Sin(swirlAngle), 0f) * swirlRadius;

                Vector3 lumaPos = Vector3.Lerp(lumaStart, unionPos, t) + orbitOffset;
                Vector3 noxPos = Vector3.Lerp(noxStart, unionPos, t) - orbitOffset;
                luma.transform.position = lumaPos;
                nox.transform.position = noxPos;
                if (luma.Body != null) luma.Body.position = lumaPos;
                if (nox.Body != null) nox.Body.position = noxPos;

                OnEclipseScreenTintChanged?.Invoke(t * 0.90f);
                yield return null;
            }

            luma.transform.position = unionPos;
            nox.transform.position = unionPos;
            if (luma.Body != null) luma.Body.position = unionPos;
            if (nox.Body != null) nox.Body.position = unionPos;

            // Phase 2 Climax: Trigger Light + Ink Eclipse Burst!
            OnEclipseScreenTintChanged?.Invoke(1f);
            OnEclipseWaveTriggered?.Invoke();
            SpawnEclipseWaveVisuals(unionPos);
            ApplyEclipseWorldEffects(unionPos, nox);

            if (GameFeelController.Instance != null)
            {
                GameFeelController.Instance.TriggerImpact(0.42f, 0.34f, 0f);
            }

            // Phase 3: Gently separate spirits and ease slow-mo & screen tint back to normal (~1s total).
            Vector3 activeExit = ResolveSafeExitPosition(unionPos, new Vector3(0.42f, 0.05f, 0f));
            Vector3 companionExit = ResolveSafeExitPosition(unionPos, new Vector3(-0.72f, 0.55f, 0f));
            Vector3 lumaTarget = active == luma ? activeExit : companionExit;
            Vector3 noxTarget = active == nox ? activeExit : companionExit;

            float phase2 = Mathf.Max(0.25f, releaseDuration);
            elapsed = 0f;
            while (elapsed < phase2)
            {
                if (!IsGamePaused())
                {
                    elapsed += Time.unscaledDeltaTime;
                    float ramp = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / phase2));
                    Time.timeScale = Mathf.Lerp(eclipseSlowMoScale, 1f, ramp);
                }

                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / phase2));
                Vector3 lPos = Vector3.Lerp(unionPos, lumaTarget, t);
                Vector3 nPos = Vector3.Lerp(unionPos, noxTarget, t);
                luma.transform.position = lPos;
                nox.transform.position = nPos;
                if (luma.Body != null) luma.Body.position = lPos;
                if (nox.Body != null) nox.Body.position = nPos;

                OnEclipseScreenTintChanged?.Invoke(1f - t);
                yield return null;
            }

            if (!IsGamePaused())
            {
                Time.timeScale = 1f;
            }

            luma.SetEclipseLock(false);
            nox.SetEclipseLock(false);
            luma.SetControlActive(active == luma);
            nox.SetControlActive(active == nox);
            OnEclipseScreenTintChanged?.Invoke(0f);
            _isActive = false;
        }

        private bool IsGamePaused()
        {
            UIManager ui = ResolveUi();
            return ui != null && ui.IsPaused;
        }

        private Vector3 ResolveSafeUnionPosition(Vector3 lumaPos, Vector3 noxPos, Vector3 activePos)
        {
            Vector3 mid = (lumaPos + noxPos) * 0.5f + Vector3.up * 0.45f;
            if (!IsPositionBlocked(mid))
                return mid;

            Vector3 liftedMid = mid + Vector3.up * 0.9f;
            if (!IsPositionBlocked(liftedMid))
                return liftedMid;

            return activePos + Vector3.up * 0.35f;
        }

        private Vector3 ResolveSafeExitPosition(Vector3 origin, Vector3 offset)
        {
            Vector3 candidate = origin + offset;
            if (!IsPositionBlocked(candidate))
                return candidate;
            return origin + Vector3.up * 0.35f;
        }

        private static bool IsPositionBlocked(Vector3 pos)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(pos, 0.34f);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;
                if (hit.GetComponent<CharacterBase>() != null || hit.GetComponentInParent<CharacterBase>() != null)
                    continue;
                if (!hit.isTrigger)
                    return true;

                HazardZone hz = hit.GetComponent<HazardZone>();
                if (hz == null) hz = hit.GetComponentInParent<HazardZone>();
                if (hz != null && hz.Type == HazardZone.HazardType.DeepWater)
                    return true;
            }
            return false;
        }

        private void SpawnEclipseWaveVisuals(Vector3 center)
        {
            if (bloomVfxPrefab != null)
            {
                Instantiate(bloomVfxPrefab, center, Quaternion.identity);
            }
            if (igniteVfxPrefab != null)
            {
                Instantiate(igniteVfxPrefab, center, Quaternion.identity);
            }

            SwitchEnergyRing.Spawn(center, new Color(1.0f, 0.88f, 0.44f, 0.96f), 0.35f, eclipseRadius * 0.72f, 0.55f, 0.30f);
            SwitchEnergyRing.Spawn(center, new Color(0.58f, 0.44f, 0.98f, 0.92f), 0.30f, eclipseRadius * 0.95f, 0.65f, 0.28f);

            if (eclipseWaveSprite != null)
            {
                GameObject waveGo = new GameObject("EclipseWaveVisual");
                waveGo.transform.position = center;
                SpriteRenderer sr = waveGo.AddComponent<SpriteRenderer>();
                sr.sprite = eclipseWaveSprite;
                sr.sortingOrder = 15;
                sr.color = new Color(1f, 0.97f, 0.92f, 0.95f);
                StartCoroutine(ExpandEclipseWaveRoutine(waveGo, sr));
            }
        }

        private IEnumerator ExpandEclipseWaveRoutine(GameObject waveGo, SpriteRenderer sr)
        {
            float duration = 0.62f;
            float elapsed = 0f;
            float startScale = 0.45f;
            float endScale = eclipseRadius * 0.62f;

            while (elapsed < duration && waveGo != null)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float easeOut = 1f - Mathf.Pow(1f - t, 3f);

                float scale = Mathf.Lerp(startScale, endScale, easeOut);
                waveGo.transform.localScale = new Vector3(scale, scale, 1f);
                waveGo.transform.Rotate(0f, 0f, 55f * Time.unscaledDeltaTime);

                if (sr != null)
                {
                    Color c = sr.color;
                    c.a = (1f - t * t) * 0.94f;
                    sr.color = c;
                }
                yield return null;
            }

            if (waveGo != null)
            {
                Destroy(waveGo);
            }
        }

        private void ApplyEclipseWorldEffects(Vector3 center, NoxController nox)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(center, eclipseRadius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D hit = hits[i];
                if (hit == null) continue;

                DestructibleObstacle obs = hit.GetComponent<DestructibleObstacle>();
                if (obs == null) obs = hit.GetComponentInParent<DestructibleObstacle>();
                if (obs != null && obs.CanNoxDestroy())
                {
                    obs.OnNoxDestroy(nox, false);
                }

                HazardZone hz = hit.GetComponent<HazardZone>();
                if (hz == null) hz = hit.GetComponentInParent<HazardZone>();
                if (hz != null && hz.Type == HazardZone.HazardType.Moonbeam)
                {
                    hz.SuppressTemporarily(hazardSuppressDuration);
                }
            }
        }
    }
}
