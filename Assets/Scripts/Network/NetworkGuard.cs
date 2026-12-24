using UnityEngine;
using Unity.Netcode;

[RequireComponent(typeof(NetworkObject))]
[RequireComponent(typeof(Rigidbody2D))]
public class NetworkGuard : NetworkBehaviour
{
    private enum GuardMode
    {
        Patrol,
        Idle,
        Investigate,
        Search,
        Chase,
        Return
    }

    [Header("Guard Type")]
    [SerializeField] private bool suspiciousGuard;

    [Header("References")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private Transform visionCone;
    [SerializeField] private GuardAlertUI alertUI;
    [SerializeField] private NetworkMissionState mission;

    [Header("Movement")]
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float investigateSpeed = 2f;
    [SerializeField] private float chaseSpeed = 2.8f;
    [SerializeField] private float returnSpeed = 2.5f;
    [SerializeField] private float arrivalDistance = 0.1f;

    [Header("Detection")]
    [SerializeField] private float visionDistance = 1.2f;
    [SerializeField] private float visionAngle = 60f;
    [SerializeField] private float detectionDelay = 0.35f;
    [SerializeField] private float searchDuration = 1.5f;
    [SerializeField] private float lostSightDuration = 0.35f;

    [Header("Artifact Boost")]
    [SerializeField] private float movementBonus = 0.5f;
    [SerializeField] private float chaseBonus = 1f;
    [SerializeField] private float visionDistanceBonus = 1f;
    [SerializeField] private float visionAngleBonus = 20f;

    private readonly NetworkVariable<Vector2> lookDirection =
        new NetworkVariable<Vector2>(Vector2.up);

    private readonly NetworkVariable<int> mode =
        new NetworkVariable<int>((int)GuardMode.Idle);

    private Rigidbody2D rb;
    private Vector2 origin;
    private Vector2 investigationPoint;
    private Vector2 searchDirection = Vector2.up;

    private Vector2[] patrolPoints;
    private int waypointIndex;

    private float stateTimer;
    private float detectionTimer;

    private Transform candidate;
    private Transform chaseTarget;

    private GuardMode CurrentMode
    {
        get => (GuardMode)mode.Value;
        set
        {
            if (!IsServer)
                return;

            if (CurrentMode == value)
                return;

            mode.Value = (int)value;
            stateTimer = 0f;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
    }

    public override void OnNetworkSpawn()
    {
        rb.simulated = IsServer;

        mode.OnValueChanged += OnModeChanged;

        if (!IsServer)
            return;

        origin = rb.position;

        if (!suspiciousGuard)
            InitializeWaypoints();

        CurrentMode = suspiciousGuard
            ? GuardMode.Idle
            : GuardMode.Patrol;

        PlayerNoise.OnNoiseEmitted += OnNoise;
    }

    private void InitializeWaypoints()
    {
        if (waypoints == null || waypoints.Length == 0)
        {
            patrolPoints = new Vector2[] { origin };
            return;
        }

        int validCount = 0;

        foreach (Transform point in waypoints)
        {
            if (point != null)
                validCount++;
        }

        patrolPoints = new Vector2[Mathf.Max(1, validCount)];

        if (validCount == 0)
        {
            patrolPoints[0] = origin;
            return;
        }

        int index = 0;

        foreach (Transform point in waypoints)
        {
            if (point != null)
                patrolPoints[index++] = point.position;
        }

        waypointIndex = 0;
    }

    private bool HasArtifactBoost()
    {
        if (mission == null)
            return false;

        SecurityPuzzleState state = mission.CurrentState;

        return state == SecurityPuzzleState.ArtifactAcquired ||
               state == SecurityPuzzleState.Escape ||
               state == SecurityPuzzleState.Completed;
    }

    private void Update()
    {
        if (!IsSpawned)
            return;

        if (mission == null || !mission.IsGameplayRunning)
            return;

        if (IsServer)
        {
            UpdateDetection();
            UpdateStateTimer();
        }

        UpdateVisionRotation();
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer)
            return;

        if (mission == null || !mission.IsGameplayRunning)
            return;

        bool boosted = HasArtifactBoost();

        switch (CurrentMode)
        {
            case GuardMode.Patrol:
                MovePatrol(boosted);
                break;

            case GuardMode.Investigate:
                MoveTowards(
                    investigationPoint,
                    investigateSpeed +
                    (boosted ? movementBonus : 0f)
                );
                break;

            case GuardMode.Chase:
                if (chaseTarget != null)
                {
                    MoveTowards(
                        chaseTarget.position,
                        chaseSpeed + (boosted ? chaseBonus : 0f)
                    );
                }
                else
                {
                    BeginReturn();
                }
                break;

            case GuardMode.Return:
                MoveReturn(boosted);
                break;
        }
    }

    // ==========================================
    // PATROL / MOVEMENT
    // ==========================================

    private void MovePatrol(bool boosted)
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        Vector2 target = patrolPoints[waypointIndex];

        if (Vector2.Distance(rb.position, target) <= arrivalDistance)
        {
            waypointIndex =
                (waypointIndex + 1) % patrolPoints.Length;

            target = patrolPoints[waypointIndex];
        }

        MoveTowards(
            target,
            patrolSpeed + (boosted ? movementBonus : 0f)
        );
    }

