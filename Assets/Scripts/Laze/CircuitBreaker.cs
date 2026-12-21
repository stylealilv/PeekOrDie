
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(SpriteRenderer))]
public class CircuitBreaker : MonoBehaviour
{
    [Header("Breaker References")]
    [SerializeField] private LaserDoor laserDoor;
    [SerializeField] private MissionUI missionUI;

    [Header("Breaker Sprites")]
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    private SpriteRenderer breakerRenderer;

    private readonly HashSet<Collider2D> playerColliders =
        new HashSet<Collider2D>();

    private void Awake()
    {
        GetComponent<Collider2D>().isTrigger = true;

        breakerRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        if (laserDoor == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Chưa gán Laser Door!",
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
            return;
        }

        if (closedSprite == null || openSprite == null)
        {
            Debug.LogError(
                $"{gameObject.name}: Chưa gán đủ Closed Sprite và Open Sprite!",
                this
            );

            enabled = false;
            return;
        }

        UpdateBreakerSprite();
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
        if (laserDoor == null)
            return;

        bool newLaserState = !laserDoor.IsActive;

        laserDoor.SetLaserActive(newLaserState);

        UpdateBreakerSprite();

        Debug.Log(
            $"{gameObject.name}: " +
            $"Laser {laserDoor.gameObject.name} " +
            $"{(newLaserState ? "ON" : "OFF")}"
        );
    }

    private void UpdateBreakerSprite()
    {
        if (laserDoor == null || breakerRenderer == null)
            return;

        breakerRenderer.sprite = laserDoor.IsActive
            ? closedSprite
            : openSprite;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Add(other);

        if (missionUI != null)
        {
            missionUI.ShowInteractionPrompt(
                this,
                "Nhấn E để tương tác với cầu dao"
            );
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!IsPlayer(other))
            return;

        playerColliders.Remove(other);

        if (playerColliders.Count == 0 && missionUI != null)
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
        {
            missionUI.HideInteractionPrompt(this);
        }

        playerColliders.Clear();
    }
}
