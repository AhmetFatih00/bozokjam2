using System;
using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Central game state coordinator: manages the shared 3-heart (6 half-heart) health pool,
    /// active checkpoint position, respawn flow, and level completion state.
    /// </summary>
#if UNITY_6000_7_OR_NEWER
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
#endif
    public partial class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Shared Health Settings")]
        [Tooltip("6 half-hearts equals 3 full watercolor hearts on the HUD.")]
        [SerializeField] private int maxHalfHearts = 6;
        [SerializeField] private int startingHalfHearts = 6;

        [Header("Respawn References")]
        [SerializeField] private CharacterSwitcher characterSwitcher;
        [SerializeField] private Transform initialSpawnPoint;
        [SerializeField] private Vector3 noxSpawnOffset = new Vector3(-1.4f, 0f, 0f);

        private Vector3 _currentCheckpointPos;

        public int MaxHalfHearts => maxHalfHearts;
        public int CurrentHalfHearts { get; private set; }
        public bool IsLevelCompleted { get; private set; }

        public event Action<int, int> OnHealthChanged;
        public event Action<Vector3> OnCheckpointChanged;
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
            }

            if (characterSwitcher == null) return;

            if (characterSwitcher.Luma != null)
            {
                characterSwitcher.Luma.TeleportTo(_currentCheckpointPos + new Vector3(0.75f, 0.75f, 0f));
            }
            if (characterSwitcher.Nox != null)
            {
                characterSwitcher.Nox.TeleportTo(_currentCheckpointPos + noxSpawnOffset + new Vector3(0f, 0.35f, 0f));
            }
        }

        public void CompleteLevel()
        {
            if (IsLevelCompleted) return;
            IsLevelCompleted = true;
            OnLevelCompleted?.Invoke();
        }
    }
}