    private void MoveTowards(Vector2 target, float speed)
    {
        Vector2 next = Vector2.MoveTowards(
            rb.position,
            target,
            speed * Time.fixedDeltaTime
        );

        Vector2 direction = next - rb.position;

        if (direction.sqrMagnitude > 0.0001f)
            lookDirection.Value = direction.normalized;

        rb.MovePosition(next);
    }

    private Vector2 GetReturnPoint()
    {
        if (suspiciousGuard ||
            patrolPoints == null ||
            patrolPoints.Length == 0)
        {
            return origin;
        }

        float bestDistance = float.MaxValue;
        int bestIndex = 0;

        for (int i = 0; i < patrolPoints.Length; i++)
        {
            float distance = Vector2.Distance(
                rb.position,
                patrolPoints[i]
            );

            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        waypointIndex = bestIndex;
        return patrolPoints[bestIndex];
    }

    private Vector2 returnPoint;

    public void BeginReturn()
    {
        if (!IsServer || CurrentMode == GuardMode.Return)
            return;

        chaseTarget = null;
        candidate = null;
        detectionTimer = 0f;

        returnPoint = GetReturnPoint();
        CurrentMode = GuardMode.Return;
    }

    private void MoveReturn(bool boosted)
    {
        if (Vector2.Distance(rb.position, returnPoint) <= arrivalDistance)
        {
            CurrentMode = suspiciousGuard
                ? GuardMode.Idle
                : GuardMode.Patrol;

            return;
        }

        MoveTowards(
            returnPoint,
            returnSpeed + (boosted ? movementBonus : 0f)
        );
    }

    // ==========================================
    // VISION
    // ==========================================

    private Vector2 VisionOrigin =>
        visionCone != null
            ? (Vector2)visionCone.position
            : rb.position;

    private bool CanSeePlayer(Transform target)
    {
        if (target == null)
            return false;

        bool boosted = HasArtifactBoost();

        float distance =
            visionDistance + (boosted ? visionDistanceBonus : 0f);

        float angle = Mathf.Min(
            360f,
            visionAngle + (boosted ? visionAngleBonus : 0f)
        );

        Vector2 originPoint = VisionOrigin;
        Vector2 targetPoint = target.position;

        Collider2D targetCollider = target.GetComponent<Collider2D>();

        if (targetCollider != null)
            targetPoint = targetCollider.ClosestPoint(originPoint);

        Vector2 direction = targetPoint - originPoint;
        float targetDistance = direction.magnitude;

        if (targetDistance > distance + 0.02f)
            return false;

        if (targetDistance < 0.0001f)
            return true;

        if (Vector2.Angle(lookDirection.Value, direction) >
            angle * 0.5f + 1f)
        {
            return false;
        }

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            originPoint,
            direction.normalized,
            targetDistance
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            if (hit.transform.IsChildOf(transform) ||
                hit.transform.IsChildOf(target))
            {
                continue;
            }

            VisionObstacle obstacle =
                hit.collider.GetComponentInParent<VisionObstacle>();

            if (obstacle != null && obstacle.BlocksVision)
                return false;
        }

        return true;
    }

