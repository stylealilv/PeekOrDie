
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Artifact : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;
    [SerializeField] private MissionUI missionUI;

    private Collider2D artifactCollider;

    private readonly HashSet<Collider2D> playerColliders =
        new HashSet<Collider2D>();

    private bool isCollected;

    public bool IsCollected => isCollected;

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
            return;
        }

        if (missionUI == null)
        {
            Debug.LogError(
                "Artifact: Chưa gán MissionUI!",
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

        ApplyCollectedVisual();

        if (missionUI != null)
            missionUI.HideInteractionPrompt(this);

        Debug.Log("Artifact: Đã thu thập cổ vật!");
    }

    public void RestoreCollectedState(bool collected)
    {
        isCollected = collected;
        ApplyCollectedVisual();

        if (collected)
        {
            playerColliders.Clear();

            if (missionUI != null)
                missionUI.HideInteractionPrompt(this);
        }
    }

    private void ApplyCollectedVisual()
    {
        SpriteRenderer[] renderers =
            GetComponentsInChildren<SpriteRenderer>(true);

        foreach (SpriteRenderer sprite in renderers)
        {
            sprite.enabled = !isCollected;
        }

        if (artifactCollider != null)
            artifactCollider.enabled = !isCollected;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other) || isCollected)
            return;

        playerColliders.Add(other);

        if (missionUI != null)
        {
            missionUI.ShowInteractionPrompt(
                this,
                "Nhấn E để lấy cổ vật"
            );
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Remove(other);

        if (playerColliders.Count == 0 && missionUI != null)
            missionUI.HideInteractionPrompt(this);
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other.attachedRigidbody != null)
            return other.attachedRigidbody.CompareTag("Player");

        return other.transform.root.CompareTag("Player");
    }

    private void OnDisable()
    {
        if (missionUI != null)
            missionUI.HideInteractionPrompt(this);

        playerColliders.Clear();
    }
}
