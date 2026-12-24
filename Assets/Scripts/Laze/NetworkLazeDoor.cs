using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(LaserDoor))]
public class NetworkLaserDoor : NetworkBehaviour
{
    private LaserDoor laserDoor;

    private readonly NetworkVariable<bool> laserActive =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public bool IsActive => laserActive.Value;

    public event System.Action<bool> OnLaserStateChanged;

    private void Awake()
    {
        laserDoor = GetComponent<LaserDoor>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            // Lấy trạng thái khởi đầu từ LaserDoor.
            laserActive.Value = laserDoor.IsActive;
        }

        laserActive.OnValueChanged += HandleLaserChanged;

        ApplyState(laserActive.Value);
    }

    // Chỉ Host hoặc Server được thay đổi trạng thái.
    public void ToggleOnServer()
    {
        if (!IsSpawned || !IsServer)
            return;

        laserActive.Value = !laserActive.Value;
    }

    private void HandleLaserChanged(
        bool previousValue,
        bool newValue)
    {
        ApplyState(newValue);
    }

    private void ApplyState(bool active)
    {
        if (laserDoor == null)
            return;

        laserDoor.SetLaserActive(active);

        OnLaserStateChanged?.Invoke(active);
    }

    public override void OnNetworkDespawn()
    {
        laserActive.OnValueChanged -= HandleLaserChanged;
    }
}