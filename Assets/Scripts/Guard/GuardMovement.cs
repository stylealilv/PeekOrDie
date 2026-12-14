
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class GuardMovement : MonoBehaviour
{
    [Header("Patrol Settings")]
    [SerializeField] private Transform[] waypoints;
    [SerializeField] private float patrolSpeed = 2f;
    [SerializeField] private float arrivalDistance = 0.1f;

    private Rigidbody2D rb;

    private Vector2[] waypointPositions;

    private int currentWaypointIndex = 0;
    private int direction = 1;

    // Cho phép script khác đọc hướng di chuyển.
    public Vector2 MoveDirection { get; private set; }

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

        // Lưu vị trí thế giới ban đầu của các Waypoint.
        for (int i = 0; i < waypoints.Length; i++)
        {
            waypointPositions[i] = waypoints[i].position;
        }

        currentWaypointIndex = 0;
        direction = 1;
    }

    private void FixedUpdate()
    {
        MoveToWaypoint();
    }

    private void MoveToWaypoint()
    {
        Vector2 targetPosition =
            waypointPositions[currentWaypointIndex];

        Vector2 currentPosition = rb.position;

        if (Vector2.Distance(currentPosition, targetPosition)
            <= arrivalDistance)
        {
            ChangeWaypoint();
            return;
        }

        Vector2 newPosition = Vector2.MoveTowards(
            currentPosition,
            targetPosition,
            patrolSpeed * Time.fixedDeltaTime
        );

        Vector2 movementDirection = newPosition - currentPosition;

        if (movementDirection.sqrMagnitude > 0.0001f)
        {
            MoveDirection = movementDirection.normalized;
        }

        rb.MovePosition(newPosition);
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
