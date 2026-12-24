using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VictoryManager : MonoBehaviour
{
    public static VictoryManager Instance { get; private set; }

    [Header("Gameplay Timer UI")]
    [SerializeField] private GameObject timerTextObject;

    [Header("Victory UI")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject nextLevelButton;

    [Header("Victory Time UI")]
    [SerializeField] private TMP_Text completionTimeText;
    [SerializeField] private TMP_Text bestTimeText;

    [Header("Next Level Settings")]
    [Tooltip("Để trống nếu đây là Level cuối cùng.")]
    [SerializeField] private string nextLevelSceneName = "Level 2";

    private bool isVictory;
    private bool multiplayerVictory;

    public bool IsVictory => isVictory;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        isVictory = false;
        multiplayerVictory = false;

        if (timerTextObject != null)
            timerTextObject.SetActive(true);

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (nextLevelButton != null)
        {
            nextLevelButton.SetActive(
                !string.IsNullOrWhiteSpace(nextLevelSceneName)
            );
        }
    }

    private void Update()
    {
        if (!isVictory || multiplayerVictory)
            return;

        if (Input.GetKeyDown(KeyCode.R))
            RestartCurrentLevel();
    }

    // ==========================================
    // SINGLEPLAYER VICTORY
    // ==========================================

    public void ShowVictory()
    {
        if (isVictory)
            return;

        multiplayerVictory = false;

        UpdateVictoryTimeUI();

        DisplayVictory();
    }

    // ==========================================
    // MULTIPLAYER VICTORY
    // ==========================================

    public void ShowMultiplayerVictory()
    {
        if (isVictory)
            return;

        multiplayerVictory = true;

        // Chưa ghi kỉ lục Multiplayer.
        if (completionTimeText != null)
            completionTimeText.text = "Nhiệm vụ hoàn thành!";

        if (bestTimeText != null)
            bestTimeText.text = string.Empty;

        if (nextLevelButton != null)
            nextLevelButton.SetActive(false);

        DisplayVictory();
    }

    // ==========================================
    // SHARED VICTORY UI
    // ==========================================

    private void DisplayVictory()
    {
        isVictory = true;

        Time.timeScale = 0f;

        if (timerTextObject != null)
            timerTextObject.SetActive(false);

        if (victoryPanel != null)
            victoryPanel.SetActive(true);

        Debug.Log("[Victory] Hiện bảng thắng.");
    }

    // ==========================================
    // SINGLEPLAYER TIME RECORD
    // ==========================================

    private void UpdateVictoryTimeUI()
    {
        string sceneName =
            SceneManager.GetActiveScene().name;

        LevelTimer timer = LevelTimer.Instance;

        if (timer == null)
        {
            Debug.LogError(
                "[Victory] Không tìm thấy LevelTimer!"
            );

            if (completionTimeText != null)
                completionTimeText.text = "Thời gian: --:--:--";

            if (bestTimeText != null)
                bestTimeText.text = "Kỉ lục: --:--:--";

            return;
        }

        float completionTime = timer.ElapsedSeconds;

        timer.CompleteAndGetBestTime();

        bool hasBest =
            LevelTimeRecordManager.TryGetBestTime(
                sceneName,
                out float bestTime
            );

        if (completionTimeText != null)
        {
            completionTimeText.text =
                "Thời gian: " +
                LevelTimer.FormatTime(completionTime);
        }

        if (bestTimeText != null)
        {
            bestTimeText.text = hasBest
                ? "Kỉ lục: " + LevelTimer.FormatTime(bestTime)
                : "Kỉ lục: --:--:--";
        }
    }

    // ==========================================
    // NEXT LEVEL - SINGLEPLAYER
    // ==========================================

    public void NextLevel()
    {
        if (!isVictory || multiplayerVictory)
            return;

        if (string.IsNullOrWhiteSpace(nextLevelSceneName))
            return;

        if (GameSaveSystem.Instance == null)
        {
            Debug.LogError(
                "[Victory] Không tìm thấy GameSaveSystem!"
            );

            return;
        }

        Time.timeScale = 1f;

        GameSaveSystem.Instance.GoToNextLevel(
            nextLevelSceneName
        );
    }

    // ==========================================
    // MAIN MENU - SINGLEPLAYER
    // ==========================================

    public void ReturnToMainMenu()
    {
        if (!isVictory || multiplayerVictory)
            return;

        if (GameSaveSystem.Instance == null)
        {
            Debug.LogError(
                "[Victory] Không tìm thấy GameSaveSystem!"
            );

            return;
        }

        Time.timeScale = 1f;

        if (!string.IsNullOrWhiteSpace(nextLevelSceneName))
        {
            GameSaveSystem.Instance.CompleteLevelAndReturnToMenu(
                nextLevelSceneName
            );
        }
        else
        {
            GameSaveSystem.Instance.ReturnToMainMenuAfterGameOver();
        }
    }

    // ==========================================
    // RESTART - SINGLEPLAYER
    // ==========================================

    private void RestartCurrentLevel()
    {
        Time.timeScale = 1f;

        string currentScene =
            SceneManager.GetActiveScene().name;

        SceneManager.LoadScene(currentScene);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}