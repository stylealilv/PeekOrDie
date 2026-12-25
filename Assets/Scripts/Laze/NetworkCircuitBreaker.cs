using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(SpriteRenderer))]
public class NetworkCircuitBreaker : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkLaserDoor laserDoor;

    [Header("Sprites")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    [Header("Interaction")]
    [SerializeField] private float interactionDistance = 1.5f;

    private SpriteRenderer breakerRenderer;

    private void Awake()
    {
        breakerRenderer = GetComponent<SpriteRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        if (laserDoor == null)
        {
            Debug.LogError(
                $"[{name}] Chưa gán NetworkLaserDoor!",
                this
            );

            return;
        }

        laserDoor.OnLaserStateChanged += UpdateSprite;

        UpdateSprite(laserDoor.IsActive);
    }

    private void Update()
    {
        if (!IsSpawned || laserDoor == null)
            return;

        NetworkMissionState mission =
            NetworkMissionState.Instance;

        if (mission == null || !mission.IsGameplayRunning)
            return;

        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsClient)
            return;

        NetworkObject player =
            manager.LocalClient?.PlayerObject;

        if (player == null)
            return;

        if (!IsWithinRange(player.transform.position))
            return;

        if (Input.GetKeyDown(KeyCode.E))
            RequestInteractRpc();
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    private void RequestInteractRpc(
        RpcParams rpcParams = default)
    {
        if (!IsServer || laserDoor == null)
            return;

        NetworkMissionState mission =
            NetworkMissionState.Instance;

        if (mission == null || !mission.IsGameplayRunning)
            return;

        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null)
            return;

        ulong senderId = rpcParams.Receive.SenderClientId;

        if (!manager.ConnectedClients.TryGetValue(
                senderId,
                out NetworkClient client))
            return;

        NetworkObject player = client.PlayerObject;

        if (player == null)
            return;

        if (!IsWithinRange(player.transform.position))
            return;

        laserDoor.ToggleOnServer();

        Debug.Log(
            $"[Multiplayer] Player {senderId} " +
            $"tương tác cầu dao {name}."
        );
    }

    private bool IsWithinRange(Vector3 playerPosition)
    {
        return Vector2.Distance(
            playerPosition,
            transform.position
        ) <= interactionDistance;
    }

    private void UpdateSprite(bool laserActive)
    {
        if (breakerRenderer == null)
            return;

        Sprite selectedSprite = laserActive
            ? closedSprite
            : openSprite;

        if (selectedSprite != null)
            breakerRenderer.sprite = selectedSprite;
    }

    public override void OnNetworkDespawn()
    {
        if (laserDoor != null)
        {
            laserDoor.OnLaserStateChanged -= UpdateSprite;
        }
    }
}