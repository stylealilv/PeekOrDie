
using UnityEngine;

public class SuspiciousGuardDetection : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform visionCone;
    [SerializeField] private Collider2D playerCollider;

    [Header("Detection Settings")]
    [SerializeField] private float detectionDistance = 3f;
    [SerializeField] private float detectionAngle = 50f;
    [SerializeField] private float detectionDelay = 0.35f;

    [Header("Boundary Tolerance")]
    [SerializeField] private float distanceTolerance = 0.02f;
    [SerializeField] private float angleTolerance = 1f;

    [Header("Artifact Alert Vision Bonus")]
    [SerializeField] private float detectionDistanceBonus = 1f;
    [SerializeField] private float detectionAngleBonus = 20f;

    private float detectionTimer;
    private bool artifactBoostApplied;

    private GuardVision guardVision;

    public bool IsPlayerDetected { get; private set; }
    public bool IsPlayerInsideDetectionArea { get; private set; }
    public bool IsVisionBlocked { get; private set; }

    public bool IsPlayerVisible =>
        IsPlayerInsideDetectionArea && !IsVisionBlocked;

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

        detectionDistance += detectionDistanceBonus;

        detectionAngle = Mathf.Clamp(
            detectionAngle + detectionAngleBonus,
            0f,
            360f
        );

        artifactBoostApplied = true;

        UpdateVisionVisual();

        Debug.Log(
            $"[{name}] Vision Boost! " +
            $"Distance: {detectionDistance}, " +
            $"Angle: {detectionAngle}"
        );
    }

    private void Start()
    {
        if (player == null || visionCone == null)
        {
            Debug.LogError(
                "SuspiciousGuardDetection: Chưa gán Player hoặc VisionCone!",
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
                "SuspiciousGuardDetection: Player chưa có Collider2D!",
                this
            );

            enabled = false;
            return;
        }

        guardVision = visionCone.GetComponent<GuardVision>();

        if (guardVision == null)
        {
            Debug.LogWarning(
                "SuspiciousGuardDetection: Không tìm thấy GuardVision trên VisionCone!",
                this
            );
        }
        else
        {
            UpdateVisionVisual();
        }
    }

    private void Update()
    {
        CheckPlayerDetection();
    }

    private void UpdateVisionVisual()
    {
        if (guardVision == null && visionCone != null)
        {
            guardVision = visionCone.GetComponent<GuardVision>();
        }

        if (guardVision == null)
            return;

        guardVision.UpdateVision(
            detectionDistance,
            detectionAngle
        );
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

            Debug.Log("SuspiciousGuard: ĐÃ PHÁT HIỆN PLAYER!");
        }
    }

    private bool IsInsideDetectionArea()
    {
        if (visionCone == null || playerCollider == null)
            return false;

        Vector2 origin = visionCone.position;
        Vector2 closestPoint = playerCollider.ClosestPoint(origin);
        Vector2 direction = closestPoint - origin;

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
        if (visionCone == null || playerCollider == null)
            return false;

        Vector2 origin = visionCone.position;
        Vector2 target = playerCollider.ClosestPoint(origin);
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

            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
                continue;

            if (hit.collider == playerCollider ||
                hitTransform == player ||
                hitTransform.IsChildOf(player))
                continue;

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

    // ==========================================
    // SAVE / RESTORE
    // ==========================================

    public void CaptureSaveState(SaveableEntityData data)
    {
        if (data == null)
            return;

        data.hasSuspiciousGuardDetectionState = true;

        data.suspiciousGuardDetectionTimer = detectionTimer;

        data.suspiciousGuardIsPlayerDetected =
            IsPlayerDetected;

        data.suspiciousGuardIsPlayerInsideDetectionArea =
            IsPlayerInsideDetectionArea;

        data.suspiciousGuardIsVisionBlocked =
            IsVisionBlocked;

        data.suspiciousGuardDetectionArtifactBoostApplied =
            artifactBoostApplied;
    }

    public void RestoreSaveState(SaveableEntityData data)
    {
        if (data == null || !data.hasSuspiciousGuardDetectionState)
            return;

        detectionTimer = data.suspiciousGuardDetectionTimer;

        IsPlayerDetected =
            data.suspiciousGuardIsPlayerDetected;

        IsPlayerInsideDetectionArea =
            data.suspiciousGuardIsPlayerInsideDetectionArea;

        IsVisionBlocked =
            data.suspiciousGuardIsVisionBlocked;

        // Khôi phục Artifact Bonus, tránh cộng hai lần.
        if (data.suspiciousGuardDetectionArtifactBoostApplied)
        {
            ApplyArtifactBoost();
        }

        // Đồng bộ lại hình ảnh vùng phát hiện.
        UpdateVisionVisual();
    }
}
