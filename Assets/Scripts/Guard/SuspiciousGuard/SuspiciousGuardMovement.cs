
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class SuspiciousGuardMovement : MonoBehaviour
{
    [Header("Investigation Settings")]
    [SerializeField] private float investigateSpeed = 2f;
    [SerializeField] private float arrivalDistance = 0.1f;

    [Header("Search Settings")]
    [SerializeField] private float searchSpeed = 1.5f;
    [SerializeField] private float searchDistance = 0.75f;
    [SerializeField] private float searchDuration = 1.5f;

    [Header("Chase Settings")]
    [SerializeField] private float chaseSpeed = 2.8f;

    [Header("Return Settings")]
    [SerializeField] private float returnSpeed = 2.5f;

    [Header("Artifact Alert Speed Bonus")]
    [SerializeField] private float investigateSpeedBonus = 0.5f;
    [SerializeField] private float searchSpeedBonus = 0.5f;
    [SerializeField] private float chaseSpeedBonus = 1f;
    [SerializeField] private float returnSpeedBonus = 0.5f;

    private Rigidbody2D rb;

    private Vector2 initialPosition;
    private Vector2 investigationPosition;

    private Vector2 searchPointA;
    private Vector2 searchPointB;
    private Vector2 currentSearchTarget;

    private Transform chaseTarget;

    private float searchTimer;

    private bool movingToPointB;
    private bool hasInitialized;
    private bool artifactBoostApplied;

    public Vector2 MoveDirection { get; private set; } = Vector2.up;

    public bool IsInvestigating { get; private set; }
    public bool IsSearching { get; private set; }
    public bool IsChasing { get; private set; }
    public bool IsReturning { get; private set; }
    public bool IsLostSightSearching { get; private set; }

    public bool HasFinishedSearch { get; private set; }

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

        investigateSpeed += investigateSpeedBonus;
        searchSpeed += searchSpeedBonus;
        chaseSpeed += chaseSpeedBonus;
        returnSpeed += returnSpeedBonus;

        artifactBoostApplied = true;

        Debug.Log(
            $"[{name}] Artifact Alert! " +
            $"Investigate: {investigateSpeed}, " +
            $"Search: {searchSpeed}, " +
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
        initialPosition = rb.position;
        hasInitialized = true;

        Debug.Log($"[SuspiciousGuard] Initial Position: {initialPosition}");
    }

    private void FixedUpdate()
    {
        if (!hasInitialized || IsLostSightSearching)
            return;

        if (IsReturning)
        {
            MoveToInitialPosition();
            return;
        }

        if (IsChasing && chaseTarget != null)
        {
            MoveToPlayer();
            return;
        }

        if (IsInvestigating)
        {
            MoveToInvestigationPosition();
            return;
        }

        if (IsSearching)
        {
            SearchBetweenPoints();
        }
    }

    public void BeginLostSightSearch()
    {
        if (IsReturning)
            return;

        IsChasing = false;
        IsInvestigating = false;
        IsSearching = false;

        HasFinishedSearch = false;
        chaseTarget = null;

        IsLostSightSearching = true;
    }

    public void EndLostSightSearch()
    {
        IsLostSightSearching = false;
    }

    public void StartInvestigation(Vector2 noisePosition)
    {
        if (IsReturning)
            return;

        IsLostSightSearching = false;
        IsChasing = false;
        IsSearching = false;
        IsInvestigating = true;

        HasFinishedSearch = false;
        chaseTarget = null;

        investigationPosition = noisePosition;

        searchPointA = noisePosition + Vector2.left * searchDistance;
        searchPointB = noisePosition + Vector2.right * searchDistance;

        movingToPointB = false;

        Debug.Log(
            $"[SuspiciousGuard] INVESTIGATE | " +
            $"Guard: {rb.position} | Noise: {noisePosition}"
        );
    }

    private void MoveToInvestigationPosition()
    {
        float distance = Vector2.Distance(
            rb.position,
            investigationPosition
        );

        if (distance <= arrivalDistance)
        {
            rb.MovePosition(investigationPosition);

            IsInvestigating = false;
            IsSearching = true;

            searchTimer = 0f;
            currentSearchTarget = searchPointA;

            Debug.Log("[SuspiciousGuard] SEARCH");
            return;
        }

        MoveTowards(investigationPosition, investigateSpeed);
    }

    private void SearchBetweenPoints()
    {
        searchTimer += Time.fixedDeltaTime;

        if (searchTimer >= searchDuration)
        {
            IsSearching = false;
            HasFinishedSearch = true;

            Debug.Log("[SuspiciousGuard] SEARCH FINISHED");
            return;
        }

        float distance = Vector2.Distance(
            rb.position,
            currentSearchTarget
        );

        if (distance <= arrivalDistance)
        {
            movingToPointB = !movingToPointB;

            currentSearchTarget = movingToPointB
                ? searchPointB
                : searchPointA;
        }

        MoveTowards(currentSearchTarget, searchSpeed);
    }

    public void StartChasing(Transform target)
    {
        if (IsReturning || target == null)
            return;

        IsLostSightSearching = false;
        IsInvestigating = false;
        IsSearching = false;
        IsChasing = true;

        HasFinishedSearch = false;
        chaseTarget = target;

        Debug.Log(
            $"[SuspiciousGuard] CHASE Player: {target.position}"
        );
    }

    private void MoveToPlayer()
    {
        if (chaseTarget == null)
            return;

        Vector2 targetDirection =
            ((Vector2)chaseTarget.position - rb.position).normalized;

        Vector2 previousPosition = rb.position;

        MoveTowards(chaseTarget.position, chaseSpeed);

        Debug.Log(
            $"[CHASE DIRECTION] " +
            $"TargetDirection: {targetDirection} | " +
            $"CommandedDirection: {MoveDirection} | " +
            $"Guard: {previousPosition}"
        );
    }

    public void BeginReturnToOrigin()
    {
        if (IsReturning)
            return;

        IsLostSightSearching = false;
        IsInvestigating = false;
        IsSearching = false;
        IsChasing = false;

        HasFinishedSearch = false;
        chaseTarget = null;

        IsReturning = true;

        Debug.Log(
            $"[SuspiciousGuard] RETURN | " +
            $"Current: {rb.position} | Origin: {initialPosition}"
        );
    }

    private void MoveToInitialPosition()
    {
        float distance = Vector2.Distance(rb.position, initialPosition);

        if (distance <= arrivalDistance)
        {
            rb.MovePosition(initialPosition);
            IsReturning = false;

            Debug.Log("[SuspiciousGuard] Đã về vị trí ban đầu!");
            return;
        }

        MoveTowards(initialPosition, returnSpeed);
    }

    public void OnReturnZoneReached()
    {
        if (!IsChasing || IsReturning)
            return;

        BeginReturnToOrigin();
    }

    private void MoveTowards(Vector2 target, float speed)
    {
        Vector2 currentPosition = rb.position;

        Vector2 newPosition = Vector2.MoveTowards(
            currentPosition,
            target,
            speed * Time.fixedDeltaTime
        );

        UpdateMoveDirection(newPosition - currentPosition);
        rb.MovePosition(newPosition);
    }

    private void UpdateMoveDirection(Vector2 movement)
    {
        if (movement.sqrMagnitude > 0.0001f)
            MoveDirection = movement.normalized;
    }
}
