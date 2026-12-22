
using UnityEngine;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string gameplaySceneName = "GamePlay";

    [Header("UI References")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private OptionsPanelUI optionsPanelUI;
    [SerializeField] private GameObject resumeButton;

    private void Awake()
    {
        Time.timeScale = 1f;
    }

    private void Start()
    {
        UpdateResumeButton();
    }

    private void UpdateResumeButton()
    {
        GameSaveSystem saveSystem = GameSaveSystem.Instance;

        if (saveSystem == null)
        {
            Debug.LogError(
                "[MainMenu] GameSaveSystem.Instance = NULL!"
            );

            if (resumeButton != null)
                resumeButton.SetActive(false);

            return;
        }

        bool canResume = saveSystem.HasActiveRun;

        Debug.Log(
            $"[MainMenu] Kiểm tra Resume: " +
            $"HasActiveRun = {canResume}, " +
            $"CurrentScene = {saveSystem.CurrentSceneName}"
        );

        if (resumeButton != null)
        {
            resumeButton.SetActive(canResume);
        }
        else
        {
            Debug.LogError("[MainMenu] Chưa gán Resume Button!");
        }
    }

    public void StartGame()
    {
        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[MainMenu] Chưa cấu hình Gameplay Scene Name!");
            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
        {
            Debug.LogError(
                $"Không thể tải Scene '{gameplaySceneName}'."
            );
            return;
        }

        GameSaveSystem saveSystem = GameSaveSystem.Instance;

        if (saveSystem == null)
        {
            Debug.LogError("[MainMenu] Không tìm thấy GameSaveSystem!");
            return;
        }

        saveSystem.StartNewRun(gameplaySceneName);
    }

    public void ResumeGame()
    {
        GameSaveSystem saveSystem = GameSaveSystem.Instance;

        if (saveSystem == null)
        {
            Debug.LogError("[MainMenu] GameSaveSystem.Instance = NULL!");
            return;
        }

        Debug.Log(
            $"[MainMenu] Resume được gọi. " +
            $"HasActiveRun = {saveSystem.HasActiveRun}, " +
            $"CurrentScene = {saveSystem.CurrentSceneName}"
        );

        saveSystem.ResumeRun();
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
}
