
using UnityEngine;

public static class LevelTimeRecordManager
{
    private const string BestTimePrefix = "PeekOrDie_BestTime_";

    private static string GetKey(string sceneName)
    {
        return BestTimePrefix + sceneName;
    }

    public static bool TryGetBestTime(
        string sceneName,
        out float bestTime)
    {
        bestTime = 0f;

        if (string.IsNullOrWhiteSpace(sceneName))
            return false;

        string key = GetKey(sceneName);

        if (!PlayerPrefs.HasKey(key))
            return false;

        bestTime = PlayerPrefs.GetFloat(key);
        return true;
    }

    public static float RecordCompletion(
        string sceneName,
        float completionTime)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return completionTime;

        completionTime = Mathf.Max(0f, completionTime);

        string key = GetKey(sceneName);

        bool hasRecord = PlayerPrefs.HasKey(key);

        float currentBest = hasRecord
            ? PlayerPrefs.GetFloat(key)
            : float.MaxValue;

        if (!hasRecord || completionTime < currentBest)
        {
            PlayerPrefs.SetFloat(key, completionTime);
            PlayerPrefs.Save();

            Debug.Log(
                $"[Record] Best Time mới của {sceneName}: " +
                LevelTimer.FormatTime(completionTime)
            );

            return completionTime;
        }

        return currentBest;
    }
}
