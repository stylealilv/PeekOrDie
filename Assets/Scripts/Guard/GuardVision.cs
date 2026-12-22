
using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class GuardVision : MonoBehaviour
{
    [Header("Vision Settings")]
    [SerializeField] private float visionDistance = 3f;
    [SerializeField] private float visionAngle = 50f;
    [SerializeField] private int segments = 24;

    [Header("Visual Settings")]
    [SerializeField] private float lineWidth = 0.02f;

    [SerializeField]
    private Color visionColor =
        new Color(1f, 0.9f, 0.3f, 1f);

    [SerializeField]
    private Color fillColor =
        new Color(1f, 0.9f, 0.3f, 0.25f);

    [Header("Lost Sight Search")]
    [SerializeField] private float sweepAngle = 30f;
    [SerializeField] private float sweepDuration = 0.35f;

    private LineRenderer lineRenderer;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private GuardMovement patrolMovement;
    private SuspiciousGuardMovement suspiciousMovement;

    private Mesh visionMesh;

    private Vector2 lastDirection = Vector2.up;
    private Vector2 lostSightBaseDirection = Vector2.up;

    private bool isLostSightSweeping;
    private float sweepTimer;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        patrolMovement =
            GetComponentInParent<GuardMovement>();

        suspiciousMovement =
            GetComponentInParent<SuspiciousGuardMovement>();

        SetupLineRenderer();
        SetupMeshRenderer();

        CreateVisionMesh();
    }

    private void SetupLineRenderer()
    {
        lineRenderer.useWorldSpace = false;
        lineRenderer.loop = false;

        lineRenderer.startColor = visionColor;
        lineRenderer.endColor = visionColor;

        lineRenderer.startWidth = lineWidth;
        lineRenderer.endWidth = lineWidth;

        lineRenderer.sortingOrder = 2;
    }

    private void SetupMeshRenderer()
    {
        meshRenderer.sortingOrder = 1;
    }

    // ==========================================
    // CREATE VISION MESH
    // ==========================================

    private void CreateVisionMesh()
    {
        if (visionMesh != null)
        {
            if (meshFilter != null &&
                meshFilter.sharedMesh == visionMesh)
            {
                meshFilter.sharedMesh = null;
            }

            Destroy(visionMesh);
            visionMesh = null;
        }

        visionMesh = new Mesh();
        visionMesh.name = "GuardVisionMesh";

        meshFilter.sharedMesh = visionMesh;

        int safeSegments = Mathf.Max(segments, 1);
        int pointCount = safeSegments + 2;

        Vector3[] vertices = new Vector3[pointCount];
        int[] triangles = new int[safeSegments * 3];
        Color[] colors = new Color[pointCount];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < pointCount; i++)
        {
            colors[i] = fillColor;
        }

        float halfAngle = visionAngle / 2f;

        for (int i = 0; i <= safeSegments; i++)
        {
            float angle = -halfAngle +
                (visionAngle / safeSegments) * i;

            float radian = angle * Mathf.Deg2Rad;

            vertices[i + 1] = new Vector3(
                Mathf.Sin(radian) * visionDistance,
                Mathf.Cos(radian) * visionDistance,
                0f
            );
        }

        for (int i = 0; i < safeSegments; i++)
        {
            int triangleIndex = i * 3;

            triangles[triangleIndex] = 0;
            triangles[triangleIndex + 1] = i + 2;
            triangles[triangleIndex + 2] = i + 1;
        }

        visionMesh.vertices = vertices;
        visionMesh.triangles = triangles;
        visionMesh.colors = colors;

        visionMesh.RecalculateBounds();
        visionMesh.RecalculateNormals();
    }

    // ==========================================
    // UPDATE VISION SETTINGS
    // ==========================================

    public void UpdateVision(float newDistance, float newAngle)
    {
        visionDistance = Mathf.Max(0f, newDistance);

        visionAngle = Mathf.Clamp(
            newAngle,
            0f,
            360f
        );

        CreateVisionMesh();

        Debug.Log(
            $"[{name}] Vision Updated! " +
            $"Distance: {visionDistance}, " +
            $"Angle: {visionAngle}"
        );
    }

    // ==========================================
    // UPDATE
    // ==========================================

    private void Update()
    {
        if (isLostSightSweeping)
        {
            UpdateLostSightSweep();
        }
        else
        {
            UpdateVisionDirection();
        }
    }

    private void UpdateVisionDirection()
    {
        Vector2 direction = GetMovementDirection();

        if (direction.sqrMagnitude > 0.0001f)
        {
            lastDirection = direction.normalized;
        }

        ApplyVisionDirection(lastDirection, 0f);
    }

    private Vector2 GetMovementDirection()
    {
        if (suspiciousMovement != null)
        {
            return suspiciousMovement.MoveDirection;
        }

        if (patrolMovement != null)
        {
            return patrolMovement.MoveDirection;
        }

        return lastDirection;
    }

    // ==========================================
    // LOST SIGHT SWEEP
    // ==========================================

    public void BeginLostSightSweep()
    {
        if (suspiciousMovement == null ||
            isLostSightSweeping)
        {
            return;
        }

        Vector2 movementDirection = GetMovementDirection();

        if (movementDirection.sqrMagnitude > 0.0001f)
        {
            lostSightBaseDirection =
                movementDirection.normalized;
        }
        else
        {
            lostSightBaseDirection = lastDirection;
        }

        isLostSightSweeping = true;
        sweepTimer = 0f;

        ApplyVisionDirection(lostSightBaseDirection, 0f);
    }

    public void EndLostSightSweep()
    {
        isLostSightSweeping = false;
        sweepTimer = 0f;

        ApplyVisionDirection(GetMovementDirection(), 0f);
    }

    private void UpdateLostSightSweep()
    {
        sweepTimer += Time.deltaTime;

        float duration = Mathf.Max(sweepDuration, 0.01f);

        float angle = Mathf.Sin(
            (sweepTimer / duration) * Mathf.PI * 2f
        ) * sweepAngle;

        ApplyVisionDirection(
            lostSightBaseDirection,
            angle
        );
    }

    // ==========================================
    // APPLY VISION DIRECTION
    // ==========================================

    private void ApplyVisionDirection(
        Vector2 baseDirection,
        float offsetAngle
    )
    {
        if (baseDirection.sqrMagnitude < 0.0001f)
            return;

        float baseAngle = Mathf.Atan2(
            baseDirection.y,
            baseDirection.x
        ) * Mathf.Rad2Deg - 90f;

        transform.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                baseAngle + offsetAngle
            );
    }

    // ==========================================
    // SAVE / RESTORE
    // ==========================================

    public void CaptureSaveState(SaveableEntityData data)
    {
        if (data == null)
            return;

        data.hasSuspiciousGuardVisionState = true;

        data.suspiciousGuardVisionLastDirectionX =
            lastDirection.x;

        data.suspiciousGuardVisionLastDirectionY =
            lastDirection.y;

        data.suspiciousGuardVisionLostSightBaseDirectionX =
            lostSightBaseDirection.x;

        data.suspiciousGuardVisionLostSightBaseDirectionY =
            lostSightBaseDirection.y;

        data.suspiciousGuardVisionIsLostSightSweeping =
            isLostSightSweeping;

        data.suspiciousGuardVisionSweepTimer =
            sweepTimer;
    }

    public void RestoreSaveState(SaveableEntityData data)
    {
        if (data == null ||
            !data.hasSuspiciousGuardVisionState)
        {
            return;
        }

        lastDirection = new Vector2(
            data.suspiciousGuardVisionLastDirectionX,
            data.suspiciousGuardVisionLastDirectionY
        );

        lostSightBaseDirection = new Vector2(
            data.suspiciousGuardVisionLostSightBaseDirectionX,
            data.suspiciousGuardVisionLostSightBaseDirectionY
        );

        if (lastDirection.sqrMagnitude > 0.0001f)
            lastDirection.Normalize();
        else
            lastDirection = Vector2.up;

        if (lostSightBaseDirection.sqrMagnitude > 0.0001f)
            lostSightBaseDirection.Normalize();
        else
            lostSightBaseDirection = lastDirection;

        isLostSightSweeping =
            data.suspiciousGuardVisionIsLostSightSweeping;

        sweepTimer = Mathf.Max(
            0f,
            data.suspiciousGuardVisionSweepTimer
        );

        // Khôi phục hướng nhìn đúng với thời điểm Save.
        if (isLostSightSweeping)
        {
            float duration = Mathf.Max(sweepDuration, 0.01f);

            float angle = Mathf.Sin(
                (sweepTimer / duration) * Mathf.PI * 2f
            ) * sweepAngle;

            ApplyVisionDirection(
                lostSightBaseDirection,
                angle
            );
        }
        else
        {
            ApplyVisionDirection(lastDirection, 0f);
        }
    }

    private void OnDestroy()
    {
        if (visionMesh != null)
        {
            Destroy(visionMesh);
        }
    }
}
