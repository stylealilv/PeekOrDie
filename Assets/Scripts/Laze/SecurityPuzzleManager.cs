
using System;
using UnityEngine;

public enum SecurityPuzzleState
{
    Initial,
    EnterRoom,
    ArtifactAccess,
    ArtifactAcquired,
    Escape,
    Completed
}

public class SecurityPuzzleManager : MonoBehaviour
{
    [Header("Puzzle State")]
    [SerializeField]
    private SecurityPuzzleState currentState =
        SecurityPuzzleState.Initial;

    public SecurityPuzzleState CurrentState => currentState;

    public event Action OnArtifactAcquired;
    public event Action OnMissionCompleted;

    // Sự kiện chung cho tất cả Guard trong scene.
    public static event Action OnArtifactAcquiredGlobal;

    private void Start()
    {
        currentState = SecurityPuzzleState.Initial;

        Debug.Log("Puzzle: INITIAL");
    }

    public bool TryAcquireArtifact()
    {
        if (currentState == SecurityPuzzleState.ArtifactAcquired ||
            currentState == SecurityPuzzleState.Escape ||
            currentState == SecurityPuzzleState.Completed)
        {
            Debug.Log("Cổ vật đã được thu thập!");
            return false;
        }

        currentState = SecurityPuzzleState.ArtifactAcquired;

        Debug.Log("Đã lấy cổ vật! Tất cả Guard được tăng cường.");

        // Giữ nguyên sự kiện dành cho MissionUI.
        OnArtifactAcquired?.Invoke();

        // Phát tín hiệu tăng cường cho toàn bộ Guard.
        OnArtifactAcquiredGlobal?.Invoke();

        return true;
    }

    public bool TryCompleteMission()
    {
        if (currentState != SecurityPuzzleState.ArtifactAcquired &&
            currentState != SecurityPuzzleState.Escape)
        {
            Debug.Log(
                "Bạn cần lấy cổ vật trước khi đến Extract!"
            );

            return false;
        }

        currentState = SecurityPuzzleState.Completed;

        Debug.Log("MISSION COMPLETED!");

        OnMissionCompleted?.Invoke();

        return true;
    }
}
