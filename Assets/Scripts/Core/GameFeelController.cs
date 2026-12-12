using System.Collections;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Coordinates tactile combat/destruction micro-feedback: camera shake and brief unscaled hit-stop.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class GameFeelController : MonoBehaviour
    {
        public static GameFeelController Instance { get; private set; }

        private CameraFollow2D _cameraFollow;
        private bool _hitStopActive;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResolveCameraFollow();
        }

        private void OnDestroy()
        {
            if (_hitStopActive && Time.timeScale == 0f)
            {
                Time.timeScale = 1f;
                _hitStopActive = false;
            }
            if (Instance == this) Instance = null;
        }

        private void ResolveCameraFollow()
        {
            if (_cameraFollow != null) return;
            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                _cameraFollow = mainCam.GetComponent<CameraFollow2D>();
            }
        }

        public void TriggerImpact(float shakeIntensity, float shakeDuration, float hitStopDuration = 0f)
        {
            ResolveCameraFollow();
            if (_cameraFollow != null && shakeIntensity > 0f && shakeDuration > 0f)
            {
                _cameraFollow.AddShake(shakeIntensity, shakeDuration);
            }

            if (hitStopDuration > 0.005f && Time.timeScale > 0.01f && !_hitStopActive)
            {
                StartCoroutine(HitStopRoutine(hitStopDuration));
            }
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            _hitStopActive = true;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            UIManager ui = FindAnyObjectByType<UIManager>();
            if (Time.timeScale == 0f && (ui == null || !ui.IsPaused))
            {
                Time.timeScale = 1f;
            }
            _hitStopActive = false;
        }
    }
}
