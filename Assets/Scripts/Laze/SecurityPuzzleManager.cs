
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
    [Header("Laser Doors")]
    [SerializeField] private LaserDoor laserDoor1;
    [SerializeField] private LaserDoor laserDoor2;
    [SerializeField] private LaserDoor laserDoor3;
    [SerializeField] private LaserDoor laserDoor4;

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
        if (laserDoor1 == null ||
            laserDoor2 == null ||
            laserDoor3 == null ||
            laserDoor4 == null)
        {
            Debug.LogError(
                "SecurityPuzzleManager: Chưa gán đủ 4 Laser Door!",
                this
            );

            enabled = false;
            return;
        }

        SetDoors(true, true, true, true);

        currentState = SecurityPuzzleState.Initial;

        Debug.Log("Puzzle: INITIAL");
    }

    public void UseBreaker1()
    {
        if (currentState != SecurityPuzzleState.Initial)
        {
            Debug.Log("Cầu dao 1 hiện không thể sử dụng!");
            return;
        }

        SetDoors(
            false,
            false,
            laserDoor3.IsActive,
            laserDoor4.IsActive
        );

        currentState = SecurityPuzzleState.EnterRoom;

        Debug.Log(
            "Cầu dao 1: Laser 1 và 2 OFF. Đường vào phòng đã mở."
        );
    }

    public void UseBreaker2()
    {
        if (currentState == SecurityPuzzleState.EnterRoom)
        {
            SetDoors(
                true,
                true,
                false,
                laserDoor4.IsActive
            );

            currentState = SecurityPuzzleState.ArtifactAccess;

            Debug.Log(
                "Cầu dao 2 lần 1: Laser 1 và 2 ON, Laser 3 OFF."
            );

            return;
        }

        if (currentState == SecurityPuzzleState.ArtifactAcquired)
        {
            SetDoors(
                false,
                false,
                true,
                laserDoor4.IsActive
            );

            currentState = SecurityPuzzleState.Escape;

            Debug.Log(
                "Cầu dao 2 lần 2: Laser 1 và 2 OFF, Laser 3 ON. Hãy đến Extract!"
            );

            return;
        }

        Debug.Log(
            "Cầu dao 2 chưa thể sử dụng ở giai đoạn này!"
        );
    }

    public void UseBreaker3()
    {
        bool newState = !laserDoor4.IsActive;

        laserDoor4.SetLaserActive(newState);

        Debug.Log(
            $"Cầu dao 3: Laser 4 {(newState ? "ON" : "OFF")}."
        );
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

        // Giữ nguyên sự kiện cũ dành cho MissionUI.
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

    private void SetDoors(
        bool door1,
        bool door2,
        bool door3,
        bool door4
    )
    {
        laserDoor1.SetLaserActive(door1);
        laserDoor2.SetLaserActive(door2);
        laserDoor3.SetLaserActive(door3);
        laserDoor4.SetLaserActive(door4);
    }
}
