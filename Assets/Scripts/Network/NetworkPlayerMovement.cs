using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody2D))]
public class NetworkPlayerMovement : NetworkBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float walkSpeed = 3f;
    [SerializeField] private float runSpeed = 5f;
    [SerializeField] private float crouchSpeed = 1.5f;
    [SerializeField] private float sendInterval = 0.05f;

    [Header("Noise Settings")]
    [SerializeField] private float noiseRadius = 5f;
    [SerializeField] private float footstepInterval = 0.5f;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Color hostColor = Color.yellow;
    [SerializeField] private Color clientColor = Color.cyan;
    [SerializeField] private Color crouchColor = Color.gray;

    private readonly NetworkVariable<bool> isCrouching =
        new NetworkVariable<bool>(false);

    private readonly NetworkVariable<bool> isRunning =
        new NetworkVariable<bool>(false);

    private readonly NetworkVariable<bool> isMoving =
        new NetworkVariable<bool>(false);

    private readonly HashSet<Collider2D> woodenFloors =
        new HashSet<Collider2D>();

    private Rigidbody2D rb;
    private Vector2 serverInput;

    private bool localCrouching;
    private float sendTimer;
    private float footstepTimer;

    public bool IsCrouching => isCrouching.Value;
    public bool IsRunning => isRunning.Value;
    public bool IsMoving => isMoving.Value;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        rb.simulated = IsServer;

        localCrouching = isCrouching.Value;

        isCrouching.OnValueChanged += OnCrouchChanged;

        UpdateVisual();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (NetworkMissionState.Instance == null ||
    !NetworkMissionState.Instance.IsGameplayRunning)
        {
            sendTimer = 0f;
            return;
        }

        Vector2 input = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        );

        input = input.normalized;

        if (Input.GetKeyDown(KeyCode.LeftControl) ||
            Input.GetKeyDown(KeyCode.RightControl))
        {
            localCrouching = !localCrouching;
        }

        bool holdingShift =
            Input.GetKey(KeyCode.LeftShift) ||
            Input.GetKey(KeyCode.RightShift);

        // Giống PlayerMovement Singleplayer.
        if (holdingShift)
            localCrouching = false;

        bool running =
            holdingShift &&
            !localCrouching &&
            input.sqrMagnitude > 0f;

        sendTimer += Time.deltaTime;

        if (sendTimer < sendInterval)
            return;

        sendTimer = 0f;

        SubmitInputRpc(input, localCrouching, running);
    }

    [Rpc(SendTo.Server, RequireOwnership = true)]
    private void SubmitInputRpc(
        Vector2 input,
        bool crouching,
        bool running)
    {
        serverInput = Vector2.ClampMagnitude(input, 1f);

        isCrouching.Value = crouching;
        isMoving.Value = serverInput.sqrMagnitude > 0f;

        isRunning.Value =
            running &&
            !crouching &&
            isMoving.Value;
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;


        if (NetworkMissionState.Instance == null ||
    !NetworkMissionState.Instance.IsGameplayRunning)
        {
            serverInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float speed;

        if (isCrouching.Value)
            speed = crouchSpeed;
        else if (isRunning.Value)
            speed = runSpeed;
        else
            speed = walkSpeed;

        rb.linearVelocity = serverInput * speed;

        CheckFootstepNoise();
    }

    // ==========================================
    // NOISE
    // ==========================================

    private void CheckFootstepNoise()
    {
        woodenFloors.RemoveWhere(
            floor => floor == null ||
                     !floor.enabled ||
                     !floor.gameObject.activeInHierarchy
        );

        if (woodenFloors.Count == 0 ||
            isCrouching.Value ||
            !isMoving.Value)
        {
            footstepTimer = 0f;
            return;
        }

        footstepTimer += Time.fixedDeltaTime;

        if (footstepTimer < footstepInterval)
            return;

        footstepTimer = 0f;

        PlayerNoise.EmitAt(rb.position, noiseRadius);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsSpawned || !IsServer)
            return;

        if (other.GetComponentInParent<WoodenFloor>() != null)
            woodenFloors.Add(other);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        woodenFloors.Remove(other);
    }

    // ==========================================
    // VISUAL
    // ==========================================

    private void OnCrouchChanged(bool oldValue, bool newValue)
    {
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null)
            return;

        if (isCrouching.Value)
        {
            spriteRenderer.color = crouchColor;
            return;
        }

        spriteRenderer.color =
            OwnerClientId == NetworkManager.ServerClientId
                ? hostColor
                : clientColor;
    }

    public override void OnNetworkDespawn()
    {
        isCrouching.OnValueChanged -= OnCrouchChanged;

        serverInput = Vector2.zero;
        localCrouching = false;
        sendTimer = 0f;
        footstepTimer = 0f;

        woodenFloors.Clear();
    }
}