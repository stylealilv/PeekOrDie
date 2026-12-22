
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class ExtractionPoint : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;
    [SerializeField] private MissionUI missionUI;

    private bool isCompleted;

    public bool IsCompleted => isCompleted;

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
            return;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (isCompleted || !IsPlayer(other))
            return;

        if (puzzleManager.TryCompleteMission())
        {
            isCompleted = true;

            if (VictoryManager.Instance != null)
            {
                VictoryManager.Instance.ShowVictory();
            }
            else
            {
                Debug.LogError(
                    "ExtractionPoint: Không tìm thấy VictoryManager!"
                );
            }

            Debug.Log("EXTRACT SUCCESS! Nhiệm vụ hoàn thành.");
        }
        else
        {
            if (missionUI != null)
                missionUI.ShowExitIncomplete();
        }
    }

    public void RestoreCompletedState(bool completed)
    {
        isCompleted = completed;
    }

    private bool IsPlayer(Collider2D other)
    {
        if (other.attachedRigidbody != null)
            return other.attachedRigidbody.CompareTag("Player");

        return other.transform.root.CompareTag("Player");
    }
}
