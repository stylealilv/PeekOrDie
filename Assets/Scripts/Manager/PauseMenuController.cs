
using UnityEngine;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("UI References")]
    [SerializeField] private GameObject pauseMenuPanel;
    [SerializeField] private OptionsPanelUI optionsPanelUI;

    private bool isPaused;

    public bool IsPaused => isPaused;

    private void Start()
    {
        isPaused = false;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (IsGameEnded())
        {
            if (isPaused)
            {
                isPaused = false;

                if (pauseMenuPanel != null)
                    pauseMenuPanel.SetActive(false);
            }

            return;
        }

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

    public void TogglePause()
    {
        if (IsGameEnded())
            return;

        if (isPaused)
            ResumeGame();
        else
            PauseGame();
    }

    public void PauseGame()
    {
        if (IsGameEnded() || isPaused)
            return;

        isPaused = true;
        Time.timeScale = 0f;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(true);
    }

    public void ResumeGame()
    {
        if (!isPaused)
            return;

        if (optionsPanelUI != null && optionsPanelUI.IsOpen)
            optionsPanelUI.Back();

        isPaused = false;
        Time.timeScale = 1f;

        if (pauseMenuPanel != null)
            pauseMenuPanel.SetActive(false);
    }

    public void OpenOptions()
    {
        if (!isPaused || optionsPanelUI == null)
            return;

        optionsPanelUI.Open(pauseMenuPanel);
    }

    public void ReturnToMainMenu()
    {
        if (string.IsNullOrWhiteSpace(mainMenuSceneName))
        {
            Debug.LogError("[PauseMenu] Main Menu Scene Name không hợp lệ!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                $"[PauseMenu] Không thể tải Scene '{mainMenuSceneName}'."
            );
            return;
        }

        GameSaveSystem saveSystem = GameSaveSystem.Instance;

        if (saveSystem == null)
        {
            Debug.LogError(
                "[PauseMenu] GameSaveSystem.Instance đang NULL! Không thể lưu."
            );
        }
        else
        {
            Debug.Log(
                $"[PauseMenu] Trước khi lưu: " +
                $"HasActiveRun = {saveSystem.HasActiveRun}, " +
                $"CurrentScene = {saveSystem.CurrentSceneName}"
            );

            saveSystem.SaveNow();

            Debug.Log(
                $"[PauseMenu] Đã gọi SaveNow. " +
                $"HasActiveRun = {saveSystem.HasActiveRun}"
            );
        }

        Time.timeScale = 1f;

        Debug.Log("[PauseMenu] Đang chuyển về MainMenu.");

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
