
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class GuardMovement : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float arrivalDistance = 0.1f;

    [Header("Chase Settings")]
    [SerializeField] private float chaseSpeed = 2.8f;

    [Header("Return Settings")]
    [SerializeField] private float returnSpeed = 2.5f;

    [Header("Artifact Alert Speed Bonus")]
    [SerializeField] private float patrolSpeedBonus = 0.5f;
    [SerializeField] private float chaseSpeedBonus = 1f;
    [SerializeField] private float returnSpeedBonus = 0.5f;

    private Rigidbody2D rb;
    private Vector2[] waypointPositions;

    private int currentWaypointIndex;
    private int returnWaypointIndex;

    private Transform chaseTarget;

    private bool artifactBoostApplied;

    public Vector2 MoveDirection { get; private set; }
    public bool IsChasing { get; private set; }
    public bool IsReturning { get; private set; }
    public bool IsSearching { get; private set; }

    private void OnEnable()
    {
        SecurityPuzzleManager.OnArtifactAcquiredGlobal +=
            ApplyArtifactBoost;
    }

    private void OnDisable()
    {
        SecurityPuzzleManager.OnArtifactAcquiredGlobal -=
            ApplyArtifactBoost;
    }

    private void ApplyArtifactBoost()
    {
        if (artifactBoostApplied)
            return;

        patrolSpeed += patrolSpeedBonus;
        chaseSpeed += chaseSpeedBonus;
        returnSpeed += returnSpeedBonus;

        artifactBoostApplied = true;

        Debug.Log(
            $"[{name}] Artifact Alert! " +
            $"Patrol: {patrolSpeed}, " +
            $"Chase: {chaseSpeed}, " +
            $"Return: {returnSpeed}"
        );
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void Start()
    {
        if (waypoints == null || waypoints.Length < 2)
        {
            Debug.LogError("Guard cần ít nhất 2 Waypoints!", this);
            enabled = false;
            return;
        }

        waypointPositions = new Vector2[waypoints.Length];

        for (int i = 0; i < waypoints.Length; i++)
        {
            if (waypoints[i] == null)
            {
                Debug.LogError("Có Waypoint chưa được gán!", this);
                enabled = false;
                return;
            }

            waypointPositions[i] = waypoints[i].position;
        }

        currentWaypointIndex = 0;
    }

    private void FixedUpdate()
    {
        if (IsSearching)
            return;

        if (IsReturning)
        {
            MoveToPatrolWaypoint();
            return;
        }

        if (IsChasing && chaseTarget != null)
        {
            MoveToPlayer();
            return;
        }

        MoveToWaypoint();
    }

    public void SetSearching(bool searching)
    {
        IsSearching = searching;
    }

    public void SetChasing(bool isChasing, Transform target)
    {
        if (IsReturning)
            return;

        IsChasing = isChasing;
        chaseTarget = isChasing ? target : null;
    }

    private void MoveToPlayer()
    {
        Vector2 currentPosition = rb.position;
        Vector2 targetPosition = chaseTarget.position;

        Vector2 newPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            chaseSpeed * Time.fixedDeltaTime
        );

        UpdateMoveDirection(newPosition - currentPosition);
        rb.MovePosition(newPosition);
    }

    public void OnReturnZoneReached()
    {
        if (!IsChasing || IsReturning)
            return;

        BeginReturnToNearestWaypoint();

        Debug.Log("Guard: Chạm ReturnZone, quay về khu vực tuần tra!");
    }

    public void BeginReturnToNearestWaypoint()
    {
        if (IsReturning)
            return;

        IsSearching = false;
        IsChasing = false;
        chaseTarget = null;
        IsReturning = true;

        FindNearestWaypoint();
    }

    private void FindNearestWaypoint()
    {
        float shortestDistance = float.MaxValue;

        for (int i = 0; i < waypointPositions.Length; i++)
        {
            float distance = Vector2.Distance(
                rb.position,
                waypointPositions[i]
            );

            if (distance < shortestDistance)
            {
                shortestDistance = distance;
                returnWaypointIndex = i;
            }
        }
    }

    private void MoveToPatrolWaypoint()
    {
        Vector2 currentPosition = rb.position;
        Vector2 targetPosition = waypointPositions[returnWaypointIndex];

        if (Vector2.Distance(currentPosition, targetPosition) <= arrivalDistance)
        {
            rb.MovePosition(targetPosition);

            IsReturning = false;
            currentWaypointIndex = returnWaypointIndex;

            Debug.Log("Guard: Đã về Waypoint, tiếp tục PATROL!");
            return;
        }

        Vector2 newPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            returnSpeed * Time.fixedDeltaTime
        );

        UpdateMoveDirection(newPosition - currentPosition);
        rb.MovePosition(newPosition);
    }

    private void MoveToWaypoint()
    {
        Vector2 targetPosition = waypointPositions[currentWaypointIndex];
        Vector2 currentPosition = rb.position;

        if (Vector2.Distance(currentPosition, targetPosition) <= arrivalDistance)
        {
            ChangeWaypoint();
            return;
        }

        Vector2 newPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            patrolSpeed * Time.fixedDeltaTime
        );

        UpdateMoveDirection(newPosition - currentPosition);
        rb.MovePosition(newPosition);
    }

    private void UpdateMoveDirection(Vector2 movement)
    {
        if (movement.sqrMagnitude > 0.0001f)
            MoveDirection = movement.normalized;
    }

    private void ChangeWaypoint()
    {
        currentWaypointIndex++;

        if (currentWaypointIndex >= waypointPositions.Length)
            currentWaypointIndex = 0;
    }


    public void CaptureSaveState(SaveableEntityData data)
    {
        data.hasGuardMovementState = true;

        data.guardCurrentWaypointIndex = currentWaypointIndex;
        data.guardReturnWaypointIndex = returnWaypointIndex;

        data.guardMoveDirectionX = MoveDirection.x;
        data.guardMoveDirectionY = MoveDirection.y;

        data.guardIsChasing = IsChasing;
        data.guardIsReturning = IsReturning;
        data.guardIsSearching = IsSearching;

        data.guardMovementArtifactBoostApplied =
            artifactBoostApplied;
    }

    public void RestoreSaveState(SaveableEntityData data)
    {
        if (data == null)
            return;

        // Bảo đảm Waypoint đã được khởi tạo trong Start().
        if (waypointPositions == null ||
            waypointPositions.Length == 0)
        {
            Debug.LogError(
                $"[{name}] Không thể Restore: Waypoint chưa khởi tạo!",
                this
            );

            return;
        }

        // Khôi phục Artifact Boost trước khi tiếp tục di chuyển.
        if (data.guardMovementArtifactBoostApplied)
        {
            ApplyArtifactBoost();
        }

        currentWaypointIndex = Mathf.Clamp(
            data.guardCurrentWaypointIndex,
            0,
            waypointPositions.Length - 1
        );

        returnWaypointIndex = Mathf.Clamp(
            data.guardReturnWaypointIndex,
            0,
            waypointPositions.Length - 1
        );

        MoveDirection = new Vector2(
            data.guardMoveDirectionX,
            data.guardMoveDirectionY
        );

        IsChasing = data.guardIsChasing;
        IsReturning = data.guardIsReturning;
        IsSearching = data.guardIsSearching;

        // Chưa gán chaseTarget tại đây.
        // GuardController sẽ gán lại Player nếu đang Chase.
        chaseTarget = null;
    }

}
