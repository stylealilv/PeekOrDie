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

    [Header("Client Visual Prediction")]
    [SerializeField] private Transform visualRoot;
    [SerializeField] private bool enableVisualPrediction = true;

    [SerializeField, Min(0.01f)]
    private float maxVisualLead = 0.5f;

    [SerializeField, Min(0f)]
    private float correctionDeadZone = 0.12f;

    [SerializeField, Min(0.1f)]
    private float correctionRate = 4f;

    [SerializeField, Min(0.1f)]
    private float stopCorrectionSpeed = 8f;

    [SerializeField, Min(0.1f)]
    private float snapDistance = 1.5f;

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
    private Vector2 localInput;
    private Vector2 lastSentInput;

    private bool localCrouching;
    private bool localRunning;

    private bool lastSentCrouching;
    private bool lastSentRunning;
    private bool hasSentInput;

    private float sendTimer;
    private float footstepTimer;

    private Vector3 visualBaseLocalPosition;
    private Vector2 predictedPosition;
    private bool predictionInitialized;

    public bool IsCrouching => isCrouching.Value;
    public bool IsRunning => isRunning.Value;
    public bool IsMoving => isMoving.Value;

    private bool HasVisualRoot =>
        visualRoot != null &&
        visualRoot.parent == transform;

    private bool IsGameplayRunning =>
        NetworkMissionState.Instance != null &&
        NetworkMissionState.Instance.IsGameplayRunning;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (spriteRenderer == null)
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();

        if (HasVisualRoot)
            visualBaseLocalPosition = visualRoot.localPosition;
    }

    public override void OnNetworkSpawn()
    {
        rb.simulated = IsServer;

        localCrouching = isCrouching.Value;
        hasSentInput = false;

        isCrouching.OnValueChanged += OnCrouchChanged;

        ResetVisualPrediction();
        UpdateVisual();

        if (IsOwner && !IsServer && !HasVisualRoot)
        {
            Debug.LogWarning(
                "[NetworkPlayer] Chưa gán Visual Root!",
                this
            );
        }
    }

    // ==========================================
    // INPUT
    // ==========================================

    private void Update()
    {
        if (!IsSpawned || !IsOwner)
            return;

        if (!IsGameplayRunning)
        {
            localInput = Vector2.zero;
            localRunning = false;
            sendTimer = 0f;
            hasSentInput = false;
            return;
        }

        localInput = new Vector2(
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

        localRunning =
            holdingShift &&
            !localCrouching &&
            localInput.sqrMagnitude > 0f;

        if (previousCrouching != localCrouching)
            UpdateVisual();

        sendTimer += Time.deltaTime;

        // Gửi ngay khi người chơi thay đổi input.
        bool inputChanged =
            !hasSentInput ||
            localInput != lastSentInput ||
            localCrouching != lastSentCrouching ||
            localRunning != lastSentRunning;

        // Gửi định kỳ để duy trì trạng thái.
        bool sendIntervalReached =
            sendTimer >= Mathf.Max(0.01f, sendInterval);

        if (!inputChanged && !sendIntervalReached)
            return;

        SubmitInputRpc(
            localInput,
            localCrouching,
            localRunning
        );

        lastSentInput = localInput;
        lastSentCrouching = localCrouching;
        lastSentRunning = localRunning;

        hasSentInput = true;
        sendTimer = 0f;
    }

    // ==========================================
    // SERVER MOVEMENT
    // ==========================================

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
            speed = crouchSpeed;
        else if (isRunning.Value)
            speed = runSpeed;
        else
            speed = walkSpeed;

        rb.linearVelocity = serverInput * speed;

        CheckFootstepNoise();
    }

    // ==========================================
    // CLIENT VISUAL PREDICTION
    // ==========================================

    private void LateUpdate()
    {
        if (!IsSpawned || !HasVisualRoot)
            return;

        if (!enableVisualPrediction ||
            !IsOwner ||
            IsServer ||
            !IsGameplayRunning)
        {
            if (predictionInitialized)
                ResetVisualPrediction();

            return;
        }

        float dt = Time.deltaTime;

        if (dt <= 0f)
            return;

        Vector2 networkPosition = transform.position;

        if (!predictionInitialized)
        {
            predictedPosition = networkPosition;
            predictionInitialized = true;
        }

        if (Vector2.Distance(
                predictedPosition,
                networkPosition) > snapDistance)
        {
            predictedPosition = networkPosition;
        }

        float speed;

        if (localCrouching)
            speed = crouchSpeed;
        else if (localRunning)
            speed = runSpeed;
        else
            speed = walkSpeed;

        bool moving = localInput.sqrMagnitude > 0.001f;

        if (moving)
        {
            // Hiển thị phản hồi ngay khi nhấn phím.
            predictedPosition += localInput * speed * dt;

            Vector2 error =
                networkPosition - predictedPosition;

            float errorDistance = error.magnitude;

            // Bỏ qua sai lệch nhỏ trong lúc di chuyển.
            if (errorDistance > correctionDeadZone)
            {
                float excess =
                    errorDistance - correctionDeadZone;

                float correctionDistance =
                    excess * correctionRate * dt;

                predictedPosition = Vector2.MoveTowards(
                    predictedPosition,
                    networkPosition,
                    Mathf.Min(excess, correctionDistance)
                );
            }
        }
        else
        {
            // Khi thả phím, đưa hình ảnh về vị trí mạng.
            predictedPosition = Vector2.MoveTowards(
                predictedPosition,
                networkPosition,
                stopCorrectionSpeed * dt
            );
        }

        // Giới hạn độ lệch so với vị trí mạng.
        Vector2 offset = Vector2.ClampMagnitude(
            predictedPosition - networkPosition,
            maxVisualLead
        );

        predictedPosition = networkPosition + offset;

        // Chỉ thay đổi hình ảnh con.
        Vector3 baseWorldPosition =
            transform.TransformPoint(visualBaseLocalPosition);

        visualRoot.position =
            baseWorldPosition +
            new Vector3(offset.x, offset.y, 0f);
    }

    private void ResetVisualPrediction()
    {
        predictionInitialized = false;

        if (HasVisualRoot)
            visualRoot.localPosition = visualBaseLocalPosition;
    }

    // ==========================================
    // FOOTSTEP NOISE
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

    // ==========================================
    // CLEANUP
    // ==========================================

    public override void OnNetworkDespawn()
    {
        isCrouching.OnValueChanged -= OnCrouchChanged;

        serverInput = Vector2.zero;
        localInput = Vector2.zero;
        lastSentInput = Vector2.zero;

        localCrouching = false;
        localRunning = false;
        hasSentInput = false;

        sendTimer = 0f;
        footstepTimer = 0f;

        woodenFloors.Clear();

        ResetVisualPrediction();
    }
}