    private void UpdateDetection()
    {
        if (NetworkManager == null)
            return;

        // Giữ mục tiêu đang đuổi nếu vẫn còn nhìn thấy.
        if (CurrentMode == GuardMode.Chase &&
            chaseTarget != null &&
            CanSeePlayer(chaseTarget))
        {
            return;
        }

        Transform nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (NetworkClient client in NetworkManager.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            Transform target = client.PlayerObject.transform;

            if (!CanSeePlayer(target))
                continue;

            float distance = Vector2.Distance(rb.position, target.position);

            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = target;
            }
        }

        if (nearest != null)
        {
            if (candidate != nearest)
            {
                candidate = nearest;
                detectionTimer = 0f;
            }

            detectionTimer += Time.deltaTime;

            if (detectionTimer >= detectionDelay)
            {
                chaseTarget = nearest;
                CurrentMode = GuardMode.Chase;
            }

            return;
        }

        candidate = null;
        detectionTimer = 0f;

        if (CurrentMode == GuardMode.Chase)
        {
            chaseTarget = null;
            searchDirection = lookDirection.Value;
            CurrentMode = GuardMode.Search;
        }
    }

    private void UpdateVisionRotation()
    {
        if (visionCone == null)
            return;

        Vector2 direction = lookDirection.Value;

        if (direction.sqrMagnitude < 0.0001f)
            return;

        float angle =
            Mathf.Atan2(direction.y, direction.x) *
            Mathf.Rad2Deg - 90f;

        visionCone.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    // ==========================================
    // HEARING / SEARCH
    // ==========================================

    private void OnNoise(Vector2 position, float radius)
    {
        if (!IsServer || !suspiciousGuard)
            return;

        if (CurrentMode == GuardMode.Chase ||
            CurrentMode == GuardMode.Return)
        {
            return;
        }

        if (Vector2.Distance(rb.position, position) > radius)
            return;

        investigationPoint = position;
        CurrentMode = GuardMode.Investigate;
    }

    private void UpdateStateTimer()
    {
        stateTimer += Time.deltaTime;

        if (CurrentMode == GuardMode.Investigate)
        {
            if (Vector2.Distance(rb.position, investigationPoint)
                <= arrivalDistance)
            {
                searchDirection = lookDirection.Value;
                CurrentMode = GuardMode.Search;
            }

            return;
        }

        if (CurrentMode != GuardMode.Search)
            return;

        float duration = suspiciousGuard
            ? searchDuration
            : lostSightDuration;

        if (stateTimer >= duration)
        {
            BeginReturn();
            return;
        }

        float sweep = Mathf.Sin(
            stateTimer / Mathf.Max(duration, 0.01f) *
            Mathf.PI * 2f
        ) * 30f;

        lookDirection.Value =
            Quaternion.Euler(0f, 0f, sweep) *
            searchDirection;
    }

    // ==========================================
    // ALERT UI
    // ==========================================

    private void OnModeChanged(int previous, int current)
    {
        GuardMode currentMode = (GuardMode)current;

        if (alertUI == null)
            return;

        if (currentMode == GuardMode.Chase)
        {
            alertUI.SetAlertState(GuardAlertState.Chase);
        }
        else if (currentMode == GuardMode.Investigate ||
                 currentMode == GuardMode.Search)
        {
            alertUI.SetAlertState(GuardAlertState.Suspicious);
        }
        else
        {
            alertUI.SetAlertState(GuardAlertState.None);
        }
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer)
            PlayerNoise.OnNoiseEmitted -= OnNoise;

        mode.OnValueChanged -= OnModeChanged;

        chaseTarget = null;
        candidate = null;
    }
}