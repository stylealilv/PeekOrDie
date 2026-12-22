
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class VictoryManager : MonoBehaviour
{
    public static VictoryManager Instance { get; private set; }

    [Header("Gameplay UI")]
    [SerializeField] private GameObject gameplayHUD;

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

        if (gameplayHUD != null)
            gameplayHUD.SetActive(true);

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (nextLevelButton != null)
        {
            bool hasNextLevel =
                !string.IsNullOrWhiteSpace(nextLevelSceneName);

            nextLevelButton.SetActive(hasNextLevel);
        }
    }

    private void Update()
    {
        if (!isVictory)
            return;

        if (Input.GetKeyDown(KeyCode.R))
            RestartCurrentLevel();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ShowVictory()
    {
        if (isVictory)
            return;

        // Lấy thời gian và ghi nhận kỉ lục trước khi dừng game.
        UpdateVictoryTimeUI();

        isVictory = true;

        // Dừng gameplay.
        Time.timeScale = 0f;

        // Ẩn HUD đang chơi, bao gồm đồng hồ.
        if (gameplayHUD != null)
            gameplayHUD.SetActive(false);

        // Hiện Victory Panel.
        if (victoryPanel != null)
            victoryPanel.SetActive(true);

        Debug.Log("[Victory] Người chơi đã hoàn thành Level.");
    }

    private void UpdateVictoryTimeUI()
    {
        string sceneName =
            SceneManager.GetActiveScene().name;

        LevelTimer timer = LevelTimer.Instance;

        if (timer == null)
        {
            Debug.LogError(
                "[Victory] Không tìm thấy LevelTimer trong Scene!"
            );

            if (completionTimeText != null)
                completionTimeText.text = "Thời gian: --:--:--";

            if (bestTimeText != null)
                bestTimeText.text = "Kỉ lục: --:--:--";

            return;
        }

        // Thời gian của lượt chơi vừa hoàn thành.
        float completionTime = timer.ElapsedSeconds;

        // Dừng timer và ghi nhận Best Time nếu tốt hơn.
        timer.CompleteAndGetBestTime();

        // Đọc Best Time sau khi đã ghi nhận.
        bool hasBestTime =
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
            bestTimeText.text =
                "Kỉ lục: " +
                (hasBestTime
                    ? LevelTimer.FormatTime(bestTime)
                    : "--:--:--");
        }
    }

    public void NextLevel()
    {
        if (!isVictory)
            return;

        if (string.IsNullOrWhiteSpace(nextLevelSceneName))
        {
            Debug.LogWarning(
                "[Victory] Đây là Level cuối, không có Next Level."
            );
            return;
        }

        GameSaveSystem saveSystem = GameSaveSystem.Instance;

        if (saveSystem == null)
        {
            Debug.LogError(
                "[Victory] Không tìm thấy GameSaveSystem!"
            );
            return;
        }

        Time.timeScale = 1f;

        saveSystem.GoToNextLevel(nextLevelSceneName);
    }

    public void ReturnToMainMenu()
    {
        if (!isVictory)
            return;

        GameSaveSystem saveSystem = GameSaveSystem.Instance;

        if (saveSystem == null)
        {
            Debug.LogError(
                "[Victory] Không tìm thấy GameSaveSystem!"
            );
            return;
        }

        Time.timeScale = 1f;

        if (!string.IsNullOrWhiteSpace(nextLevelSceneName))
        {
            // Còn Level tiếp theo: giữ run để Resume vào Level tiếp.
            saveSystem.CompleteLevelAndReturnToMenu(
                nextLevelSceneName
            );
        }
        else
        {
            // Level cuối: kết thúc run.
            // Best Time vẫn được lưu riêng trong PlayerPrefs.
            saveSystem.ReturnToMainMenuAfterGameOver();
        }
    }

    private void RestartCurrentLevel()
    {
        Time.timeScale = 1f;

        string currentScene =
            SceneManager.GetActiveScene().name;

        SceneManager.LoadScene(currentScene);
    }
}
