
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ExtractionPoint : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;

    private bool isCompleted;

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        if (puzzleManager == null)
        {
            Debug.LogError(
                "ExtractionPoint: Chưa gán SecurityPuzzleManager!",
                this
            );

            enabled = false;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCompleted || !IsPlayer(other))
            return;

        if (puzzleManager.TryCompleteMission())
        {
            isCompleted = true;

            Debug.Log(
                "EXTRACT SUCCESS! Nhiệm vụ hoàn thành."
            );
        }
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
