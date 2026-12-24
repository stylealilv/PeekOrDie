using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Netcode;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private GameObject restartButton;

    [Header("Multiplayer")]
    [SerializeField] private NetworkMissionState networkMission;

    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isGameOver;
    private bool multiplayerGameOver;
    private bool returningToMenu;

    public bool IsGameEnded => isGameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        isGameOver = false;

        if (losePanel != null)
            losePanel.SetActive(false);
    }

    private void OnEnable()
    {
        if (networkMission != null)
            networkMission.MissionLost += ShowMultiplayerLose;
    }

    private void Start()
    {
        if (networkMission != null &&
            networkMission.IsMissionLost)
        {
            ShowMultiplayerLose();
        }
    }

    private void OnDisable()
    {
        if (networkMission != null)
            networkMission.MissionLost -= ShowMultiplayerLose;
    }

    private void Update()
    {
        if (!isGameOver || multiplayerGameOver)
            return;

        // Giữ phím R của Singleplayer.
        if (Input.GetKeyDown(KeyCode.R))
            RestartGame();
    }

    // ==========================================
    // SINGLEPLAYER
    // ==========================================

    public void GameOver()
    {
        ShowLose();
    }

    public void ShowLose()
    {
        if (isGameOver)
            return;

        multiplayerGameOver = false;

        if (restartButton != null)
        {
            restartButton.SetActive(true);

            Button button = restartButton.GetComponent<Button>();

            if (button != null)
                button.interactable = true;
        }

        DisplayLose();
    }

    // ==========================================
    // MULTIPLAYER
    // ==========================================

    private void ShowMultiplayerLose()
    {
        if (isGameOver)
            return;

        multiplayerGameOver = true;

        NetworkManager manager = NetworkManager.Singleton;

        bool isHost =
            manager != null && manager.IsHost;

        if (restartButton != null)
        {
            restartButton.SetActive(true);

            Button button = restartButton.GetComponent<Button>();

            if (button != null)
                button.interactable = isHost;
        }

        DisplayLose();
    }

    private void DisplayLose()
    {
        isGameOver = true;

        Time.timeScale = 0f;

        if (losePanel != null)
            losePanel.SetActive(true);

        Debug.Log("[GameOver] GAME OVER!");
    }

    // ==========================================
    // RESTART
    // ==========================================

    public void RestartGame()
    {
        if (!isGameOver || returningToMenu)
            return;

        if (multiplayerGameOver)
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (manager == null || !manager.IsHost)
                return;

            NetworkLevelLauncher launcher =
                manager.GetComponent<NetworkLevelLauncher>();

            if (launcher == null)
            {
                Debug.LogError(
                    "[GameOver] Không tìm thấy NetworkLevelLauncher!"
                );

                return;
            }

            launcher.RestartMultiplayerLevel();
            return;
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name
        );
    }

    // ==========================================
    // MAIN MENU
    // ==========================================

    public async void ReturnToMainMenu()
    {
        if (!isGameOver || returningToMenu)
            return;

        if (multiplayerGameOver)
        {
            MultiplayerSessionManager sessionManager =
                MultiplayerSessionManager.Instance;

            if (sessionManager == null)
            {
                Debug.LogError(
                    "[GameOver] Không tìm thấy Session Manager!"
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
                    "[GameOver] Không thể về MainMenu."
                );
            }

            return;
        }

        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
            return;

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
            return;

        if (GameSaveSystem.Instance != null)
        {
            GameSaveSystem.Instance.ReturnToMainMenuAfterGameOver();
        }
        else
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void OnDestroy()
    {
        if (Instance != this)
            return;

        Instance = null;
        Time.timeScale = 1f;
    }
}