using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Collider2D))]
public class NetworkExtractionPoint : MonoBehaviour
{
    [Header("Mission")]
    [SerializeField] private NetworkMissionState mission;

    private bool victoryShown;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void OnEnable()
    {
        if (mission != null)
            mission.StateChanged += OnMissionStateChanged;
    }

    private void Start()
    {
        if (mission == null)
        {
            Debug.LogError("[Extraction] Chưa gán Mission!", this);
            return;
        }

        if (mission.IsSpawned)
            OnMissionStateChanged(mission.CurrentState);
    }

    private void OnDisable()
    {
        if (mission != null)
            mission.StateChanged -= OnMissionStateChanged;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryExtract(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryExtract(other);
    }

    private void TryExtract(Collider2D other)
    {
        if (mission == null || !mission.IsSpawned ||
            !mission.IsServer || !mission.IsGameplayRunning)
            return;

        SecurityPuzzleState state = mission.CurrentState;

        if (state != SecurityPuzzleState.ArtifactAcquired &&
            state != SecurityPuzzleState.Escape)
            return;

        NetworkObject player =
            other.GetComponentInParent<NetworkObject>();

        if (player == null || !player.IsSpawned ||
            !player.CompareTag("Player"))
            return;

        mission.CompleteMissionOnServer();
    }

    private void OnMissionStateChanged(SecurityPuzzleState state)
    {
        if (victoryShown || mission == null)
            return;

        if (state != SecurityPuzzleState.Completed ||
            !mission.IsClockFinished)
            return;

        if (VictoryManager.Instance == null)
        {
            Debug.LogError("[Extraction] Không tìm thấy VictoryManager!");
            return;
        }

        victoryShown = true;

        VictoryManager.Instance.ShowMultiplayerVictory(
            (float)mission.ElapsedSeconds
        );
    }
}