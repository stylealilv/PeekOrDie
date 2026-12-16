
using System.Collections;
using TMPro;
using UnityEngine;

public class MissionUI : MonoBehaviour
{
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

    private Coroutine notificationCoroutine;

    private Object currentInteractionSource;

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

        if (notificationPanel != null)
            notificationPanel.SetActive(false);

        HideInteractionPrompt();

        RefreshObjective();
    }

    private void OnDestroy()
    {
        if (puzzleManager != null)
        {
            puzzleManager.OnArtifactAcquired -= HandleArtifactAcquired;
            puzzleManager.OnMissionCompleted -= HandleMissionCompleted;
        }
    }

    private void RefreshObjective()
    {
        if (puzzleManager.CurrentState == SecurityPuzzleState.Completed)
        {
            HandleMissionCompleted();
            return;
        }

        if (puzzleManager.CurrentState == SecurityPuzzleState.ArtifactAcquired ||
            puzzleManager.CurrentState == SecurityPuzzleState.Escape)
        {
            SetObjective(
                "NHIỆM VỤ DUY NHẤT",
                "Rút về điểm rút với cổ vật."

            );
        }
        else
        {
            SetObjective(
                "NHIỆM VỤ DUY NHẤT",
                "Tìm và thu thập cổ vật, sau đó trốn thoát" +
                "\nGợi ý: Tìm cầu dao để tắt cửa laze"
            );
        }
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
        SetObjective(
            "CẬP NHẬT TRẠNG THÁI",
            "Đã lấy cổ vật! Rút quân ngay thôi"
        );

        ShowNotification(
            "ĐÃ LẤY CỔ VẬT!\nBây giờ chạy nhanh về điểm rút"
        );
    }

    private void HandleMissionCompleted()
    {
        SetObjective(
            "NHIỆM VỤ HOÀN THÀNH",
            "Đã hoàn thành rút với cổ vật"
        );

        HideInteractionPrompt();
        HideNotification();
    }

    // Hiển thị hướng dẫn tương tác của một vật thể.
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

    // Chỉ ẩn hướng dẫn nếu đúng vật thể đang hiển thị gọi hàm này.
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
}
