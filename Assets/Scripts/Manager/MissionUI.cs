
using System.Collections;
using TMPro;
using UnityEngine;

public class MissionUI : MonoBehaviour
{
    // Chỉ hiển thị Tutorial một lần trong mỗi phiên chạy game.
    private static bool hasShownTutorialThisSession;

    // Reset khi bắt đầu một phiên Play mới.
    // Hỗ trợ cả trường hợp Unity tắt Domain Reload.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetTutorialSession()
    {
        hasShownTutorialThisSession = false;
    }

    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;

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

        // Không hiển thị phần mô tả nhiệm vụ cố định trên HUD.
        if (objectiveDescription != null)
            objectiveDescription.gameObject.SetActive(false);

        RefreshObjective();

        InitializeTutorialPages();

        // Chỉ mở Tutorial nếu chưa từng hiển thị trong phiên này.
        StartTutorialDialogue();
    }

    private void Update()
    {
        // Update vẫn hoạt động khi Time.timeScale = 0.
        if (!isTutorialOpen)
            return;

        if (Input.GetKeyDown(KeyCode.Space))
        {
            NextTutorialPage();
        }
    }

    private void OnDestroy()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnArtifactAcquired -= HandleArtifactAcquired;
            puzzleManager.OnMissionCompleted -= HandleMissionCompleted;
        }

        // Tránh để game bị kẹt ở trạng thái Pause
        // nếu MissionUI bị hủy khi Tutorial đang mở.
        if (isTutorialOpen)
        {
            Time.timeScale = previousTimeScale;
            isTutorialOpen = false;
        }
    }

    #region Tutorial Dialogue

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
            "Cúi người để di chuyển trên phòng ống nước mà không phát tiếng bước chân.",

            "CẦU DAO\n\n" +
            "Tìm cầu dao để bật/tắt cửa laser tương ứng.\n" +
            "Hãy tận dụng chúng để tìm đường đi.",

            "BẠN ĐÃ SẴN SÀNG!\n\n" +
            "Hãy hoàn thành nhiệm vụ và rút lui an toàn."
        };
    }

    private void StartTutorialDialogue()
    {
        // Đã hiển thị Tutorial trong phiên này thì bỏ qua.
        if (hasShownTutorialThisSession)
        {
            Debug.Log("[MissionUI] Tutorial đã được hiển thị trước đó. Bỏ qua.");
            return;
        }

        if (tutorialDialoguePanel == null || tutorialText == null)
        {
            Debug.LogError(
                "MissionUI: Chưa gán TutorialDialoguePanel hoặc TutorialText!",
                this
            );

            return;
        }

        // Đánh dấu đã hiển thị.
        hasShownTutorialThisSession = true;

        previousTimeScale = Time.timeScale;

        currentTutorialPage = 0;
        isTutorialOpen = true;

        tutorialDialoguePanel.SetActive(true);

        // Tạm dừng toàn bộ gameplay.
        Time.timeScale = 0f;

        ShowCurrentTutorialPage();

        Debug.Log("[MissionUI] Tutorial bắt đầu hiển thị.");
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

        // Tiếp tục gameplay.
        Time.timeScale = previousTimeScale;

        Debug.Log("[MissionUI] Tutorial đã đóng.");
    }

    #endregion

    #region Objective

    private void RefreshObjective()
    {
        if (puzzleManager.CurrentState == SecurityPuzzleState.Completed)
        {
            HandleMissionCompleted();
            return;
        }

        //if (puzzleManager.CurrentState == SecurityPuzzleState.ArtifactAcquired ||
        //    puzzleManager.CurrentState == SecurityPuzzleState.Escape)
        //{
        //    SetObjective(
        //        "NHIỆM VỤ DUY NHẤT",
        //        "Rút về điểm rút với cổ vật."
        //    );
        //}
        //else
        //{
        //    SetObjective(
        //        "NHIỆM VỤ DUY NHẤT",
        //        "Tìm và thu thập cổ vật, sau đó trốn thoát" +
        //        "\nGợi ý: Tìm cầu dao để tắt cửa laze"
        //    );
        //}
    }

    private void SetObjective(string title, string description)
    {
        if (objectiveTitle != null)
            objectiveTitle.text = title;

        if (objectiveDescription != null)
            objectiveDescription.text = description;
    }

    private void HandleArtifactAcquired()
    {
        //SetObjective(
        //    "CẬP NHẬT TRẠNG THÁI",
        //    "Đã lấy cổ vật! Rút quân ngay thôi"
        //);

        ShowNotification(
            "ĐÃ LẤY CỔ VẬT!\nBây giờ chạy nhanh về điểm rút"
        );
    }

    private void HandleMissionCompleted()
    {
        //SetObjective(
        //    "NHIỆM VỤ HOÀN THÀNH",
        //    "Đã hoàn thành rút với cổ vật"
        //);

        HideInteractionPrompt();
        HideNotification();
    }

    #endregion

    #region Interaction

    public void ShowInteractionPrompt(
        Object source,
        string message
    )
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

    #endregion

    #region Notification

    public void ShowExitIncomplete()
    {
        ShowNotification(
            "NHIỆM VỤ CHƯA HOÀN THÀNH!\nBạn không có cổ vật."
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
        yield return new WaitForSecondsRealtime(
            notificationDuration
        );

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

    #endregion
}
