using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Collider2D))]
public class NetworkArtifact : NetworkBehaviour
{
    [SerializeField] private NetworkMissionState mission;
    [SerializeField] private MissionUI missionUI;
    [SerializeField] private float interactionDistance = 1.5f;

    private Collider2D triggerCollider;
    private SpriteRenderer[] sprites;
    private bool showingPrompt;

    private void Awake()
    {
        triggerCollider = GetComponent<Collider2D>();
        triggerCollider.isTrigger = true;

        sprites = GetComponentsInChildren<SpriteRenderer>(true);
    }

    public override void OnNetworkSpawn()
    {
        if (mission == null)
        {
            Debug.LogError(
                "[NetworkArtifact] Chưa gán NetworkMissionState!",
                this
            );
            return;
        }

        mission.StateChanged += HandleStateChanged;
        ApplyVisual();
    }

    private bool IsCollected()
    {
        if (mission == null)
            return false;

        SecurityPuzzleState state = mission.CurrentState;

        return state == SecurityPuzzleState.ArtifactAcquired ||
               state == SecurityPuzzleState.Escape ||
               state == SecurityPuzzleState.Completed;
    }

    private void Update()
    {
        if (!IsSpawned || mission == null)
            return;

        NetworkManager manager = NetworkManager.Singleton;
        NetworkObject player = manager != null
            ? manager.LocalClient?.PlayerObject
            : null;

        bool canInteract =
            player != null &&
            !IsCollected() &&
            IsWithinRange(player.transform.position);

        if (missionUI != null && canInteract != showingPrompt)
        {
            showingPrompt = canInteract;

            if (canInteract)
                missionUI.ShowInteractionPrompt(this, "Nhấn E để lấy cổ vật");
            else
                missionUI.HideInteractionPrompt(this);
        }

        if (canInteract && Input.GetKeyDown(KeyCode.E))
            RequestCollectRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void RequestCollectRpc(RpcParams rpcParams = default)
    {
        if (!IsServer || mission == null || IsCollected())
            return;

        NetworkManager manager = NetworkManager.Singleton;
        ulong senderId = rpcParams.Receive.SenderClientId;

        if (manager == null ||
            !manager.ConnectedClients.TryGetValue(senderId, out NetworkClient client))
            return;

        NetworkObject player = client.PlayerObject;

        if (player == null || !IsWithinRange(player.transform.position))
            return;

        if (mission.AcquireArtifactOnServer())
            Debug.Log($"[Multiplayer] Player {senderId} đã lấy cổ vật.");
    }

    private bool IsWithinRange(Vector3 position)
    {
        return Vector2.Distance(position, transform.position)
               <= interactionDistance;
    }

    private void HandleStateChanged(SecurityPuzzleState state)
    {
        ApplyVisual();

        if (state == SecurityPuzzleState.ArtifactAcquired && missionUI != null)
        {
            missionUI.ShowNotification(
                "ĐÃ LẤY CỔ VẬT!\nHãy đến điểm rút lui."
            );
        }
    }

    private void ApplyVisual()
    {
        bool collected = IsCollected();

        foreach (SpriteRenderer sprite in sprites)
        {
            if (sprite != null)
                sprite.enabled = !collected;
        }

        triggerCollider.enabled = !collected;

        if (collected && missionUI != null)
        {
            missionUI.HideInteractionPrompt(this);
            showingPrompt = false;
        }
    }

    public override void OnNetworkDespawn()
    {
        if (mission != null)
            mission.StateChanged -= HandleStateChanged;

        if (missionUI != null)
            missionUI.HideInteractionPrompt(this);

        showingPrompt = false;
    }
}