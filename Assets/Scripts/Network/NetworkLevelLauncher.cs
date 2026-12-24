using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;

public class NetworkLevelLauncher : MonoBehaviour
{
    [Header("Scene Settings")]
    [SerializeField]
    private string sceneName = "GamePlayMultiplayer";

    [Header("Player Prefab")]
    [SerializeField]
    private GameObject playerPrefab;

    [Header("Spawn Positions")]
    [SerializeField]
    private Vector2 hostSpawn = new Vector2(-2f, -4f);

    [SerializeField]
    private Vector2 clientSpawn = new Vector2(-1f, -4f);

    private NetworkSceneManager networkSceneManager;
    private bool isLoading;

    // ==========================================
    // START MULTIPLAYER
    // ==========================================

    public void StartMultiplayer()
    {
        if (isLoading)
            return;

        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsHost)
        {
            Debug.LogWarning(
                "[Multiplayer] Chỉ Host có thể bắt đầu."
            );

            return;
        }

        if (manager.ConnectedClientsIds.Count < 2)
        {
            Debug.LogWarning(
                "[Multiplayer] Cần đủ 2 người chơi."
            );

            return;
        }

        if (playerPrefab == null)
        {
            Debug.LogError(
                "[Multiplayer] Chưa gán Player Prefab!"
            );

            return;
        }

        if (playerPrefab.GetComponent<NetworkObject>() == null)
        {
            Debug.LogError(
                "[Multiplayer] Prefab thiếu NetworkObject!"
            );

            return;
        }

        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                $"[Multiplayer] Không tải được scene {sceneName}."
            );

            return;
        }

        networkSceneManager = manager.SceneManager;

        if (networkSceneManager == null)
        {
            Debug.LogError(
                "[Multiplayer] Network Scene Manager chưa sẵn sàng."
            );

            return;
        }

        isLoading = true;

        networkSceneManager.OnLoadEventCompleted += OnSceneReady;

        Time.timeScale = 1f;

        SceneEventProgressStatus result =
            networkSceneManager.LoadScene(
                sceneName,
                LoadSceneMode.Single
            );

        if (result != SceneEventProgressStatus.Started)
        {
            networkSceneManager.OnLoadEventCompleted -= OnSceneReady;

            isLoading = false;

            Debug.LogError(
                $"[Multiplayer] Load scene thất bại: {result}"
            );
        }
    }

    // ==========================================
    // SCENE LOADED
    // ==========================================

    private void OnSceneReady(
        string loadedScene,
        LoadSceneMode mode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut)
    {
        if (loadedScene != sceneName)
            return;

        networkSceneManager.OnLoadEventCompleted -= OnSceneReady;

        isLoading = false;

        NetworkManager manager = NetworkManager.Singleton;

        if (manager == null || !manager.IsServer)
            return;

        if (clientsTimedOut.Count > 0)
        {
            Debug.LogError(
                "[Multiplayer] Có người tải scene quá thời gian."
            );

            return;
        }

        SpawnPlayers(manager, clientsCompleted);
    }

    // ==========================================
    // SPAWN PLAYERS
    // ==========================================

    private void SpawnPlayers(
        NetworkManager manager,
        List<ulong> clientsCompleted)
    {
        int spawnCount = 0;

        foreach (ulong clientId in clientsCompleted)
        {
            if (!manager.ConnectedClients.TryGetValue(
                clientId,
                out NetworkClient client))
            {
                continue;
            }

            if (client.PlayerObject != null)
                continue;

            Vector2 spawnPosition =
                clientId == NetworkManager.ServerClientId
                    ? hostSpawn
                    : clientSpawn;

            Vector3 position = new Vector3(
                spawnPosition.x,
                spawnPosition.y,
                0f
            );

            GameObject player = Instantiate(
                playerPrefab,
                position,
                Quaternion.identity
            );

            NetworkObject networkObject =
                player.GetComponent<NetworkObject>();

            networkObject.SpawnAsPlayerObject(clientId, true);

            spawnCount++;

            Debug.Log(
                $"[Multiplayer] Spawn Player {clientId} " +
                $"tại {position}"
            );
        }

        Debug.Log(
            $"[Multiplayer] Đã tạo {spawnCount} Player " +
            $"trong {sceneName}."
        );
    }

    private void OnDestroy()
    {
        if (networkSceneManager != null)
        {
            networkSceneManager.OnLoadEventCompleted -= OnSceneReady;
        }
    }
}