
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string gameplaySceneName = "Gameplay";

    [Header("UI References")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private OptionsPanelUI optionsPanelUI;

    private void Awake()
    {
        Time.timeScale = 1f;
    }

    public void StartGame()
    {
        LoadScene(gameplaySceneName);
    }

    public void OpenOptions()
    {
        if (optionsPanelUI == null)
            return;

        optionsPanelUI.Open(mainMenuPanel);
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;

        Application.Quit();
    }

    private void LoadScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"Không thể tải Scene '{sceneName}'. " +
                "Hãy kiểm tra Scene trong Build Profiles."
            );

            return;
        }

        Time.timeScale = 1f;

        SceneManager.LoadScene(sceneName);
    }
}
