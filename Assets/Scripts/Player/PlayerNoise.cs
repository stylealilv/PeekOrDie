
using System;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerMovement))]
public class PlayerNoise : MonoBehaviour
{
    [Header("Noise Settings")]
    [SerializeField] private float noiseRadius = 5f;

    [Header("Footstep Settings")]
    [SerializeField] private float footstepInterval = 0.5f;

    private PlayerMovement playerMovement;

    private readonly HashSet<Collider2D> woodenFloorColliders =
        new HashSet<Collider2D>();

    private float footstepTimer;

    // Các hệ thống khác, ví dụ Guard, có thể đăng ký nhận sự kiện này.
    public static event Action<Vector2, float> OnNoiseEmitted;

    private void Awake()
    {
        playerMovement = GetComponent<PlayerMovement>();
    }

    private void Update()
    {
        CheckFootstepNoise();
    }

    private void CheckFootstepNoise()
    {
        // Không đứng trên sàn gỗ thì không phát Noise.
        if (woodenFloorColliders.Count == 0)
        {
            footstepTimer = 0f;
            return;
        }

        // Đang Crouch hoặc đứng yên thì không phát Noise.
        if (playerMovement.IsCrouching || !playerMovement.IsMoving)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;

        if (footstepTimer >= footstepInterval)
        {
            footstepTimer = 0f;
            EmitNoise();
        }
    }

    private void EmitNoise()
    {
        Vector2 noisePosition = transform.position;

        OnNoiseEmitted?.Invoke(noisePosition, noiseRadius);

        Debug.Log(
            $"Player phát ra tiếng động! " +
            $"Vị trí: {noisePosition}, Bán kính: {noiseRadius}"
        );

        // Hiển thị bán kính Noise trong Scene khi bật Gizmos.
        Debug.DrawRay(
            noisePosition,
            Vector2.up * noiseRadius,
            Color.yellow,
            0.5f
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        WoodenFloor woodenFloor =
            other.GetComponentInParent<WoodenFloor>();

        if (woodenFloor != null)
        {
            woodenFloorColliders.Add(other);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        woodenFloorColliders.Remove(other);
    }
}
