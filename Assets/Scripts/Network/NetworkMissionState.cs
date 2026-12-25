using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Unity.Netcode;

public struct MissionClockState :
    INetworkSerializable, IEquatable<MissionClockState>
{
    // 0 = Waiting
    // 1 = Running
    // 2 = Completed
    // 3 = Lost
    // 4 = Paused

    public byte Phase;
    public double StartTime;
    public double Elapsed;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref Phase);
        serializer.SerializeValue(ref StartTime);
        serializer.SerializeValue(ref Elapsed);
    }

    public bool Equals(MissionClockState other)
    {
        return Phase == other.Phase &&
               StartTime.Equals(other.StartTime) &&
               Elapsed.Equals(other.Elapsed);
    }
}

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(SecurityPuzzleManager))]
public class NetworkMissionState : NetworkBehaviour
{
    public static NetworkMissionState Instance { get; private set; }

    [Header("Multiplayer Timer UI")]
    [SerializeField] private TMP_Text timerText;

    [Header("Players Required")]
    [SerializeField] private int requiredPlayers = 2;

    private SecurityPuzzleManager puzzle;
    private NetworkManager networkManager;

    private readonly NetworkVariable<int> state =
        new NetworkVariable<int>(
            (int)SecurityPuzzleState.Initial,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly NetworkVariable<MissionClockState> clock =
        new NetworkVariable<MissionClockState>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private readonly HashSet<ulong> readyClients =
        new HashSet<ulong>();

    private readonly HashSet<ulong> pauseClients =
        new HashSet<ulong>();

    private int lastDisplayedSecond = -1;

    public SecurityPuzzleState CurrentState =>
        (SecurityPuzzleState)state.Value;

    public bool IsGameplayRunning =>
        IsSpawned && clock.Value.Phase == 1;

    public bool IsGameplayPaused =>
        IsSpawned && clock.Value.Phase == 4;

    public bool IsClockFinished =>
        IsSpawned && clock.Value.Phase == 2;

    public bool IsMissionLost =>
        IsSpawned && clock.Value.Phase == 3;

    public event Action<SecurityPuzzleState> StateChanged;
    public event Action MissionLost;

    public double ElapsedSeconds
    {
        get
        {
            MissionClockState current = clock.Value;

            if (current.Phase == 2 ||
                current.Phase == 3 ||
                current.Phase == 4)
            {
                return current.Elapsed;
            }

            if (current.Phase != 1 || networkManager == null)
                return 0d;

            return current.Elapsed + Math.Max(
                0d,
                networkManager.ServerTime.Time - current.StartTime
            );
        }
    }

    private void Awake()
    {
        puzzle = GetComponent<SecurityPuzzleManager>();
    }

    public override void OnNetworkSpawn()
    {
        Instance = this;
        networkManager = Unity.Netcode.NetworkManager.Singleton;

        if (IsServer)
        {
            readyClients.Clear();
            pauseClients.Clear();

            state.Value = (int)puzzle.CurrentState;
            clock.Value = default;

            networkManager.OnClientDisconnectCallback +=
                OnClientDisconnected;
        }
        else
        {
            puzzle.RestoreState(state.Value);
        }

        state.OnValueChanged += OnStateChanged;
        clock.OnValueChanged += OnClockChanged;

        lastDisplayedSecond = -1;

        UpdateTimerUI();

        StateChanged?.Invoke(CurrentState);

        if (IsMissionLost)
            MissionLost?.Invoke();
    }

    private void Update()
    {
        if (IsSpawned)
            UpdateTimerUI();
    }

    private void UpdateTimerUI()
    {
        if (timerText == null)
            return;

        float seconds = (float)ElapsedSeconds;
        int second = Mathf.FloorToInt(seconds);

        if (second == lastDisplayedSecond)
            return;

        lastDisplayedSecond = second;
        timerText.text = LevelTimer.FormatTime(seconds);
    }

    // ==========================================
    // READY
    // ==========================================

    public void NotifyLocalReady()
    {
        if (!IsSpawned || clock.Value.Phase != 0)
            return;

        ReadyRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void ReadyRpc(RpcParams rpcParams = default)
    {
        if (!IsServer || clock.Value.Phase != 0)
            return;

        ulong clientId = rpcParams.Receive.SenderClientId;

        if (!networkManager.ConnectedClients.ContainsKey(clientId))
            return;

        readyClients.Add(clientId);

        int connectedReady = 0;

        foreach (ulong id in networkManager.ConnectedClientsIds)
        {
            if (readyClients.Contains(id))
                connectedReady++;
        }

        if (connectedReady < requiredPlayers)
            return;

        clock.Value = new MissionClockState
        {
            Phase = 1,
            StartTime = networkManager.ServerTime.Time,
            Elapsed = 0d
        };

        Debug.Log("[MissionClock] Bắt đầu nhiệm vụ.");
    }

    // ==========================================
    // PAUSE / RESUME MULTIPLAYER
    // ==========================================

    public bool RequestLocalPause(bool pause)
    {
        if (!IsSpawned || !IsClient)
            return false;

        if (clock.Value.Phase != 1 &&
            clock.Value.Phase != 4)
            return false;

        RequestPauseRpc(pause);

        return true;
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void RequestPauseRpc(
        bool pause,
        RpcParams rpcParams = default)
    {
        if (!IsServer || networkManager == null)
            return;

        if (clock.Value.Phase != 1 &&
            clock.Value.Phase != 4)
            return;

        ulong clientId = rpcParams.Receive.SenderClientId;

        if (!networkManager.ConnectedClients.ContainsKey(clientId))
            return;

        if (pause)
            pauseClients.Add(clientId);
        else
            pauseClients.Remove(clientId);

        RefreshPauseState();
    }

    private void RefreshPauseState()
    {
        if (!IsServer || networkManager == null)
            return;

        MissionClockState current = clock.Value;

        // Đang chạy và có người mở Pause.
        if (current.Phase == 1 && pauseClients.Count > 0)
        {
            current.Elapsed = ElapsedSeconds;
            current.Phase = 4;

            clock.Value = current;

            Debug.Log(
                "[MissionClock] PAUSED. " +
                LevelTimer.FormatTime((float)current.Elapsed)
            );

            return;
        }

        // Tất cả đã đóng Pause.
        if (current.Phase == 4 && pauseClients.Count == 0)
        {
            current.StartTime = networkManager.ServerTime.Time;
            current.Phase = 1;

            clock.Value = current;

            Debug.Log("[MissionClock] RESUMED.");
        }
    }

    private void OnClientDisconnected(ulong clientId)
    {
        readyClients.Remove(clientId);
        pauseClients.Remove(clientId);

        // Tránh game bị kẹt Pause khi người chơi rời phòng.
        RefreshPauseState();
    }

    // ==========================================
    // ARTIFACT
    // ==========================================

    public bool AcquireArtifactOnServer()
    {
        if (!IsSpawned || !IsServer || !IsGameplayRunning)
            return false;

        if (!puzzle.TryAcquireArtifact())
            return false;

        state.Value = (int)puzzle.CurrentState;

        return true;
    }

    // ==========================================
    // VICTORY
    // ==========================================

    public bool CompleteMissionOnServer()
    {
        if (!IsSpawned || !IsServer || !IsGameplayRunning)
            return false;

        if (!puzzle.TryCompleteMission())
            return false;

        FinishClock(2);

        state.Value = (int)puzzle.CurrentState;

        Debug.Log("[NetworkMission] Victory.");

        return true;
    }

    // ==========================================
    // GAME OVER
    // ==========================================

    public bool FailMissionOnServer()
    {
        if (!IsSpawned || !IsServer || !IsGameplayRunning)
            return false;

        FinishClock(3);

        Debug.Log("[NetworkMission] Game Over.");

        return true;
    }

    private void FinishClock(byte resultPhase)
    {
        MissionClockState result = clock.Value;

        // Bao gồm cả thời gian đã chạy trước những lần Pause.
        result.Elapsed = ElapsedSeconds;
        result.Phase = resultPhase;

        pauseClients.Clear();

        clock.Value = result;
    }

    // ==========================================
    // NETWORK SYNC
    // ==========================================

    private void OnStateChanged(int previous, int current)
    {
        if (!IsServer)
            puzzle.RestoreState(current);

        StateChanged?.Invoke((SecurityPuzzleState)current);
    }

    private void OnClockChanged(
        MissionClockState previous,
        MissionClockState current)
    {
        lastDisplayedSecond = -1;

        UpdateTimerUI();

        // Pause không kích hoạt lại thông báo lấy cổ vật.
        if (current.Phase == 2 || current.Phase == 3)
            StateChanged?.Invoke(CurrentState);

        if (current.Phase == 3 && previous.Phase != 3)
            MissionLost?.Invoke();
    }

    public override void OnNetworkDespawn()
    {
        state.OnValueChanged -= OnStateChanged;
        clock.OnValueChanged -= OnClockChanged;

        if (networkManager != null && IsServer)
        {
            networkManager.OnClientDisconnectCallback -=
                OnClientDisconnected;
        }

        readyClients.Clear();
        pauseClients.Clear();

        if (Instance == this)
            Instance = null;

        networkManager = null;
    }
}