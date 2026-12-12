using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MatchstickAndInk
{
    /// <summary>
    /// Central game state coordinator: manages the shared 3-heart (6 half-heart) health pool,
    /// shared ability energy bar, Light Sparks, clear timer, active checkpoint position, and level progression.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    [DefaultExecutionOrder(-90)]
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Shared Health Settings")]
        [Tooltip("6 half-hearts equals 3 full watercolor hearts on the HUD.")]
        [SerializeField] private int maxHalfHearts = 6;
        [SerializeField] private int startingHalfHearts = 6;

        [Header("Ability Energy Bar")]
        [SerializeField] private float maxAbilityEnergy = 100f;
        [SerializeField] private float energyRegenDelay = 1.6f;
        [SerializeField] private float energyRegenRate = 10f;

        [Header("Level Info & Progression")]
        [SerializeField] private int levelNumber = 1;
        [SerializeField] private int totalLevels = 10;
        [SerializeField] private string levelDisplayName = "Uyanış Çayırı";
        [SerializeField] private string biomeDisplayName = "Serin Sabah Sisi";
        [SerializeField] private string levelIntroQuote = "";
        [SerializeField] private float levelIntroDuration = 2.4f;
        [SerializeField] private string nextSceneName = "";
        [SerializeField] private int totalSparksInLevel = 3;

        [Header("Respawn References")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Transform initialSpawnPoint;
        [SerializeField] private Vector3 noxSpawnOffset = new Vector3(-1.4f, 0f, 0f);

        private Vector3 _currentCheckpointPos;
        private float _energyRegenCooldown;

        public int MaxHalfHearts => maxHalfHearts;
        public int CurrentHalfHearts { get; private set; }
        public float MaxAbilityEnergy => maxAbilityEnergy;
        public float CurrentAbilityEnergy { get; private set; }
        public float NormalizedAbilityEnergy => maxAbilityEnergy > 0.01f ? Mathf.Clamp01(CurrentAbilityEnergy / maxAbilityEnergy) : 0f;
        public bool IsResonanceReady => !IsLevelCompleted && CurrentAbilityEnergy + 0.01f >= maxAbilityEnergy;
        public int LevelNumber => levelNumber;
        public int TotalLevels => totalLevels;
        public string LevelDisplayName => levelDisplayName;
        public string BiomeDisplayName => biomeDisplayName;
        public string LevelIntroQuote => levelIntroQuote;
        public float LevelIntroDuration => levelIntroDuration;
        public string NextSceneName => nextSceneName;
        public bool HasNextLevel => !string.IsNullOrEmpty(nextSceneName);
        public bool IsLevelCompleted { get; private set; }
        public int SparksCollectedThisLevel { get; private set; }
        public int TotalSparksInLevel => totalSparksInLevel;
        public float LevelElapsedTime { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action<float, float> OnAbilityEnergyChanged;
        public event Action OnAbilityEnergyInsufficient;
        public event Action<int, int> OnSparksChanged;
        public event Action<Vector3> OnCheckpointChanged;
        public event Action<Vector3> OnCharactersRespawned;
        public event Action OnLevelCompleted;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            CurrentHalfHearts = Mathf.Clamp(startingHalfHearts, 1, maxHalfHearts);
            CurrentAbilityEnergy = maxAbilityEnergy;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (initialSpawnPoint != null)
            {
                _currentCheckpointPos = initialSpawnPoint.position;
            }
            else if (characterSwitcher != null && characterSwitcher.Luma != null)
            {
                _currentCheckpointPos = characterSwitcher.Luma.transform.position;
            }

            OnHealthChanged?.Invoke(CurrentHalfHearts, maxHalfHearts);
            OnAbilityEnergyChanged?.Invoke(CurrentAbilityEnergy, maxAbilityEnergy);
            OnSparksChanged?.Invoke(SparksCollectedThisLevel, totalSparksInLevel);
        }

        private void Update()
        {
            if (!IsLevelCompleted)
            {
                LevelElapsedTime += Time.deltaTime;

                if (CurrentAbilityEnergy < maxAbilityEnergy)
                {
                    if (_energyRegenCooldown > 0f)
                    {
                        _energyRegenCooldown = Mathf.Max(0f, _energyRegenCooldown - Time.deltaTime);
                    }
                    else if (energyRegenRate > 0f)
                    {
                        CurrentAbilityEnergy = Mathf.Min(maxAbilityEnergy, CurrentAbilityEnergy + energyRegenRate * Time.deltaTime);
                        OnAbilityEnergyChanged?.Invoke(CurrentAbilityEnergy, maxAbilityEnergy);
                    }
                }
            }
        }

        public void CollectSpark()
        {
            if (IsLevelCompleted) return;
            SparksCollectedThisLevel = Mathf.Min(totalSparksInLevel, SparksCollectedThisLevel + 1);
            OnSparksChanged?.Invoke(SparksCollectedThisLevel, totalSparksInLevel);
        }

        public void TakeDamage(int halfHearts)
        {
            if (IsLevelCompleted || halfHearts <= 0) return;

            CurrentHalfHearts = Mathf.Max(0, CurrentHalfHearts - halfHearts);
            OnHealthChanged?.Invoke(CurrentHalfHearts, maxHalfHearts);

            if (CurrentHalfHearts <= 0)
            {
                RespawnCharacters();
            }
        }

        public void Heal(int halfHearts)
        {
            if (halfHearts <= 0) return;
            int previous = CurrentHalfHearts;
            CurrentHalfHearts = Mathf.Min(maxHalfHearts, CurrentHalfHearts + halfHearts);
            if (CurrentHalfHearts != previous)
            {
                OnHealthChanged?.Invoke(CurrentHalfHearts, maxHalfHearts);
            }
        }

        public void FullHeal()
        {
            Heal(maxHalfHearts);
        }

        public bool HasAbilityEnergy(float cost) => CurrentAbilityEnergy + 0.001f >= cost;

        public void NotifyAbilityEnergyInsufficient()
        {
            OnAbilityEnergyInsufficient?.Invoke();
        }

        public bool TryConsumeAbilityEnergy(float amount)
        {
            if (IsLevelCompleted) return false;
            if (amount <= 0f) return true;

            if (CurrentAbilityEnergy + 0.001f < amount)
            {
                OnAbilityEnergyInsufficient?.Invoke();
                return false;
            }

            CurrentAbilityEnergy = Mathf.Max(0f, CurrentAbilityEnergy - amount);
            _energyRegenCooldown = energyRegenDelay;
            OnAbilityEnergyChanged?.Invoke(CurrentAbilityEnergy, maxAbilityEnergy);
            return true;
        }

        public void ConsumeAbilityEnergy(float amount)
        {
            TryConsumeAbilityEnergy(amount);
        }

        public void RestoreAbilityEnergy(float amount)
        {
            if (amount <= 0f) return;
            float previous = CurrentAbilityEnergy;
            CurrentAbilityEnergy = Mathf.Min(maxAbilityEnergy, CurrentAbilityEnergy + amount);
            if (!Mathf.Approximately(CurrentAbilityEnergy, previous))
            {
                OnAbilityEnergyChanged?.Invoke(CurrentAbilityEnergy, maxAbilityEnergy);
            }
        }

        public void RefillAbilityEnergy()
        {
            _energyRegenCooldown = 0f;
            CurrentAbilityEnergy = maxAbilityEnergy;
            OnAbilityEnergyChanged?.Invoke(CurrentAbilityEnergy, maxAbilityEnergy);
        }

        public void SetCheckpoint(Vector3 worldPos)
        {
            _currentCheckpointPos = worldPos;
            OnCheckpointChanged?.Invoke(worldPos);
        }

        public void RespawnCharacters(bool refillHealth = true)
        {
            if (refillHealth)
            {
                CurrentHalfHearts = maxHalfHearts;
                OnHealthChanged?.Invoke(CurrentHalfHearts, maxHalfHearts);
                RefillAbilityEnergy();
            }

            if (characterSwitcher == null) return;

            if (characterSwitcher.Luma != null)
            {
                characterSwitcher.Luma.TeleportTo(_currentCheckpointPos + new Vector3(0.5f, 0.85f, 0f));
            }
            if (characterSwitcher.Nox != null)
            {
                characterSwitcher.Nox.TeleportTo(_currentCheckpointPos + noxSpawnOffset + new Vector3(-0.2f, 1.45f, 0f));
            }

            OnCharactersRespawned?.Invoke(_currentCheckpointPos);
        }

        public void CompleteLevel()
        {
            if (IsLevelCompleted) return;
            IsLevelCompleted = true;
            RefillAbilityEnergy();
            ProgressManager.RecordLevelCompletion(levelNumber, SparksCollectedThisLevel, LevelElapsedTime);
            OnLevelCompleted?.Invoke();
        }

        public void LoadNextLevel()
        {
            if (!string.IsNullOrEmpty(nextSceneName))
            {
                SceneTransitionFader.LoadSceneWithFade(nextSceneName);
                return;
            }

            int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
            if (nextIndex < SceneManager.sceneCountInBuildSettings)
            {
                SceneTransitionFader.LoadSceneWithFade(nextIndex);
            }
            else if (SceneManager.sceneCountInBuildSettings > 0)
            {
                SceneTransitionFader.LoadSceneWithFade(0);
            }
        }

        public void LoadMainMenu()
        {
            SceneTransitionFader.LoadSceneWithFade("MainMenu");
        }

        public void RestartFromLevel1()
        {
            SceneTransitionFader.LoadSceneWithFade("Level1_Tutorial");
        }

        public void RestartCurrentLevel()
        {
            SceneTransitionFader.LoadSceneWithFade(SceneManager.GetActiveScene().name);
        }
    }
}
