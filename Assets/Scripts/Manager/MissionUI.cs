using System.Collections;
using TMPro;
using UnityEngine;

public class MissionUI : MonoBehaviour
{
    private static bool hasShownTutorialThisSession;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTutorialSession()
    {
        hasShownTutorialThisSession = false;
    }

    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;

    [Header("Multiplayer Only")]
    [Tooltip("Để trống trong Singleplayer.")]
    [SerializeField] private NetworkMissionState networkMission;

    [Header("Objective UI")]
    [SerializeField] private TMP_Text objectiveTitle;
    [SerializeField] private TMP_Text objectiveDescription;

    [Header("Interaction UI")]
    [SerializeField] private TMP_Text interactionText;

    [Header("Notification UI")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private TMP_Text notificationText;

    [Header("Notification Settings")]
    [SerializeField] private float notificationDuration = 3f;

    [Header("Tutorial Dialogue UI")]
    [SerializeField] private GameObject tutorialDialoguePanel;
    [SerializeField] private TMP_Text tutorialText;

    private Coroutine notificationCoroutine;
    private Coroutine readyCoroutine;
    private Object currentInteractionSource;

    private string[] tutorialPages;
    private int currentTutorialPage;
    private bool isTutorialOpen;
    private float previousTimeScale = 1f;

    private void Start()
    {
        if (puzzleManager == null)
        {
            Debug.LogError(
                "MissionUI: Chưa gán SecurityPuzzleManager!",
                this
            );

            enabled = false;
            return;
        }

        puzzleManager.OnArtifactAcquired += HandleArtifactAcquired;
        puzzleManager.OnMissionCompleted += HandleMissionCompleted;

        if (tutorialDialoguePanel != null)
            tutorialDialoguePanel.SetActive(false);

        if (notificationPanel != null)
            notificationPanel.SetActive(false);

        HideInteractionPrompt();

        if (objectiveDescription != null)
            objectiveDescription.gameObject.SetActive(false);

        RefreshObjective();
        InitializeTutorialPages();
        StartTutorialDialogue();

        // Tutorial đã xem hoặc được bỏ qua.
        if (!isTutorialOpen && networkMission != null)
            QueueReady();
    }

    private void Update()
    {
        if (!isTutorialOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
            NextTutorialPage();
    }

    private void OnDestroy()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnArtifactAcquired -= HandleArtifactAcquired;
            puzzleManager.OnMissionCompleted -= HandleMissionCompleted;
        }

        if (isTutorialOpen && networkMission == null)
            Time.timeScale = previousTimeScale;
    }

    // ==========================================
    // TUTORIAL
    // ==========================================

    private void InitializeTutorialPages()
    {
        tutorialPages = new string[]
        {
            "NHIỆM VỤ\n\n" +
            "Tìm và thu thập cổ vật.\n" +
            "Sau đó di chuyển đến điểm rút lui.",

            "ĐIỀU KHIỂN\n\n" +
            "WASD: Di chuyển\n" +
            "SHIFT: Chạy\n" +
            "CTRL: Bật/tắt cúi người\n" +
            "E: Tương tác",

            "ẨN NẤP\n\n" +
            "Tránh tầm nhìn của Guard.\n" +
            "Di chuyển trên phòng ống nước có thể tạo tiếng động.\n" +
            "Cúi người để không phát tiếng bước chân.",

            "CẦU DAO\n\n" +
            "Tìm cầu dao để bật/tắt cửa laser tương ứng.\n" +
            "Hãy tận dụng chúng để tìm đường đi.",

            "BẠN ĐÃ SẴN SÀNG!\n\n" +
            "Hãy hoàn thành nhiệm vụ và rút lui an toàn."
        };
    }

