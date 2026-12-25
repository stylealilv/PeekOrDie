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

    private Vector2 localInput;
    private Vector2 lastSentInput;

    private bool localCrouching;
    private bool localRunning;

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
        if (IsOwner)
        {
            // Người sở hữu điều khiển Player của mình.
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.simulated = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }
        else if (IsServer)
        {
            // Bản Player Client trên Host giữ Collider
            // để Host có thể kiểm tra các tương tác.
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = true;
        }
        else
        {
            // Player của người khác được NetworkTransform hiển thị.
            rb.simulated = false;
        }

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

        bool inputChanged =
            !hasSentInput ||
            localInput != lastSentInput ||
            localCrouching != lastSentCrouching ||
            localRunning != lastSentRunning;

        bool intervalReached =
            sendTimer >= Mathf.Max(0.01f, sendInterval);

        if (!inputChanged && !intervalReached)
            return;

        // Host dùng trạng thái này cho tiếng động
        // và các thành phần đang đọc trạng thái Player.
        SubmitStateRpc(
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

    [Rpc(SendTo.Server, RequireOwnership = true)]
    private void SubmitStateRpc(
        Vector2 input,
        bool crouching,
        bool running)
    {
        if (!IsServer || !IsGameplayRunning)
            return;

        Vector2 checkedInput =
            Vector2.ClampMagnitude(input, 1f);

        isCrouching.Value = crouching;
        isMoving.Value = checkedInput.sqrMagnitude > 0f;

        isRunning.Value =
            running &&
            !crouching &&
            isMoving.Value;
    }

    private void FixedUpdate()
    {
        if (!IsSpawned)
            return;

        if (IsOwner)
        {
            if (!IsGameplayRunning)
            {
                localInput = Vector2.zero;
                rb.linearVelocity = Vector2.zero;
            }
            else
            {
                float speed;

                if (localCrouching)
                    speed = crouchSpeed;
                else if (localRunning)
                    speed = runSpeed;
                else
                    speed = walkSpeed;

                rb.linearVelocity = localInput * speed;
            }
        }

        // Host tiếp tục phát tiếng động cho Guard.
        if (IsServer)
        {
            if (IsGameplayRunning)
            {
                CheckFootstepNoise();
            }
            else
            {
                footstepTimer = 0f;
            }
        }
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
            transform.position,
            noiseRadius
        );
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

    private void OnCrouchChanged(
        bool previous,
        bool current)
    {
        UpdateVisual();
    }

    private void UpdateVisual()
    {
        if (spriteRenderer == null)
            return;

        bool crouching =
            IsOwner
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

        if (rb != null && rb.simulated &&
            rb.bodyType == RigidbodyType2D.Dynamic)
        {
            rb.linearVelocity = Vector2.zero;
        }

        localInput = Vector2.zero;
        lastSentInput = Vector2.zero;

        localCrouching = false;
        localRunning = false;

        lastSentCrouching = false;
        lastSentRunning = false;
        hasSentInput = false;

        sendTimer = 0f;
        footstepTimer = 0f;

        woodenFloors.Clear();
    }
}