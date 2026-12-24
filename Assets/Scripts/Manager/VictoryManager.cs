using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Netcode;

public class VictoryManager : MonoBehaviour
{
    public static VictoryManager Instance { get; private set; }

    [Header("Gameplay Timer UI")]
    [SerializeField] private GameObject timerTextObject;

    [Header("Victory UI")]
    [SerializeField] private GameObject victoryPanel;
    [SerializeField] private GameObject nextLevelButton;
    [SerializeField] private GameObject restartLevelButton;

    [Header("Victory Time UI")]
    [SerializeField] private TMP_Text completionTimeText;
    [SerializeField] private TMP_Text bestTimeText;

    [Header("Singleplayer Next Level")]
    [SerializeField] private string nextLevelSceneName = "Level 2";

    private bool isVictory;
    private bool multiplayerVictory;
    private bool returningToMenu;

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
        returningToMenu = false;

        if (timerTextObject != null)
            timerTextObject.SetActive(true);

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        if (restartLevelButton != null)
            restartLevelButton.SetActive(true);

        NetworkManager manager = NetworkManager.Singleton;

        bool isMultiplayer =
            manager != null && manager.IsListening;

        if (isMultiplayer)
        {
            ConfigureMultiplayerButtons();
        }
        else
        {
            ConfigureSingleplayerButtons();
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
    // SINGLEPLAYER
    // ==========================================

    public void ShowVictory()
    {
        if (isVictory)
            return;

        multiplayerVictory = false;

        UpdateSingleplayerTimeUI();
        ConfigureSingleplayerButtons();
        DisplayVictory();
    }

    private void ConfigureSingleplayerButtons()
    {
        if (nextLevelButton != null)
        {
            nextLevelButton.SetActive(
                !string.IsNullOrWhiteSpace(nextLevelSceneName)
            );

            Button button = nextLevelButton.GetComponent<Button>();

            if (button != null)
                button.interactable = true;
        }

        if (restartLevelButton != null)
        {
            restartLevelButton.SetActive(true);

            Button button =
                restartLevelButton.GetComponent<Button>();

            if (button != null)
                button.interactable = true;
        }
    }

    private void UpdateSingleplayerTimeUI()
    {
        LevelTimer timer = LevelTimer.Instance;

        if (timer == null)
        {
            Debug.LogError("[Victory] Không tìm thấy LevelTimer!");

            if (completionTimeText != null)
                completionTimeText.text = "Thời gian: --:--:--";

            if (bestTimeText != null)
                bestTimeText.text = "Kỉ lục: --:--:--";

            return;
        }

        float completionTime = timer.ElapsedSeconds;
        float bestTime = timer.CompleteAndGetBestTime();

        SetTimeTexts(completionTime, bestTime);
    }

    // ==========================================
    // MULTIPLAYER
    // ==========================================

    public void ShowMultiplayerVictory(float completionTime)
    {
        if (isVictory)
            return;

        multiplayerVictory = true;

        string recordKey =
            "Multiplayer_" + SceneManager.GetActiveScene().name;

        float bestTime = LevelTimeRecordManager.RecordCompletion(
            recordKey,
            completionTime
        );

        SetTimeTexts(completionTime, bestTime);
        ConfigureMultiplayerButtons();
        DisplayVictory();
    }

    private void ConfigureMultiplayerButtons()
    {
        NetworkManager manager = NetworkManager.Singleton;

        bool isHost =
            manager != null && manager.IsHost;

        NetworkLevelLauncher launcher = GetNetworkLauncher();

        // Launcher chỉ trả về true ở Level 1
        // khi có scene tiếp theo hợp lệ.
        bool hasNextLevel =
            launcher != null &&
            launcher.HasNextMultiplayerLevel;

        // Next Level ẩn hoàn toàn ở Level 2.
        if (nextLevelButton != null)
        {
            nextLevelButton.SetActive(hasNextLevel);

            Button button =
                nextLevelButton.GetComponent<Button>();

            if (button != null)
                button.interactable = isHost && hasNextLevel;
        }

        // Chơi lại luôn hiện.
        // Host bấm được, Client bị khóa.
        if (restartLevelButton != null)
        {
            restartLevelButton.SetActive(true);

            Button button =
                restartLevelButton.GetComponent<Button>();

            if (button != null)
                button.interactable = isHost;
        }
    }

    // ==========================================
    // TIME UI
    // ==========================================

    private void SetTimeTexts(
        float completionTime,
        float bestTime
    )
    {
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
                LevelTimer.FormatTime(bestTime);
        }
    }

    private void DisplayVictory()
    {
        isVictory = true;

        Time.timeScale = 0f;

        if (timerTextObject != null)
            timerTextObject.SetActive(false);

        if (victoryPanel != null)
            victoryPanel.SetActive(true);
    }

    // ==========================================
    // NEXT LEVEL
    // ==========================================

    public void NextLevel()
    {
        if (!isVictory)
            return;

        if (multiplayerVictory)
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (manager == null || !manager.IsHost)
                return;

            NetworkLevelLauncher launcher = GetNetworkLauncher();

            if (launcher == null)
            {
                Debug.LogError(
                    "[Victory] Không tìm thấy NetworkLevelLauncher!"
                );

                return;
            }

            if (!launcher.HasNextMultiplayerLevel)
                return;

            launcher.StartNextMultiplayerLevel();
            return;
        }

        // Singleplayer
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

        GameSaveSystem.Instance.GoToNextLevel(nextLevelSceneName);
    }

    // ==========================================
    // RESTART
    // ==========================================

    public void RestartLevel()
    {
        if (!isVictory || returningToMenu)
            return;

        if (multiplayerVictory)
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (manager == null || !manager.IsHost)
                return;

            NetworkLevelLauncher launcher = GetNetworkLauncher();

            if (launcher == null)
            {
                Debug.LogError(
                    "[Victory] Không tìm thấy NetworkLevelLauncher!"
                );

                return;
            }

            launcher.RestartMultiplayerLevel();
            return;
        }

        RestartCurrentLevel();
    }

    private void RestartCurrentLevel()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    // ==========================================
    // NETWORK LAUNCHER
    // ==========================================

    private NetworkLevelLauncher GetNetworkLauncher()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null)
            return null;

        return manager.GetComponent<NetworkLevelLauncher>();
    }

    // ==========================================
    // MAIN MENU
    // ==========================================

    public async void ReturnToMainMenu()
    {
        if (!isVictory || returningToMenu)
            return;

        if (multiplayerVictory)
        {
            MultiplayerSessionManager sessionManager =
                MultiplayerSessionManager.Instance;

            if (sessionManager == null)
            {
                Debug.LogError(
                    "[Victory] Không tìm thấy Session Manager!"
                );

                return;
            }

            returningToMenu = true;

            bool success =
                await sessionManager.ReturnToMainMenuAsync();

            if (!success)
            {
                returningToMenu = false;

                Debug.LogError(
                    "[Victory] Không thể về MainMenu."
                );
            }

            return;
        }

        // Singleplayer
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

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}