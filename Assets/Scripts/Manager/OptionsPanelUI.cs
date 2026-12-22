
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;

public class OptionsPanelUI : MonoBehaviour
{
    private const string FullscreenKey = "Game_Fullscreen";
    private const float WindowScale = 0.65f;

    // Tỷ lệ màn hình mong muốn: 16:9
    private const float TargetAspectRatio = 16f / 9f;

    [Header("UI References")]
    [SerializeField] private GameObject optionsPanel;
    [SerializeField] private Toggle fullscreenToggle;

    private GameObject previousPanel;

    // Chỉ áp dụng cài đặt màn hình một lần trong phiên chạy game.
    private static bool hasAppliedDisplaySettings;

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

    private const uint SWP_NOSIZE = 0x0001;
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

        // Không áp dụng lại độ phân giải khi chuyển Scene.
        if (!hasAppliedDisplaySettings)
        {
            hasAppliedDisplaySettings = true;
            ApplyFullscreen(savedFullscreen);
        }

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
        StopAllCoroutines();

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

            // Giới hạn tối đa 65% kích thước màn hình.
            float maxWidth = screenWidth * WindowScale;
            float maxHeight = screenHeight * WindowScale;

            // Tính cửa sổ lớn nhất có tỷ lệ 16:9
            // mà vẫn nằm trong giới hạn 65%.
            float windowWidth = Mathf.Min(
                maxWidth,
                maxHeight * TargetAspectRatio
            );

            float windowHeight = windowWidth / TargetAspectRatio;

            int finalWidth = Mathf.RoundToInt(windowWidth);
            int finalHeight = Mathf.RoundToInt(windowHeight);

            Screen.fullScreenMode = FullScreenMode.Windowed;

            Screen.SetResolution(
                finalWidth,
                finalHeight,
                FullScreenMode.Windowed
            );

            StartCoroutine(CenterWindow(
                finalWidth,
                finalHeight,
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
        yield return new WaitForSecondsRealtime(0.25f);

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        System.IntPtr windowHandle = GetActiveWindow();

        if (windowHandle != System.IntPtr.Zero)
        {
            int x = (screenWidth - width) / 2;
            int y = (screenHeight - height) / 2;

            // Chỉ di chuyển cửa sổ, không thay đổi kích thước lần nữa.
            SetWindowPos(
                windowHandle,
                System.IntPtr.Zero,
                x,
                y,
                0,
                0,
                SWP_NOSIZE | SWP_NOZORDER | SWP_NOACTIVATE
            );
        }
#endif
    }
}
