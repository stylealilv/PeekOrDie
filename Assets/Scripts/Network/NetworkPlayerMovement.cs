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
    private Vector2 lastSentInput;

    private bool localCrouching;

    private bool lastSentCrouching;
    private bool lastSentRunning;
    private bool hasSentInput;

    private float sendTimer;
    private float footstepTimer;

    public bool IsCrouching => isCrouching.Value;
    public bool IsRunning => isRunning.Value;
    public bool IsMoving => isMoving.Value;

    private bool IsGameplayRunning =>
        NetworkMissionState.Instance != null &&
        NetworkMissionState.Instance.IsGameplayRunning;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponentInChildren<SpriteRenderer>();
        }
    }

    public override void OnNetworkSpawn()
    {
        // Host xử lý vật lý của tất cả Player.
        rb.simulated = IsServer;

        localCrouching = isCrouching.Value;

        hasSentInput = false;
        sendTimer = 0f;

        isCrouching.OnValueChanged += OnCrouchChanged;

        UpdateVisual();
    }

    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (!IsGameplayRunning)
        {
            sendTimer = 0f;
            hasSentInput = false;
            return;
        }

        Vector2 input = new Vector2(
            Input.GetAxisRaw("Horizontal"),
            Input.GetAxisRaw("Vertical")
        ).normalized;

        bool previousCrouching = localCrouching;

        if (Input.GetKeyDown(KeyCode.LeftControl) ||
            Input.GetKeyDown(KeyCode.RightControl))
        {
            localCrouching = !localCrouching;
        }

        bool holdingShift =
            Input.GetKey(KeyCode.LeftShift) ||
            Input.GetKey(KeyCode.RightShift);

        if (holdingShift)
            localCrouching = false;

        bool running =
            holdingShift &&
            !localCrouching &&
            input.sqrMagnitude > 0f;

        if (previousCrouching != localCrouching)
            UpdateVisual();

        sendTimer += Time.deltaTime;

        // Gửi ngay khi nhấn, thả hoặc đổi hướng.
        bool inputChanged =
            !hasSentInput ||
            input != lastSentInput ||
            localCrouching != lastSentCrouching ||
            running != lastSentRunning;

        // Gửi lại định kỳ trong lúc giữ input.
        bool intervalReached =
            sendTimer >= Mathf.Max(0.01f, sendInterval);

        if (!inputChanged && !intervalReached)
            return;

        SubmitInputRpc(
            input,
            localCrouching,
            running
        );

        lastSentInput = input;
        lastSentCrouching = localCrouching;
        lastSentRunning = running;

        hasSentInput = true;
        sendTimer = 0f;
    }

    [Rpc(SendTo.Server, RequireOwnership = true)]
    private void SubmitInputRpc(
        Vector2 input,
        bool crouching,
        bool running)
    {
        if (!IsServer || !IsGameplayRunning)
            return;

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

        if (!IsGameplayRunning)
        {
            serverInput = Vector2.zero;
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float speed;

        if (isCrouching.Value)
        {
            speed = crouchSpeed;
        }
        else if (isRunning.Value)
        {
            speed = runSpeed;
        }
        else
        {
            speed = walkSpeed;
        }

        rb.linearVelocity = serverInput * speed;

        CheckFootstepNoise();
    }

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

        PlayerNoise.EmitAt(
            rb.position,
            noiseRadius
        );
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsSpawned || !IsServer)
            return;

        if (other.GetComponentInParent<WoodenFloor>() != null)
        {
            woodenFloors.Add(other);
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        woodenFloors.Remove(other);
    }

    private void OnCrouchChanged(
        bool oldValue,
        bool newValue)
    {
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null)
            return;

        bool crouching =
            IsOwner && !IsServer
                ? localCrouching
                : isCrouching.Value;

        if (crouching)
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
        lastSentInput = Vector2.zero;

        localCrouching = false;
        lastSentCrouching = false;
        lastSentRunning = false;
        hasSentInput = false;

        sendTimer = 0f;
        footstepTimer = 0f;

        woodenFloors.Clear();
    }
}