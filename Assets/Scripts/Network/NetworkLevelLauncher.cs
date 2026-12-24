using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class NetworkLevelLauncher : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField] private string sceneName = "GamePlayMultiplayer";

    [SerializeField]
    private string nextMultiplayerSceneName = "Level2Multiplayer";

    [Header("Player Prefab")]
    [SerializeField] private GameObject playerPrefab;

    [Header("Level 1 Spawn Positions")]
    [SerializeField] private Vector2 hostSpawn = new Vector2(-2f, -4f);
    [SerializeField] private Vector2 clientSpawn = new Vector2(-1f, -4f);

    [Header("Level 2 Spawn Positions")]
    [SerializeField] private Vector2 level2HostSpawn = new Vector2(-2f, -4f);
    [SerializeField] private Vector2 level2ClientSpawn = new Vector2(-1f, -4f);

    private NetworkSceneManager networkSceneManager;

    private bool isLoading;
    private bool pendingLevel2;
    private bool replacePlayers;
    private string pendingSceneName;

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

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleLocalSceneLoaded;
    }

    // ==========================================
    // START
    // ==========================================

    public void StartMultiplayer()
    {
        if (!CanHostLoadScene())
            return;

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
    // RESTART AFTER VICTORY OR GAME OVER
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
        bool isLevel2 = currentScene == nextMultiplayerSceneName;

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

        if (playerPrefab == null ||
            playerPrefab.GetComponent<NetworkObject>() == null)
        {
            Debug.LogError("[Multiplayer] Player Prefab không hợp lệ!");
            return;
        }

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

        isLoading = true;
        pendingLevel2 = isLevel2;
        replacePlayers = shouldReplacePlayers;
        pendingSceneName = targetScene;

        networkSceneManager.OnLoadEventCompleted += OnSceneReady;

        float previousTimeScale = Time.timeScale;
        Time.timeScale = 1f;

        SceneEventProgressStatus result =
            networkSceneManager.LoadScene(
                targetScene,
                LoadSceneMode.Single
            );

        if (result != SceneEventProgressStatus.Started)
        {
            networkSceneManager.OnLoadEventCompleted -= OnSceneReady;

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

        networkSceneManager.OnLoadEventCompleted -= OnSceneReady;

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

        SpawnPlayers(
            manager,
            clientsCompleted,
            spawnAtLevel2,
            shouldReplacePlayers
        );
    }

    // ==========================================
    // SPAWN
    // ==========================================

    private void SpawnPlayers(
        NetworkManager manager,
        List<ulong> clientsCompleted,
        bool spawnAtLevel2,
        bool shouldReplacePlayers)
    {
        foreach (ulong clientId in clientsCompleted)
        {
            if (!manager.ConnectedClients.TryGetValue(
                clientId,
                out NetworkClient client))
                continue;

            if (client.PlayerObject != null)
            {
                if (!shouldReplacePlayers)
                    continue;

                if (client.PlayerObject.IsSpawned)
                    client.PlayerObject.Despawn(true);
            }

            Vector2 spawnPosition;

            if (spawnAtLevel2)
            {
                spawnPosition =
                    clientId == NetworkManager.ServerClientId
                        ? level2HostSpawn
                        : level2ClientSpawn;
            }
            else
            {
                spawnPosition =
                    clientId == NetworkManager.ServerClientId
                        ? hostSpawn
                        : clientSpawn;
            }

            GameObject player = Instantiate(
                playerPrefab,
                new Vector3(spawnPosition.x, spawnPosition.y, 0f),
                Quaternion.identity
            );

            NetworkObject networkObject =
                player.GetComponent<NetworkObject>();

            networkObject.SpawnAsPlayerObject(clientId, true);

            Debug.Log(
                $"[Multiplayer] Spawn Player {clientId} " +
                $"tại {spawnPosition}"
            );
        }
    }

    private void OnDestroy()
    {
        if (networkSceneManager != null)
        {
            networkSceneManager.OnLoadEventCompleted -= OnSceneReady;
        }
    }
}