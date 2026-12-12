using UnityEngine;

namespace MatchstickAndInk
{
    /// <summary>
    /// Persistent PlayerPrefs progress tracker for level completions, collected Light Sparks, and best clear times.
    /// </summary>
    public static class ProgressManager
    {
        private const string CompletedPrefix = "MI_LevelCompleted_";
        private const string SparksPrefix = "MI_LevelSparks_";
        private const string BestTimePrefix = "MI_LevelBestTime_";

        public static bool IsLevelCompleted(int levelNumber)
        {
            return PlayerPrefs.GetInt(CompletedPrefix + levelNumber, 0) == 1;
        }

        public static int GetBestSparks(int levelNumber)
        {
            return Mathf.Clamp(PlayerPrefs.GetInt(SparksPrefix + levelNumber, 0), 0, 3);
        }

        public static float GetBestTime(int levelNumber)
        {
            return PlayerPrefs.GetFloat(BestTimePrefix + levelNumber, 0f);
        }

        public static void RecordLevelCompletion(int levelNumber, int sparksCollected, float elapsedSeconds)
        {
            if (levelNumber <= 0) return;

            PlayerPrefs.SetInt(CompletedPrefix + levelNumber, 1);

            int clampedSparks = Mathf.Clamp(sparksCollected, 0, 3);
            int prevSparks = GetBestSparks(levelNumber);
            if (clampedSparks > prevSparks)
            {
                PlayerPrefs.SetInt(SparksPrefix + levelNumber, clampedSparks);
            }

            if (elapsedSeconds > 0.05f)
            {
                float prevTime = GetBestTime(levelNumber);
                if (prevTime <= 0f || elapsedSeconds < prevTime)
                {
                    PlayerPrefs.SetFloat(BestTimePrefix + levelNumber, elapsedSeconds);
                }
            }

            PlayerPrefs.Save();
        }

        public static int GetTotalSparksCollected(int totalLevels = 10)
        {
            int total = 0;
            for (int i = 1; i <= totalLevels; i++)
            {
                total += GetBestSparks(i);
            }
            return total;
        }

        public static int GetTotalCompletedLevels(int totalLevels = 10)
        {
            int total = 0;
            for (int i = 1; i <= totalLevels; i++)
            {
                if (IsLevelCompleted(i)) total++;
            }
            return total;
        }

        public static float GetTotalBestTime(int totalLevels = 10)
        {
            float total = 0f;
            for (int i = 1; i <= totalLevels; i++)
            {
                float t = GetBestTime(i);
                if (t > 0f) total += t;
            }
            return total;
        }

        public static string FormatTime(float seconds)
        {
            if (seconds < 0f) seconds = 0f;
            int totalSecs = Mathf.FloorToInt(seconds);
            int mins = totalSecs / 60;
            int secs = totalSecs % 60;
            return $"{mins:00}:{secs:00}";
        }
    }
}
