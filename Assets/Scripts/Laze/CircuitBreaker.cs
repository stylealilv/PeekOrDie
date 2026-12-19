
using System.Collections.Generic;
using UnityEngine;

public enum CircuitBreakerType
{
    Breaker1,
    Breaker2,
    Breaker3
}

[RequireComponent(typeof(Collider2D))]
public class CircuitBreaker : MonoBehaviour
{
    [Header("Breaker Settings")]
    [SerializeField] private CircuitBreakerType breakerType;

    [Header("References")]
    [SerializeField] private SecurityPuzzleManager puzzleManager;
    [SerializeField] private MissionUI missionUI;

    private readonly HashSet<Collider2D> playerColliders =
        new HashSet<Collider2D>();

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;
    }

    private void Start()
    {
        if (puzzleManager == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Chưa gán SecurityPuzzleManager!",
                this
            );

            enabled = false;
            return;
        }

        if (missionUI == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Chưa gán MissionUI!",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        if (playerColliders.Count == 0)
            return;

        if (Input.GetKeyDown(KeyCode.E))
        {
            Interact();
        }
    }

    private void Interact()
    {
        switch (breakerType)
        {
            case CircuitBreakerType.Breaker1:
                puzzleManager.UseBreaker1();
                break;

            case CircuitBreakerType.Breaker2:
                puzzleManager.UseBreaker2();
                break;

            case CircuitBreakerType.Breaker3:
                puzzleManager.UseBreaker3();
                break;
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Add(other);

        missionUI.ShowInteractionPrompt(
            this,
            "Nhấn E để tương tác với cầu dao"
        );
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Remove(other);

        if (playerColliders.Count == 0)
        {
            missionUI.HideInteractionPrompt(this);
        }
    }

    private bool IsPlayer(Collider2D other)
    {
        return other.CompareTag("Player") ||
               other.transform.root.CompareTag("Player") ||
               (other.attachedRigidbody != null &&
                other.attachedRigidbody.CompareTag("Player"));
    }

    private void OnDisable()
    {
        if (missionUI != null)
            missionUI.HideInteractionPrompt(this);

        playerColliders.Clear();
    }
}
