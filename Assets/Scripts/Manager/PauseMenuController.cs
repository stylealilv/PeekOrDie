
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
        // Không cho Pause khi đã Lose hoặc Victory.
        if (IsGameEnded())
        {
            if (isPaused)
            {
                isPaused = false;

                if (pauseMenuPanel != null)
                {
                    pauseMenuPanel.SetActive(false);
                }
            }

            return;
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            // Nếu đang ở Options thì ESC quay lại Pause Menu.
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
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (IsGameEnded() || isPaused)
            return;

        isPaused = true;

        Time.timeScale = 0f;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
        }
    }

    public void ResumeGame()
    {
        if (!isPaused)
            return;

        if (optionsPanelUI != null && optionsPanelUI.IsOpen)
        {
            optionsPanelUI.Back();
        }

        isPaused = false;

        Time.timeScale = 1f;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }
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
            return;

        if (!Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            Debug.LogError(
                $"Không thể tải Scene '{mainMenuSceneName}'. " +
                "Hãy kiểm tra Scene trong Build Profiles."
            );

            return;
        }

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
        return GameOverManager.Instance != null &&
               GameOverManager.Instance.IsGameEnded;
    }
}
