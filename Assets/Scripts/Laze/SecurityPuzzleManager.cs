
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

        // Ban đầu cả 4 Laser đều bật.
        SetDoors(true, true, true, true);

        currentState = SecurityPuzzleState.Initial;

        Debug.Log("Puzzle: INITIAL");
    }

    // CẦU DAO 1:
    // Tắt Laser 1 và 2 để mở đường vào phòng.
    public void UseBreaker1()
    {
        if (currentState != SecurityPuzzleState.Initial)
        {
            Debug.Log("Cầu dao 1 hiện không thể sử dụng!");
            return;
        }

        // Giữ nguyên trạng thái Laser 3 và Laser 4.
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

    // CẦU DAO 2:
    // Lần 1: Bật Laser 1, 2 và tắt Laser 3.
    // Lần 2: Tắt Laser 1, 2 và bật Laser 3.
    public void UseBreaker2()
    {
        // Lần sử dụng thứ nhất.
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
                "Cầu dao 2 lần 1: " +
                "Laser 1 và 2 ON, Laser 3 OFF."
            );

            return;
        }

        // Lần sử dụng thứ hai sau khi lấy cổ vật.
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
                "Cầu dao 2 lần 2: " +
                "Laser 1 và 2 OFF, Laser 3 ON. Hãy đến Extract!"
            );

            return;
        }

        Debug.Log(
            "Cầu dao 2 chưa thể sử dụng ở giai đoạn này!"
        );
    }

    // CẦU DAO 3:
    // Bật/tắt Laser 4 độc lập, có thể sử dụng nhiều lần.
    public void UseBreaker3()
    {
        bool newState = !laserDoor4.IsActive;

        laserDoor4.SetLaserActive(newState);

        Debug.Log(
            $"Cầu dao 3: Laser 4 {(newState ? "ON" : "OFF")}."
        );
    }

    // Thu thập cổ vật.
    // Không bắt buộc phải theo đúng trạng thái của các Laser.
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

        Debug.Log("Đã lấy cổ vật!");

        return true;
    }

    // Chỉ cần đã lấy cổ vật và chạm Extract là thắng.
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
