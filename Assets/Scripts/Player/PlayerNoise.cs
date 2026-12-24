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
        if (woodenFloorColliders.Count == 0 ||
            playerMovement.IsCrouching ||
            !playerMovement.IsMoving)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.deltaTime;

        if (footstepTimer < footstepInterval)
            return;

        footstepTimer = 0f;

        EmitAt(transform.position, noiseRadius);
    }

    public static void EmitAt(Vector2 position, float radius)
    {
        OnNoiseEmitted?.Invoke(position, radius);

        Debug.DrawRay(
            position,
            Vector2.up * radius,
            Color.yellow,
            0.5f
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<WoodenFloor>() != null)
            woodenFloorColliders.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        woodenFloorColliders.Remove(other);
    }
}