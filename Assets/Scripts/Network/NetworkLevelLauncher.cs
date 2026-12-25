using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class NetworkLevelLauncher : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField]
    private string sceneName =
        "GamePlayMultiplayer";

    [SerializeField]
    private string nextMultiplayerSceneName =
        "Level2Multiplayer";

    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Level 1 Spawn Positions")]
    [SerializeField]
    private Vector2 hostSpawn =
        new Vector2(-2f, -4f);

    [SerializeField]
    private Vector2 clientSpawn =
        new Vector2(-1f, -4f);

    [Header("Level 2 Spawn Positions")]
    [SerializeField]
    private Vector2 level2HostSpawn =
        new Vector2(-2f, -4f);

    [SerializeField]
    private Vector2 level2ClientSpawn =
        new Vector2(-1f, -4f);

    private NetworkSceneManager networkSceneManager;
    private NetworkSceneManager watchedSceneManager;

    private bool isLoading;
    private bool pendingLevel2;
    private bool replacePlayers;
    private string pendingSceneName;

    // Client đã đồng bộ scene và đang chờ kiểm tra Player.
    private readonly Dictionary<ulong, float> pendingSpawns =
        new Dictionary<ulong, float>();

    public bool IsLoading => isLoading;

    public bool HasNextMultiplayerLevel =>
        SceneManager.GetActiveScene().name == sceneName &&
        !string.IsNullOrWhiteSpace(nextMultiplayerSceneName) &&
        Application.CanStreamedLevelBeLoaded(
            nextMultiplayerSceneName
        );

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleLocalSceneLoaded;
    }

    private void Update()
    {
        BindSceneEvents();

        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null ||
            !manager.IsServer ||
            isLoading)
            return;

        ProcessPendingSpawns(manager);
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleLocalSceneLoaded;

        UnbindSceneEvents();

        if (networkSceneManager != null)
        {
            networkSceneManager.OnLoadEventCompleted -=
                OnSceneReady;
        }

        pendingSpawns.Clear();
    }

    // ==========================================
    // NETWORK SCENE EVENTS
    // ==========================================

    private void BindSceneEvents()
    {
        NetworkManager manager = NetworkManager.Singleton;

        NetworkSceneManager current = null;

        if (manager != null && manager.IsServer)
            current = manager.SceneManager;

        if (current == watchedSceneManager)
            return;

        UnbindSceneEvents();

        watchedSceneManager = current;

        if (watchedSceneManager != null)
        {
            watchedSceneManager.OnSceneEvent +=
                HandleNetworkSceneEvent;
        }
    }

    private void UnbindSceneEvents()
    {
        if (watchedSceneManager != null)
        {
            watchedSceneManager.OnSceneEvent -=
                HandleNetworkSceneEvent;
        }

        watchedSceneManager = null;
        pendingSpawns.Clear();
    }

    private void HandleNetworkSceneEvent(SceneEvent sceneEvent)
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsServer)
            return;

        if (sceneEvent.SceneEventType !=
            SceneEventType.SynchronizeComplete)
            return;

        ulong clientId = sceneEvent.ClientId;

        if (clientId == NetworkManager.ServerClientId)
            return;

        // Không spawn ngay trong callback scene.
        pendingSpawns[clientId] = Time.realtimeSinceStartup;

        Debug.Log(
            $"[Multiplayer] Client {clientId} đã đồng bộ scene."
        );
    }

    private void ProcessPendingSpawns(NetworkManager manager)
    {
        if (pendingSpawns.Count == 0)
            return;

        string currentScene =
            SceneManager.GetActiveScene().name;

        bool isLevel1 = currentScene == sceneName;

        bool isLevel2 =
            !string.IsNullOrWhiteSpace(nextMultiplayerSceneName) &&
            currentScene == nextMultiplayerSceneName;

        // Nếu vẫn đang ở MainMenu thì chưa cần tạo Player.
        if (!isLevel1 && !isLevel2)
        {
            pendingSpawns.Clear();
            return;
        }

        List<ulong> clientIds =
            new List<ulong>(pendingSpawns.Keys);

        foreach (ulong clientId in clientIds)
        {
            if (!manager.ConnectedClients.ContainsKey(clientId))
            {
                // Cho Netcode thêm thời gian cập nhật kết nối.
                if (Time.realtimeSinceStartup -
                    pendingSpawns[clientId] > 10f)
                {
                    pendingSpawns.Remove(clientId);
                }

                continue;
            }

            bool success = SpawnPlayer(
                manager,
                clientId,
                isLevel2,
                false
            );

            pendingSpawns.Remove(clientId);

            if (success)
            {
                Debug.Log(
                    $"[Multiplayer] Đã xử lý Player " +
                    $"cho Client {clientId} sau đồng bộ."
                );
            }
        }
    }

    // ==========================================
    // START
    // ==========================================

    public void StartMultiplayer()
    {
        if (!CanHostLoadScene())
            return;

        BindSceneEvents();

        LoadNetworkScene(sceneName, false, false);
    }

    // ==========================================
    // NEXT LEVEL
    // ==========================================

    public void StartNextMultiplayerLevel()
    {
        if (!CanHostLoadScene())
            return;

        NetworkMissionState mission =
            NetworkMissionState.Instance;

        if (mission == null ||
            !mission.IsSpawned ||
            mission.CurrentState != SecurityPuzzleState.Completed)
            return;

        if (!HasNextMultiplayerLevel)
            return;

        LoadNetworkScene(
            nextMultiplayerSceneName,
            true,
            true
        );
    }

    // ==========================================
    // RESTART
    // ==========================================

    public void RestartMultiplayerLevel()
    {
        if (!CanHostLoadScene())
            return;

        NetworkMissionState mission =
            NetworkMissionState.Instance;

        if (mission == null || !mission.IsSpawned)
            return;

        bool canRestart =
            mission.IsMissionLost ||
            mission.CurrentState == SecurityPuzzleState.Completed;

        if (!canRestart)
            return;

        string currentScene =
            SceneManager.GetActiveScene().name;

        bool isLevel1 = currentScene == sceneName;

        bool isLevel2 =
            !string.IsNullOrWhiteSpace(nextMultiplayerSceneName) &&
            currentScene == nextMultiplayerSceneName;

        if (!isLevel1 && !isLevel2)
            return;

        LoadNetworkScene(
            currentScene,
            isLevel2,
            true
        );
    }

    // ==========================================
    // VALIDATION
    // ==========================================

    private bool CanHostLoadScene()
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (isLoading || manager == null || !manager.IsHost)
            return false;

        if (manager.ConnectedClientsIds.Count < 2)
        {
            Debug.LogWarning(
                "[Multiplayer] Cần đủ 2 người chơi."
            );

            return false;
        }

        return true;
    }

    private bool IsPlayerPrefabValid()
    {
        if (playerPrefab == null ||
            playerPrefab.GetComponent<NetworkObject>() == null)
        {
            Debug.LogError(
                "[Multiplayer] Player Prefab không hợp lệ!"
            );

            return false;
        }

        return true;
    }

    // ==========================================
    // LOAD SCENE
    // ==========================================

    private void LoadNetworkScene(
        string targetScene,
        bool isLevel2,
        bool shouldReplacePlayers)
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsHost || isLoading)
            return;

        if (!IsPlayerPrefabValid())
            return;

        if (string.IsNullOrWhiteSpace(targetScene) ||
            !Application.CanStreamedLevelBeLoaded(targetScene))
        {
            Debug.LogError(
                $"[Multiplayer] Không tải được {targetScene}."
            );

            return;
        }

        networkSceneManager = manager.SceneManager;

        if (networkSceneManager == null)
            return;

        BindSceneEvents();

        isLoading = true;
        pendingLevel2 = isLevel2;
        replacePlayers = shouldReplacePlayers;
        pendingSceneName = targetScene;

        networkSceneManager.OnLoadEventCompleted +=
            OnSceneReady;

        float previousTimeScale = Time.timeScale;

        Time.timeScale = 1f;

        SceneEventProgressStatus result =
            networkSceneManager.LoadScene(
                targetScene,
                LoadSceneMode.Single
            );

        if (result != SceneEventProgressStatus.Started)
        {
            networkSceneManager.OnLoadEventCompleted -=
                OnSceneReady;

            isLoading = false;
            pendingLevel2 = false;
            replacePlayers = false;
            pendingSceneName = null;

            Time.timeScale = previousTimeScale;

            Debug.LogError(
                $"[Multiplayer] Load Scene thất bại: {result}"
            );
        }
    }

    private void HandleLocalSceneLoaded(
        Scene scene,
        LoadSceneMode mode)
    {
        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsListening)
            return;

        if (scene.name == sceneName ||
            scene.name == nextMultiplayerSceneName)
        {
            Time.timeScale = 1f;
        }
    }

    // ==========================================
    // SCENE READY
    // ==========================================

    private void OnSceneReady(
        string loadedScene,
        LoadSceneMode mode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut)
    {
        if (loadedScene != pendingSceneName)
            return;

        if (networkSceneManager != null)
        {
            networkSceneManager.OnLoadEventCompleted -=
                OnSceneReady;
        }

        bool spawnAtLevel2 = pendingLevel2;
        bool shouldReplacePlayers = replacePlayers;

        isLoading = false;
        pendingLevel2 = false;
        replacePlayers = false;
        pendingSceneName = null;

        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsServer)
            return;

        if (clientsTimedOut.Count > 0)
        {
            Debug.LogError(
                "[Multiplayer] Có người chơi tải Scene quá thời gian."
            );

            return;
        }

        foreach (ulong clientId in clientsCompleted)
        {
            SpawnPlayer(
                manager,
                clientId,
                spawnAtLevel2,
                shouldReplacePlayers
            );
        }
    }

    // ==========================================
    // SPAWN PLAYER
    // ==========================================

    private bool SpawnPlayer(
        NetworkManager manager,
        ulong clientId,
        bool spawnAtLevel2,
        bool shouldReplacePlayer)
    {
        if (manager == null || !manager.IsServer)
            return false;

        if (!IsPlayerPrefabValid())
            return false;

        if (!manager.ConnectedClients.TryGetValue(
            clientId,
            out NetworkClient client))
            return false;

        if (client.PlayerObject != null &&
            client.PlayerObject.IsSpawned)
        {
            // Đã có Player thì không tạo thêm.
            if (!shouldReplacePlayer)
                return true;

            client.PlayerObject.Despawn(true);
        }

        bool isHost =
            clientId == NetworkManager.ServerClientId;

        Vector2 spawnPosition;

        if (spawnAtLevel2)
        {
            spawnPosition = isHost
                ? level2HostSpawn
                : level2ClientSpawn;
        }
        else
        {
            spawnPosition = isHost
                ? hostSpawn
                : clientSpawn;
        }

        GameObject player = Instantiate(
            playerPrefab,
            new Vector3(
                spawnPosition.x,
                spawnPosition.y,
                0f
            ),
            Quaternion.identity
        );

        NetworkObject networkObject =
            player.GetComponent<NetworkObject>();

        networkObject.SpawnAsPlayerObject(clientId, true);

        Debug.Log(
            $"[Multiplayer] Spawn Player {clientId} " +
            $"tại {spawnPosition}"
        );

        return true;
    }
}