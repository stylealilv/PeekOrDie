
using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(SaveableEntity))]
public class LevelTimer : MonoBehaviour
{
    public static LevelTimer Instance { get; private set; }

    [Header("Gameplay Timer UI")]
    [SerializeField] private TMP_Text timerText;

    private float elapsedSeconds;
    private bool isCompleted;
    private int lastDisplayedSecond = -1;

    public float ElapsedSeconds => elapsedSeconds;
    public bool IsCompleted => isCompleted;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogError(
                "[LevelTimer] Có nhiều LevelTimer trong Scene!",
                this
            );

            enabled = false;
            return;
        }

        Instance = this;
        UpdateTimerUI(true);
    }

    private void Update()
    {
        if (isCompleted)
            return;

        // Time.deltaTime tự dừng khi Time.timeScale = 0.
        elapsedSeconds += Time.deltaTime;

        UpdateTimerUI();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>
    /// Khôi phục thời gian đã lưu khi Resume.
    /// </summary>
    public void RestoreElapsedTime(float savedSeconds)
    {
        elapsedSeconds = Mathf.Max(0f, savedSeconds);
        isCompleted = false;

        UpdateTimerUI(true);

        Debug.Log(
            "[LevelTimer] Đã khôi phục thời gian: " +
            FormatTime(elapsedSeconds)
        );
    }

    /// <summary>
    /// Dừng đồng hồ và lưu kỉ lục nếu thời gian hiện tại tốt hơn.
    /// Trả về Best Time của Scene hiện tại.
    /// </summary>
    public float CompleteAndGetBestTime()
    {
        string sceneName = SceneManager.GetActiveScene().name;

        if (isCompleted)
        {
            if (LevelTimeRecordManager.TryGetBestTime(
                sceneName,
                out float existingBest))
            {
                return existingBest;
            }

            return elapsedSeconds;
        }

        isCompleted = true;

        return LevelTimeRecordManager.RecordCompletion(
            sceneName,
            elapsedSeconds
        );
    }

    /// <summary>
    /// Đặt lại đồng hồ về 0.
    /// Dùng khi bắt đầu một lượt chơi mới.
    /// </summary>
    public void ResetTimer()
    {
        elapsedSeconds = 0f;
        isCompleted = false;

        UpdateTimerUI(true);
    }

    private void UpdateTimerUI(bool forceUpdate = false)
    {
        if (timerText == null)
            return;

        int currentSecond = Mathf.FloorToInt(elapsedSeconds);

        if (!forceUpdate && currentSecond == lastDisplayedSecond)
            return;

        lastDisplayedSecond = currentSecond;
        timerText.text = FormatTime(elapsedSeconds);
    }

    public static string FormatTime(float seconds)
    {
        seconds = Mathf.Max(0f, seconds);

        TimeSpan time = TimeSpan.FromSeconds(seconds);

        int totalHours = (int)time.TotalHours;

        return string.Format(
            "{0:00}:{1:00}:{2:00}",
            totalHours,
            time.Minutes,
            time.Seconds
        );
    }
}
