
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

    private LineRenderer lineRenderer;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;

    private GuardMovement patrolMovement;
    private SuspiciousGuardMovement suspiciousMovement;

    private Mesh visionMesh;

    private Vector2 lastDirection = Vector2.up;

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

    private void CreateVisionMesh()
    {
        visionMesh = new Mesh();
        visionMesh.name = "GuardVisionMesh";

        meshFilter.mesh = visionMesh;

        int pointCount = segments + 2;

        Vector3[] vertices = new Vector3[pointCount];
        int[] triangles = new int[segments * 3];
        Color[] colors = new Color[pointCount];

        vertices[0] = Vector3.zero;

        for (int i = 0; i < pointCount; i++)
        {
            colors[i] = fillColor;
        }

        float halfAngle = visionAngle / 2f;

        for (int i = 0; i <= segments; i++)
        {
            float angle = -halfAngle +
                (visionAngle / segments) * i;

            float radian = angle * Mathf.Deg2Rad;

            vertices[i + 1] = new Vector3(
                Mathf.Sin(radian) * visionDistance,
                Mathf.Cos(radian) * visionDistance,
                0f
            );
        }

        for (int i = 0; i < segments; i++)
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

    private void Update()
    {
        UpdateVisionDirection();
    }

    private void UpdateVisionDirection()
    {
        Vector2 direction = Vector2.zero;

        if (patrolMovement != null)
        {
            direction = patrolMovement.MoveDirection;
        }
        else if (suspiciousMovement != null)
        {
            direction = suspiciousMovement.MoveDirection;
        }

        if (direction.sqrMagnitude > 0.0001f)
        {
            lastDirection = direction.normalized;
        }

        float angle = Mathf.Atan2(
            lastDirection.y,
            lastDirection.x
        ) * Mathf.Rad2Deg - 90f;

        transform.localRotation =
            Quaternion.Euler(0f, 0f, angle);
    }

    private void OnDestroy()
    {
        if (visionMesh != null)
        {
            Destroy(visionMesh);
        }
    }
}
