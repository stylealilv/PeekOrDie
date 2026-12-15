
using UnityEngine;

[RequireComponent(typeof(GuardMovement))]
public class GuardDetection : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform visionCone;
    [SerializeField] private Collider2D playerCollider;

    [Header("Detection Settings")]
    [SerializeField] private float detectionDistance = 1.2f;
    [SerializeField] private float detectionAngle = 60f;
    [SerializeField] private float detectionDelay = 0.35f;

    [Header("Boundary Tolerance")]
    [SerializeField] private float distanceTolerance = 0.02f;
    [SerializeField] private float angleTolerance = 1f;

    private float detectionTimer;

    public bool IsPlayerDetected { get; private set; }
    public bool IsPlayerInsideDetectionArea { get; private set; }
    public bool IsVisionBlocked { get; private set; }

    private void Start()
    {
        if (player == null || visionCone == null)
        {
            Debug.LogError(
                "GuardDetection: Chưa gán Player hoặc VisionCone!",
                this
            );

            enabled = false;
            return;
        }

        if (playerCollider == null)
            playerCollider = player.GetComponent<Collider2D>();

        if (playerCollider == null)
        {
            Debug.LogError(
                "GuardDetection: Player chưa có Collider2D!",
                this
            );

            enabled = false;
        }
    }

    private void Update()
    {
        CheckPlayerDetection();
    }

    private void CheckPlayerDetection()
    {
        IsPlayerInsideDetectionArea = IsInsideDetectionArea();

        if (!IsPlayerInsideDetectionArea)
        {
            ResetDetection();
            return;
        }

        IsVisionBlocked = CheckVisionObstacle();

        if (IsVisionBlocked)
        {
            detectionTimer = 0f;
            IsPlayerDetected = false;
            return;
        }

        if (IsPlayerDetected)
            return;

        detectionTimer += Time.deltaTime;

        if (detectionTimer >= detectionDelay)
        {
            IsPlayerDetected = true;
            Debug.Log("Guard: ĐÃ PHÁT HIỆN PLAYER!");
        }
    }

    private bool IsInsideDetectionArea()
    {
        Vector2 origin = visionCone.position;

        Vector2 closestPoint =
            playerCollider.ClosestPoint(origin);

        Vector2 direction =
            closestPoint - origin;

        float distance = direction.magnitude;

        if (distance > detectionDistance + distanceTolerance)
            return false;

        if (distance < 0.0001f)
            return true;

        float angle = Vector2.Angle(
            visionCone.up,
            direction.normalized
        );

        return angle <= detectionAngle / 2f + angleTolerance;
    }

    private bool CheckVisionObstacle()
    {
        Vector2 origin = visionCone.position;

        Vector2 target =
            playerCollider.ClosestPoint(origin);

        Vector2 direction = target - origin;

        float distance = direction.magnitude;

        if (distance < 0.0001f)
            return false;

        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin,
            direction.normalized,
            distance
        );

        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null)
                continue;

            Transform hitTransform = hit.collider.transform;

            // Bỏ qua collider của chính Guard và các object con.
            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
            {
                continue;
            }

            // Bỏ qua tất cả collider thuộc Player.
            if (hitTransform == player ||
                hitTransform.IsChildOf(player))
            {
                continue;
            }

            VisionObstacle obstacle =
                hit.collider.GetComponentInParent<VisionObstacle>();

            if (obstacle != null && obstacle.BlocksVision)
                return true;
        }

        return false;
    }

    private void ResetDetection()
    {
        detectionTimer = 0f;
        IsPlayerDetected = false;
        IsVisionBlocked = false;
    }

    private void OnDrawGizmosSelected()
    {
        Transform origin = visionCone != null
            ? visionCone
            : transform;

        Gizmos.color = Color.yellow;

        Gizmos.DrawWireSphere(
            origin.position,
            detectionDistance
        );
    }
}
