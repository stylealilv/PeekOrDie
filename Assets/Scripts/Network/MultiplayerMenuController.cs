using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;

public class MultiplayerMenuController : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject multiplayerTestPanel;

    [Header("Room")]
    [SerializeField] private MultiplayerSessionManager roomTest;

    [Header("Input")]
    [SerializeField] private TMP_InputField joinCodeInput;

    [Header("Texts")]
    [SerializeField] private TMP_Text joinCodeText;
    [SerializeField] private TMP_Text statusText;

    [Header("Buttons")]
    [SerializeField] private Button hostButton;
    [SerializeField] private Button joinButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private Button backButton;

    private bool busy;

    private void Start()
    {
        roomTest = MultiplayerSessionManager.Instance;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);

        if (multiplayerTestPanel != null)
            multiplayerTestPanel.SetActive(false);

        RefreshUI();
    }

    public void OpenMultiplayer()
    {
        roomTest = MultiplayerSessionManager.Instance;

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(false);

        if (multiplayerTestPanel != null)
            multiplayerTestPanel.SetActive(true);

        SetStatus("Chưa kết nối.");
        RefreshUI();
    }

    public void Back()
    {
        if (busy)
            return;

        if (roomTest != null && roomTest.IsInSession)
        {
            SetStatus("Hãy bấm Leave trước.");
            return;
        }

        if (multiplayerTestPanel != null)
            multiplayerTestPanel.SetActive(false);

        if (mainMenuPanel != null)
            mainMenuPanel.SetActive(true);
    }

    // ==========================================
    // HOST
    // ==========================================

    public async void Host()
    {
        if (busy || roomTest == null)
            return;

        busy = true;
        SetStatus("Đang tạo phòng...");
        RefreshUI();

        bool success = await roomTest.HostAsync();

        busy = false;

        SetStatus(
            success
                ? "Đã tạo phòng. Chờ người chơi."
                : "Tạo phòng thất bại."
        );

        RefreshUI();
    }

    // ==========================================
    // JOIN
    // ==========================================

    public async void Join()
    {
        if (busy || roomTest == null || joinCodeInput == null)
            return;

        if (string.IsNullOrWhiteSpace(joinCodeInput.text))
        {
            SetStatus("Hãy nhập mã phòng.");
            return;
        }

        busy = true;
        SetStatus("Đang kết nối...");
        RefreshUI();

        bool success = await roomTest.JoinAsync(
            joinCodeInput.text
        );

        busy = false;

        SetStatus(
            success
                ? "Đã vào phòng."
                : "Không thể vào phòng."
        );

        RefreshUI();
    }

    // ==========================================
    // LEAVE
    // ==========================================

    public async void Leave()
    {
        if (busy || roomTest == null)
            return;

        busy = true;
        SetStatus("Đang rời phòng...");
        RefreshUI();

        bool success = await roomTest.LeaveAsync();

        busy = false;

        SetStatus(
            success
                ? "Đã rời phòng."
                : "Rời phòng thất bại."
        );

        RefreshUI();
    }

    // ==========================================
    // START MULTIPLAYER
    // ==========================================

    public void StartMultiplayer()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null)
        {
            SetStatus("Không tìm thấy NetworkManager.");
            return;
        }

        NetworkLevelLauncher launcher =
            manager.GetComponent<NetworkLevelLauncher>();

        if (launcher == null)
        {
            SetStatus("Không tìm thấy NetworkLevelLauncher.");
            return;
        }

        launcher.StartMultiplayer();
    }

    // ==========================================
    // UI
    // ==========================================

    private void RefreshUI()
    {
        bool connected =
            roomTest != null && roomTest.IsInSession;

        bool available =
            roomTest != null &&
            !busy &&
            !roomTest.IsBusy;

        if (hostButton != null)
            hostButton.interactable = available && !connected;

        if (joinButton != null)
            joinButton.interactable = available && !connected;

        if (leaveButton != null)
            leaveButton.interactable = available && connected;

        if (backButton != null)
            backButton.interactable = !busy && !connected;

        if (joinCodeInput != null)
            joinCodeInput.interactable = available && !connected;

        if (joinCodeText != null)
        {
            joinCodeText.text = connected
                ? $"Mã phòng: {roomTest.JoinCode}"
                : "Mã phòng: -----";
        }
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}