
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverManager : MonoBehaviour
{
    public static GameOverManager Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject losePanel;
    [SerializeField] private GameObject victoryPanel;

    private bool isGameOver;

    // Cho phép các script khác kiểm tra game đã kết thúc chưa.
    public bool IsGameEnded => isGameOver;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        Time.timeScale = 1f;

        if (losePanel != null)
            losePanel.SetActive(false);

        if (victoryPanel != null)
            victoryPanel.SetActive(false);

        isGameOver = false;
    }

    private void Update()
    {
        // Chỉ cho phép nhấn R khi game đã kết thúc.
        if (isGameOver && Input.GetKeyDown(KeyCode.R))
        {
            RestartGame();
        }
    }

    // Kích hoạt khi Player thua.
    public void GameOver()
    {
        ShowLose();
    }

    public void ShowLose()
    {
        if (isGameOver) return;

        isGameOver = true;

        if (losePanel != null)
            losePanel.SetActive(true);

        Time.timeScale = 0f;

        Debug.Log("GAME OVER!");
    }

    public void ShowVictory()
    {
        if (isGameOver) return;

        isGameOver = true;

        if (victoryPanel != null)
            victoryPanel.SetActive(true);

        Time.timeScale = 0f;

        Debug.Log("MISSION COMPLETED!");
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;

        Scene currentScene = SceneManager.GetActiveScene();

        SceneManager.LoadScene(currentScene.buildIndex);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
            Time.timeScale = 1f;
        }
    }
}
