using System;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(SecurityPuzzleManager))]
public class NetworkMissionState : NetworkBehaviour
{
    private SecurityPuzzleManager puzzle;

    private readonly NetworkVariable<int> state =
        new NetworkVariable<int>(
            (int)SecurityPuzzleState.Initial,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    public SecurityPuzzleState CurrentState =>
        (SecurityPuzzleState)state.Value;

    public event Action<SecurityPuzzleState> StateChanged;

    private void Awake()
    {
        puzzle = GetComponent<SecurityPuzzleManager>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
            state.Value = (int)puzzle.CurrentState;

        state.OnValueChanged += OnStateChanged;

        if (!IsServer)
            puzzle.RestoreState(state.Value);

        StateChanged?.Invoke(CurrentState);
    }

    // ==========================================
    // ARTIFACT
    // ==========================================

    public bool AcquireArtifactOnServer()
    {
        if (!IsSpawned || !IsServer)
            return false;

        if (!puzzle.TryAcquireArtifact())
            return false;

        state.Value = (int)puzzle.CurrentState;

        Debug.Log("[NetworkMission] Artifact acquired.");

        return true;
    }

    // ==========================================
    // EXTRACTION
    // ==========================================

    public bool CompleteMissionOnServer()
    {
        if (!IsSpawned || !IsServer)
            return false;

        if (CurrentState == SecurityPuzzleState.Completed)
            return false;

        if (!puzzle.TryCompleteMission())
            return false;

        state.Value = (int)puzzle.CurrentState;

        Debug.Log("[NetworkMission] Mission completed.");

        return true;
    }

    // ==========================================
    // STATE SYNC
    // ==========================================

    private void OnStateChanged(int previous, int current)
    {
        if (!IsServer)
            puzzle.RestoreState(current);

        StateChanged?.Invoke((SecurityPuzzleState)current);
    }

    public override void OnNetworkDespawn()
    {
        state.OnValueChanged -= OnStateChanged;
    }
}