    private void StartTutorialDialogue()
    {
        if (hasShownTutorialThisSession)
            return;

        if (tutorialDialoguePanel == null || tutorialText == null)
        {
            Debug.LogError(
                "MissionUI: Chưa gán TutorialDialoguePanel hoặc TutorialText!",
                this
            );

            return;
        }

        hasShownTutorialThisSession = true;

        previousTimeScale = Time.timeScale;
        currentTutorialPage = 0;
        isTutorialOpen = true;

        tutorialDialoguePanel.SetActive(true);

        // Singleplayer tạm dừng gameplay.
        // Multiplayer chờ Host xác nhận cả hai đã sẵn sàng.
        if (networkMission == null)
            Time.timeScale = 0f;

        ShowCurrentTutorialPage();
    }

    private void ShowCurrentTutorialPage()
    {
        if (tutorialText == null || tutorialPages == null)
            return;

        tutorialText.text =
            tutorialPages[currentTutorialPage] +
            "\n\nNhấn SPACE để tiếp tục.";
    }

    private void NextTutorialPage()
    {
        currentTutorialPage++;

        if (currentTutorialPage >= tutorialPages.Length)
        {
            CloseTutorialDialogue();
            return;
        }

        ShowCurrentTutorialPage();
    }

    private void CloseTutorialDialogue()
    {
        isTutorialOpen = false;

        if (tutorialDialoguePanel != null)
            tutorialDialoguePanel.SetActive(false);

        if (networkMission != null)
        {
            QueueReady();
        }
        else
        {
            Time.timeScale = previousTimeScale;
        }

        Debug.Log("[MissionUI] Tutorial đã đóng.");
    }

    private void QueueReady()
    {
        if (readyCoroutine == null)
            readyCoroutine = StartCoroutine(WaitForNetworkMission());
    }

    private IEnumerator WaitForNetworkMission()
    {
        while (networkMission != null &&
               !networkMission.IsSpawned)
        {
            yield return null;
        }

        if (networkMission != null)
            networkMission.NotifyLocalReady();

        readyCoroutine = null;
    }

    // ==========================================
    // OBJECTIVE
    // ==========================================

    private void RefreshObjective()
    {
        if (puzzleManager.CurrentState ==
            SecurityPuzzleState.Completed)
        {
            HandleMissionCompleted();
        }
    }

    private void HandleArtifactAcquired()
    {
        ShowNotification(
            "ĐÃ LẤY CỔ VẬT!\nBây giờ hãy về điểm rút."
        );
    }

    private void HandleMissionCompleted()
    {
        HideInteractionPrompt();
        HideNotification();
    }

    // ==========================================
    // INTERACTION
    // ==========================================

    public void ShowInteractionPrompt(
        Object source,
        string message)
    {
        if (interactionText == null || source == null)
            return;

        currentInteractionSource = source;
        interactionText.text = message;
        interactionText.gameObject.SetActive(true);
    }

    public void HideInteractionPrompt(Object source)
    {
        if (currentInteractionSource != source)
            return;

        HideInteractionPrompt();
    }

    public void HideInteractionPrompt()
    {
        currentInteractionSource = null;

        if (interactionText != null)
            interactionText.gameObject.SetActive(false);
    }

    // ==========================================
    // NOTIFICATION
    // ==========================================

    public void ShowExitIncomplete()
    {
        ShowNotification(
            "NHIỆM VỤ CHƯA HOÀN THÀNH!\nBạn chưa có cổ vật."
        );
    }

    public void ShowNotification(string message)
    {
        if (notificationPanel == null || notificationText == null)
            return;

        if (notificationCoroutine != null)
            StopCoroutine(notificationCoroutine);

        notificationPanel.SetActive(true);
        notificationText.text = message;

        notificationCoroutine = StartCoroutine(
            HideNotificationAfterDelay()
        );
    }

    private IEnumerator HideNotificationAfterDelay()
    {
        yield return new WaitForSecondsRealtime(notificationDuration);

        notificationCoroutine = null;
        HideNotification();
    }

    private void HideNotification()
    {
        if (notificationCoroutine != null)
        {
            StopCoroutine(notificationCoroutine);
            notificationCoroutine = null;
        }

        if (notificationPanel != null)
            notificationPanel.SetActive(false);
    }
}