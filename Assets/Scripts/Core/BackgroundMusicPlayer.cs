using UnityEngine;
using UnityEngine.SceneManagement;

namespace MatchstickAndInk
{
    /// <summary>
    /// Persistent background music & audio preferences controller that auto-bootstraps across scenes,
    /// continuously loops background music, and persists Music/SFX volumes and Mute state via PlayerPrefs.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AudioSource))]
    public partial class BackgroundMusicPlayer : MonoBehaviour
    {
        private const string DefaultResourcePath = "Audio/BackgroundMusic";
        private const string MusicVolumeKey = "MI_MusicVolume";
        private const string SfxVolumeKey = "MI_SfxVolume";
        private const string MutedKey = "MI_AudioMuted";

        public static BackgroundMusicPlayer Instance { get; private set; }

        [Header("Background Music & SFX Settings")]
        [SerializeField] private AudioClip musicClip;
        [SerializeField, Range(0f, 1f)] private float volume = 0.6f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.85f;

        private AudioSource _audioSource;
        private AudioSource _sfxSource;
        private bool _isPaused;
        private bool _isMuted;

        public float Volume
        {
            get => volume;
            set => SetVolume(value);
        }

        public float SfxVolume
        {
            get => sfxVolume;
            set => SetSfxVolume(value);
        }

        public bool IsMuted
        {
            get => _isMuted;
            set => SetMuted(value);
        }

        public static float SavedMusicVolume => PlayerPrefs.GetFloat(MusicVolumeKey, 0.6f);
        public static float SavedSfxVolume => PlayerPrefs.GetFloat(SfxVolumeKey, 0.85f);
        public static bool SavedMuted => PlayerPrefs.GetInt(MutedKey, 0) == 1;

        public bool IsPlaying => _audioSource != null && _audioSource.isPlaying;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            if (FindAnyObjectByType<BackgroundMusicPlayer>() != null) return;

            var go = new GameObject("BackgroundMusicPlayer");
            go.AddComponent<BackgroundMusicPlayer>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            volume = SavedMusicVolume;
            sfxVolume = SavedSfxVolume;
            _isMuted = SavedMuted;

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
            }

            ConfigureAudioSource();
            EnsureSfxSource();

            if (musicClip == null)
            {
                musicClip = Resources.Load<AudioClip>(DefaultResourcePath);
            }

            if (musicClip == null)
            {
                Debug.LogWarning($"[BackgroundMusicPlayer] AudioClip not found at Resources/{DefaultResourcePath}.");
                return;
            }

            _audioSource.clip = musicClip;
            _audioSource.Play();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
            AudioSettings.OnAudioConfigurationChanged += HandleAudioConfigurationChanged;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            AudioSettings.OnAudioConfigurationChanged -= HandleAudioConfigurationChanged;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void OnValidate()
        {
            volume = Mathf.Clamp01(volume);
            sfxVolume = Mathf.Clamp01(sfxVolume);
            if (_audioSource != null)
            {
                _audioSource.volume = _isMuted ? 0f : volume;
            }
        }

        public static void PlaySfx(AudioClip clip, float sfxScale = 1f)
        {
            if (clip == null) return;
            float globalSfx = Instance != null
                ? (Instance._isMuted ? 0f : Instance.sfxVolume)
                : (SavedMuted ? 0f : SavedSfxVolume);
            float effectiveVolume = Mathf.Clamp01(sfxScale) * globalSfx;
            if (effectiveVolume <= 0.001f) return;

            if (Instance != null)
            {
                Instance.EnsureSfxSource();
                Instance._sfxSource.PlayOneShot(clip, effectiveVolume);
                return;
            }

            GameObject tempGo = new GameObject("OneShotSfx");
            AudioSource tempSource = tempGo.AddComponent<AudioSource>();
            tempSource.playOnAwake = false;
            tempSource.loop = false;
            tempSource.spatialBlend = 0f;
            tempSource.volume = effectiveVolume;
            tempSource.PlayOneShot(clip);
            Destroy(tempGo, clip.length + 0.1f);
        }

        public void SetVolume(float newVolume)
        {
            volume = Mathf.Clamp01(newVolume);
            PlayerPrefs.SetFloat(MusicVolumeKey, volume);
            PlayerPrefs.Save();
            if (_audioSource != null)
            {
                _audioSource.volume = _isMuted ? 0f : volume;
            }
        }

        public void SetSfxVolume(float newSfxVolume)
        {
            sfxVolume = Mathf.Clamp01(newSfxVolume);
            PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
            PlayerPrefs.Save();
        }

        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            PlayerPrefs.SetInt(MutedKey, _isMuted ? 1 : 0);
            PlayerPrefs.Save();
            if (_audioSource != null)
            {
                _audioSource.volume = _isMuted ? 0f : volume;
            }
        }

        public void Pause()
        {
            _isPaused = true;
            if (_audioSource != null)
            {
                _audioSource.Pause();
            }
        }

        public void Resume()
        {
            _isPaused = false;
            if (_audioSource == null || _audioSource.clip == null) return;

            _audioSource.loop = true;
            _audioSource.UnPause();
            if (!_audioSource.isPlaying)
            {
                _audioSource.Play();
            }
        }

        private void ConfigureAudioSource()
        {
            _audioSource.playOnAwake = false;
            _audioSource.loop = true;
            _audioSource.spatialBlend = 0f;
            _audioSource.ignoreListenerPause = true;
            _audioSource.volume = _isMuted ? 0f : Mathf.Clamp01(volume);
        }

        private void EnsureSfxSource()
        {
            if (_sfxSource != null) return;
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = 1f;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsurePlayingIfUnpaused();
        }

        private void HandleAudioConfigurationChanged(bool deviceWasChanged)
        {
            EnsurePlayingIfUnpaused();
        }

        private void EnsurePlayingIfUnpaused()
        {
            if (_isPaused || _audioSource == null || _audioSource.clip == null) return;

            if (!_audioSource.isPlaying)
            {
                _audioSource.loop = true;
                _audioSource.Play();
            }
        }
    }
}
