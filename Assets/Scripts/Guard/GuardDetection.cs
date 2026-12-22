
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

    [Header("Artifact Alert Vision Bonus")]
    [SerializeField] private float detectionDistanceBonus = 1f;
    [SerializeField] private float detectionAngleBonus = 20f;

    [Header("Lost Sight Search")]
    [SerializeField] private float sweepAngle = 30f;
    [SerializeField] private float sweepDuration = 0.35f;

    private float detectionTimer;
    private float sweepTimer;

    private Quaternion originalVisionRotation;

    private bool isSweeping;
    private bool artifactBoostApplied;

    private GuardVision guardVision;

    public bool IsPlayerDetected { get; private set; }

    public bool IsPlayerInsideDetectionArea { get; private set; }

    public bool IsVisionBlocked { get; private set; }

    public bool IsConfirmingPlayer { get; private set; }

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

        EndSearchSweep();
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

        // Cập nhật hình ảnh VisionCone ngay lập tức.
        UpdateVisionVisual();

        Debug.Log(
            $"[{name}] Artifact Vision Boost! " +
            $"Distance: {detectionDistance}, " +
            $"Angle: {detectionAngle}"
        );
    }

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
            return;
        }

        originalVisionRotation = visionCone.localRotation;

        // Lấy GuardVision trên GameObject VisionCone.
        guardVision = visionCone.GetComponent<GuardVision>();

        if (guardVision == null)
        {
            Debug.LogWarning(
                "GuardDetection: Không tìm thấy GuardVision trên VisionCone!",
                this
            );
        }
        else
        {
            // Đồng bộ kích thước ban đầu.
            UpdateVisionVisual();
        }
    }

    private void Update()
    {
        CheckPlayerDetection();

        if (isSweeping)
            UpdateSearchSweep();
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
            IsConfirmingPlayer = false;
            return;
        }

        if (IsPlayerDetected)
        {
            IsConfirmingPlayer = false;
            return;
        }

        IsConfirmingPlayer = true;

        detectionTimer += Time.deltaTime;

        if (detectionTimer >= detectionDelay)
        {
            IsPlayerDetected = true;
            IsConfirmingPlayer = false;
        }
    }

    public void BeginSearchSweep()
    {
        if (isSweeping || visionCone == null)
            return;

        isSweeping = true;
        sweepTimer = 0f;

        originalVisionRotation = visionCone.localRotation;
    }

    public void EndSearchSweep()
    {
        isSweeping = false;
        sweepTimer = 0f;

        if (visionCone != null)
        {
            visionCone.localRotation = originalVisionRotation;
        }
    }

    private void UpdateSearchSweep()
    {
        if (visionCone == null)
            return;

        sweepTimer += Time.deltaTime;

        float angle = Mathf.Sin(
            (sweepTimer / Mathf.Max(sweepDuration, 0.01f)) *
            Mathf.PI * 2f
        ) * sweepAngle;

        visionCone.localRotation =
            originalVisionRotation *
            Quaternion.Euler(0f, 0f, angle);
    }

    private bool IsInsideDetectionArea()
    {
        if (playerCollider == null || visionCone == null)
            return false;

        Vector2 origin = visionCone.position;

        Vector2 closestPoint =
            playerCollider.ClosestPoint(origin);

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

            // Bỏ qua Collider của chính Guard.
            if (hitTransform == transform ||
                hitTransform.IsChildOf(transform))
            {
                continue;
            }

            // Bỏ qua Player.
            if (hit.collider == playerCollider ||
                hitTransform == player ||
                hitTransform.IsChildOf(player))
            {
                continue;
            }

            // Chỉ vật cản có VisionObstacle và BlocksVision
            // mới chặn tầm nhìn.
            VisionObstacle obstacle =
                hit.collider.GetComponentInParent<VisionObstacle>();

            if (obstacle != null && obstacle.BlocksVision)
            {
                return true;
            }
        }

        return false;
    }

    private void ResetDetection()
    {
        detectionTimer = 0f;

        IsPlayerDetected = false;
        IsVisionBlocked = false;
        IsConfirmingPlayer = false;
    }


    public void CaptureSaveState(SaveableEntityData data)
    {
        data.hasGuardDetectionState = true;

        data.guardDetectionTimer = detectionTimer;

        data.guardIsPlayerDetected = IsPlayerDetected;
        data.guardIsPlayerInsideDetectionArea =
            IsPlayerInsideDetectionArea;

        data.guardIsVisionBlocked = IsVisionBlocked;
        data.guardIsConfirmingPlayer = IsConfirmingPlayer;

        data.guardDetectionIsSweeping = isSweeping;
        data.guardSweepTimer = sweepTimer;

        data.guardOriginalVisionRotationZ =
            originalVisionRotation.eulerAngles.z;

        data.guardDetectionArtifactBoostApplied =
            artifactBoostApplied;
    }

    public void RestoreSaveState(SaveableEntityData data)
    {
        if (data == null)
            return;

        // Khôi phục Vision Boost nếu trước đó đã lấy cổ vật.
        if (data.guardDetectionArtifactBoostApplied)
        {
            ApplyArtifactBoost();
        }

        detectionTimer = data.guardDetectionTimer;

        IsPlayerDetected = data.guardIsPlayerDetected;
        IsPlayerInsideDetectionArea =
            data.guardIsPlayerInsideDetectionArea;

        IsVisionBlocked = data.guardIsVisionBlocked;
        IsConfirmingPlayer = data.guardIsConfirmingPlayer;

        isSweeping = data.guardDetectionIsSweeping;
        sweepTimer = data.guardSweepTimer;

        originalVisionRotation = Quaternion.Euler(
            0f,
            0f,
            data.guardOriginalVisionRotationZ
        );

        if (visionCone != null)
        {
            visionCone.localRotation = originalVisionRotation;
        }
    }

}
