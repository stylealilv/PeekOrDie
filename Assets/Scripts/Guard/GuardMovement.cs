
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

    private Rigidbody2D rb;
    private Vector2[] waypointPositions;

    private int currentWaypointIndex = 0;
    private int returnWaypointIndex = 0;
    private int direction = 1;

    private Transform chaseTarget;

    public Vector2 MoveDirection { get; private set; }
    public bool IsChasing { get; private set; }
    public bool IsReturning { get; private set; }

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
        direction = 1;
    }

    private void FixedUpdate()
    {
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

    // Được gọi khi Guard chạm ReturnZone.
    public void OnReturnZoneReached()
    {
        if (!IsChasing || IsReturning)
            return;

        IsChasing = false;
        IsReturning = true;
        chaseTarget = null;

        FindNearestWaypoint();

        Debug.Log("Guard: Chạm ReturnZone, quay về khu vực tuần tra!");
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

        float distance = Vector2.Distance(
            currentPosition,
            targetPosition
        );

        if (distance <= arrivalDistance)
        {
            rb.MovePosition(targetPosition);

            IsReturning = false;
            currentWaypointIndex = returnWaypointIndex;

            // Nếu đang ở đầu hoặc cuối tuyến tuần tra,
            // điều chỉnh hướng để không đi ra ngoài tuyến.
            if (currentWaypointIndex == 0)
                direction = 1;
            else if (currentWaypointIndex == waypointPositions.Length - 1)
                direction = -1;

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
        {
            MoveDirection = movement.normalized;
        }
    }

    private void ChangeWaypoint()
    {
        currentWaypointIndex += direction;

        if (currentWaypointIndex >= waypointPositions.Length - 1)
        {
            currentWaypointIndex = waypointPositions.Length - 1;
            direction = -1;
        }
        else if (currentWaypointIndex <= 0)
        {
            currentWaypointIndex = 0;
            direction = 1;
        }
    }
}
