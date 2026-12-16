
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

public class OptionsPanelUI : MonoBehaviour
{
    private const string FullscreenKey = "Game_Fullscreen";

    private const float WindowScale = 0.65f;

    [Header("UI References")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Toggle fullscreenToggle;

    private GameObject previousPanel;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [DllImport("user32.dll")]
    private static extern System.IntPtr GetActiveWindow();

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(
        System.IntPtr hWnd,
        System.IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags
    );

    private const uint SWP_NOZORDER = 0x0004;
    private const uint SWP_NOACTIVATE = 0x0010;
#endif

    private void Awake()
    {
        bool savedFullscreen = PlayerPrefs.GetInt(
            FullscreenKey,
            Screen.fullScreen ? 1 : 0
        ) == 1;

        if (fullscreenToggle != null)
        {
            fullscreenToggle.SetIsOnWithoutNotify(savedFullscreen);

            fullscreenToggle.onValueChanged.AddListener(
                OnFullscreenChanged
            );
        }

        ApplyFullscreen(savedFullscreen);

        if (optionsPanel != null)
        {
            optionsPanel.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        if (fullscreenToggle != null)
        {
            fullscreenToggle.onValueChanged.RemoveListener(
                OnFullscreenChanged
            );
        }
    }

    public bool IsOpen =>
        optionsPanel != null && optionsPanel.activeSelf;

    public void Open(GameObject panelToReturn)
    {
        if (optionsPanel == null)
            return;

        previousPanel = panelToReturn;

        if (previousPanel != null)
        {
            previousPanel.SetActive(false);
        }

        optionsPanel.SetActive(true);
    }

    public void Back()
    {
        if (optionsPanel == null)
            return;

        optionsPanel.SetActive(false);

        if (previousPanel != null)
        {
            previousPanel.SetActive(true);
        }

        previousPanel = null;
    }

    private void OnFullscreenChanged(bool isFullscreen)
    {
        PlayerPrefs.SetInt(
            FullscreenKey,
            isFullscreen ? 1 : 0
        );

        PlayerPrefs.Save();

        ApplyFullscreen(isFullscreen);
    }

    private void ApplyFullscreen(bool isFullscreen)
    {
        if (isFullscreen)
        {
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;

            Screen.SetResolution(
                Display.main.systemWidth,
                Display.main.systemHeight,
                FullScreenMode.FullScreenWindow
            );
        }
        else
        {
            int screenWidth = Display.main.systemWidth;
            int screenHeight = Display.main.systemHeight;

            int windowWidth = Mathf.RoundToInt(
                screenWidth * WindowScale
            );

            int windowHeight = Mathf.RoundToInt(
                screenHeight * WindowScale
            );

            windowWidth = Mathf.Max(640, windowWidth);
            windowHeight = Mathf.Max(360, windowHeight);

            windowWidth = Mathf.Min(windowWidth, screenWidth);
            windowHeight = Mathf.Min(windowHeight, screenHeight);

            Screen.SetResolution(
                windowWidth,
                windowHeight,
                FullScreenMode.Windowed
            );

            StartCoroutine(CenterWindow(
                windowWidth,
                windowHeight,
                screenWidth,
                screenHeight
            ));
        }
    }

    private IEnumerator CenterWindow(
        int width,
        int height,
        int screenWidth,
        int screenHeight
    )
    {
        // Chờ Unity áp dụng kích thước cửa sổ.
        yield return new WaitForSecondsRealtime(0.25f);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        System.IntPtr windowHandle = GetActiveWindow();

        if (windowHandle != System.IntPtr.Zero)
        {
            int x = (screenWidth - width) / 2;
            int y = (screenHeight - height) / 2;

            SetWindowPos(
                windowHandle,
                System.IntPtr.Zero,
                x,
                y,
                width,
                height,
                SWP_NOZORDER | SWP_NOACTIVATE
            );
        }
#endif
    }
}
