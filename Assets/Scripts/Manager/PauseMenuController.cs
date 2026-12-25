using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class PauseMenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("UI References")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private OptionsPanelUI optionsPanelUI;

    private bool isPaused;
    private bool multiplayerPause;
    private bool pauseRequestSent;
    private bool returningToMenu;

    public bool IsPaused => isPaused;

    private void Start()
    {
        isPaused = false;
        multiplayerPause = false;
        pauseRequestSent = false;
        returningToMenu = false;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    private void Update()
    {
        if (returningToMenu)
            return;

        if (IsGameEnded())
        {
            if (isPaused)
            {
                isPaused = false;
                pauseRequestSent = false;

                if (pauseMenuPanel != null)
                    pauseMenuPanel.SetActive(false);
            }

            return;
        }

        // Nếu Pause lúc đang chờ bắt đầu nhiệm vụ,
        // gửi yêu cầu khi đồng hồ đã sẵn sàng.
        if (isPaused && multiplayerPause && !pauseRequestSent)
            SendMultiplayerPause();

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (optionsPanelUI != null && optionsPanelUI.IsOpen)
            {
                optionsPanelUI.Back();
                return;
            }

            TogglePause();
        }
    }

    private bool IsMultiplayer()
    {
        NetworkManager manager = NetworkManager.Singleton;

        return manager != null && manager.IsListening;
    }

    public void TogglePause()
    {
        if (IsGameEnded() || returningToMenu)
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (IsGameEnded() || isPaused || returningToMenu)
            return;

        isPaused = true;
        multiplayerPause = IsMultiplayer();
        pauseRequestSent = false;

        if (multiplayerPause)
        {
            SendMultiplayerPause();
        }
        else
        {
            // Singleplayer
            Time.timeScale = 0f;
        }

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);
    }

    private void SendMultiplayerPause()
    {
        NetworkMissionState mission =
            NetworkMissionState.Instance;

        if (mission == null || !mission.IsSpawned)
            return;

        pauseRequestSent = mission.RequestLocalPause(true);
    }

    public void ResumeGame()
    {
        if (!isPaused || returningToMenu)
            return;

        if (optionsPanelUI != null && optionsPanelUI.IsOpen)
            optionsPanelUI.Back();

        if (multiplayerPause)
        {
            if (pauseRequestSent &&
                NetworkMissionState.Instance != null)
            {
                NetworkMissionState.Instance
                    .RequestLocalPause(false);
            }
        }
        else
        {
            // Singleplayer
            Time.timeScale = 1f;
        }

        isPaused = false;
        multiplayerPause = false;
        pauseRequestSent = false;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    public void OpenOptions()
    {
        if (!isPaused || optionsPanelUI == null)
            return;

        optionsPanelUI.Open(pauseMenuPanel);
    }

    // ==========================================
    // MAIN MENU
    // ==========================================

    public async void ReturnToMainMenu()
    {
        if (returningToMenu)
            return;

        if (string.IsNullOrWhiteSpace(mainMenuSceneName) ||
            !Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError("[PauseMenu] Không tải được MainMenu.");
            return;
        }

        returningToMenu = true;

        MultiplayerSessionManager sessionManager =
            MultiplayerSessionManager.Instance;

        if (sessionManager != null && sessionManager.IsInSession)
        {
            bool success =
                await sessionManager.ReturnToMainMenuAsync(
                    mainMenuSceneName
                );

            if (!success)
            {
                returningToMenu = false;

                Debug.LogError(
                    "[PauseMenu] Không thể đóng phiên Multiplayer."
                );
            }

            return;
        }

        if (IsMultiplayer())
        {
            returningToMenu = false;

            Debug.LogError(
                "[PauseMenu] Network đang chạy nhưng không tìm thấy phiên."
            );

            return;
        }

        // Singleplayer
        if (GameSaveSystem.Instance != null)
            GameSaveSystem.Instance.SaveNow();

        Time.timeScale = 1f;

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;

        Application.Quit();
    }

    private bool IsGameEnded()
    {
        bool isGameOver =
            GameOverManager.Instance != null &&
            GameOverManager.Instance.IsGameEnded;

        bool isVictory =
            VictoryManager.Instance != null &&
            VictoryManager.Instance.IsVictory;

        return isGameOver || isVictory;
    }
}