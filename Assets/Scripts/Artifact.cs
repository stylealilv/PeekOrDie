
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Artifact : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;

    private Collider2D artifactCollider;

    private readonly HashSet<Collider2D> playerColliders =
        new HashSet<Collider2D>();

    private bool isCollected;

    private void Awake()
    {
        artifactCollider = GetComponent<Collider2D>();
        artifactCollider.isTrigger = true;
    }

    private void Start()
    {
        if (puzzleManager == null)
        {
            Debug.LogError(
                "Artifact: Chưa gán SecurityPuzzleManager!",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        if (isCollected || playerColliders.Count == 0)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            CollectArtifact();
        }
    }

    private void CollectArtifact()
    {
        if (!puzzleManager.TryAcquireArtifact())
            return;

        isCollected = true;

        // Ẩn toàn bộ hình ảnh của cổ vật.
        SpriteRenderer[] renderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        foreach (SpriteRenderer sprite in renderers)
        {
            sprite.enabled = false;
        }

        artifactCollider.enabled = false;

        Debug.Log("Artifact: Đã thu thập cổ vật!");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (IsPlayer(other))
        {
            playerColliders.Add(other);

            if (!isCollected)
            {
                Debug.Log("Nhấn E để lấy cổ vật.");
            }
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        playerColliders.Remove(other);
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other.attachedRigidbody != null)
        {
            return other.attachedRigidbody.CompareTag("Player");
        }

        return other.transform.root.CompareTag("Player");
    }
}
