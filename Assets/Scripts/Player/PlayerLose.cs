using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(Collider2D))]
public class PlayerLose : MonoBehaviour
{
    private NetworkObject networkObject;

    private void Awake()
    {
        networkObject = GetComponentInParent<NetworkObject>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        CheckGuard(collision.collider);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        CheckGuard(other);
    }

    private void CheckGuard(Collider2D other)
    {
        if (other == null)
            return;

        // MULTIPLAYER
        if (networkObject != null)
        {
            NetworkManager manager = NetworkManager.Singleton;

            if (!networkObject.IsSpawned ||
                manager == null ||
                !manager.IsServer)
                return;

            NetworkMissionState mission =
                NetworkMissionState.Instance;

            if (mission == null || !mission.IsGameplayRunning)
                return;

            NetworkGuard guard =
                other.GetComponentInParent<NetworkGuard>();

            if (guard == null || !guard.IsSpawned)
                return;

            // Chỉ tính Collider thân Guard.
            if (other.gameObject != guard.gameObject)
                return;

            mission.FailMissionOnServer();
            return;
        }

        // SINGLEPLAYER
        if (GameOverManager.Instance == null)
            return;

        if (GameOverManager.Instance.IsGameEnded)
            return;

        Transform guardRoot = other.transform.root;

        if (other.CompareTag("Guard") ||
            guardRoot.CompareTag("Guard"))
        {
            GameOverManager.Instance.GameOver();
        }
    }
}