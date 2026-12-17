
using System.Collections.Generic;
using UnityEngine;

public class GuardGrid : MonoBehaviour
{
    [Header("Grid Settings")]
    [SerializeField] private Vector2 gridWorldSize = new Vector2(30f, 20f);
    [SerializeField] private float cellSize = 0.25f;

    [Header("Obstacle Settings")]
    [SerializeField] private LayerMask obstacleMask;
    [SerializeField] private float guardClearanceRadius = 0.25f;

    [Header("Debug")]
    [SerializeField] private bool showGrid = true;
    [SerializeField] private bool showOnlyBlockedCells = false;

    private GuardGridNode[,] nodes;

    private int gridSizeX;
    private int gridSizeY;

    public float CellSize => cellSize;
    public int GridSizeX => gridSizeX;
    public int GridSizeY => gridSizeY;

    private void Awake()
    {
        GenerateGrid();
    }

    public void GenerateGrid()
    {
        cellSize = Mathf.Max(0.05f, cellSize);

        gridSizeX = Mathf.Max(
            1,
            Mathf.CeilToInt(gridWorldSize.x / cellSize)
        );

        gridSizeY = Mathf.Max(
            1,
            Mathf.CeilToInt(gridWorldSize.y / cellSize)
        );

        nodes = new GuardGridNode[gridSizeX, gridSizeY];

        for (int x = 0; x < gridSizeX; x++)
        {
            for (int y = 0; y < gridSizeY; y++)
            {
                Vector2 worldPosition = GetWorldPosition(x, y);

                bool blocked = Physics2D.OverlapCircle(
                    worldPosition,
                    guardClearanceRadius,
                    obstacleMask
                ) != null;

                nodes[x, y] = new GuardGridNode(
                    x,
                    y,
                    worldPosition,
                    !blocked
                );
            }
        }

        Debug.Log(
            $"GuardGrid: Đã tạo Grid {gridSizeX} x {gridSizeY}.",
            this
        );
    }

    private Vector2 GetWorldPosition(int x, int y)
    {
        return (Vector2)transform.position +
               new Vector2(
                   x * cellSize + cellSize * 0.5f,
                   y * cellSize + cellSize * 0.5f
               );
    }

    public bool IsInsideGrid(Vector2 worldPosition)
    {
        Vector2 localPosition =
            worldPosition - (Vector2)transform.position;

        return localPosition.x >= 0f &&
               localPosition.y >= 0f &&
               localPosition.x < gridSizeX * cellSize &&
               localPosition.y < gridSizeY * cellSize;
    }

    public GuardGridNode GetNodeFromWorldPoint(Vector2 worldPosition)
    {
        if (nodes == null || !IsInsideGrid(worldPosition))
            return null;

        Vector2 localPosition =
            worldPosition - (Vector2)transform.position;

        int x = Mathf.FloorToInt(localPosition.x / cellSize);
        int y = Mathf.FloorToInt(localPosition.y / cellSize);

        return GetNode(x, y);
    }

    public GuardGridNode GetNode(int x, int y)
    {
        if (nodes == null)
            return null;

        if (x < 0 || x >= gridSizeX ||
            y < 0 || y >= gridSizeY)
        {
            return null;
        }

        return nodes[x, y];
    }

    public GuardGridNode GetNearestWalkableNode(
        Vector2 worldPosition,
        float maxSnapDistance)
    {
        if (nodes == null)
            return null;

        if (!IsInsideGrid(worldPosition))
            return null;

        GuardGridNode nearestNode = null;
        float shortestDistance = maxSnapDistance * maxSnapDistance;

        GuardGridNode centerNode =
            GetNodeFromWorldPoint(worldPosition);

        if (centerNode == null)
            return null;

        int searchRadius = Mathf.CeilToInt(
            maxSnapDistance / cellSize
        );

        for (int x = centerNode.GridX - searchRadius;
             x <= centerNode.GridX + searchRadius;
             x++)
        {
            for (int y = centerNode.GridY - searchRadius;
                 y <= centerNode.GridY + searchRadius;
                 y++)
            {
                GuardGridNode node = GetNode(x, y);

                if (node == null || !node.IsWalkable)
                    continue;

                float distance = (
                    node.WorldPosition - worldPosition
                ).sqrMagnitude;

                if (distance <= shortestDistance)
                {
                    shortestDistance = distance;
                    nearestNode = node;
                }
            }
        }

        return nearestNode;
    }

    public void GetNeighbours(
        GuardGridNode node,
        List<GuardGridNode> neighbours)
    {
        neighbours.Clear();

        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                if (x == 0 && y == 0)
                    continue;

                GuardGridNode neighbour = GetNode(
                    node.GridX + x,
                    node.GridY + y
                );

                if (neighbour == null || !neighbour.IsWalkable)
                    continue;

                // Không cho phép đi chéo xuyên qua góc tường.
                if (x != 0 && y != 0)
                {
                    GuardGridNode horizontal = GetNode(
                        node.GridX + x,
                        node.GridY
                    );

                    GuardGridNode vertical = GetNode(
                        node.GridX,
                        node.GridY + y
                    );

                    if (horizontal == null ||
                        vertical == null ||
                        !horizontal.IsWalkable ||
                        !vertical.IsWalkable)
                    {
                        continue;
                    }
                }

                neighbours.Add(neighbour);
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!showGrid)
            return;

        float safeCellSize = Mathf.Max(0.05f, cellSize);

        if (nodes == null)
        {
            Gizmos.color = Color.yellow;

            Gizmos.DrawWireCube(
                (Vector2)transform.position + gridWorldSize * 0.5f,
                gridWorldSize
            );

            return;
        }

        foreach (GuardGridNode node in nodes)
        {
            if (showOnlyBlockedCells && node.IsWalkable)
                continue;

            Gizmos.color = node.IsWalkable
                ? new Color(0f, 1f, 0f, 0.12f)
                : new Color(1f, 0f, 0f, 0.45f);

            Gizmos.DrawCube(
                node.WorldPosition,
                Vector3.one * (safeCellSize * 0.9f)
            );
        }
    }
}

public class GuardGridNode
{
    public int GridX { get; }
    public int GridY { get; }

    public Vector2 WorldPosition { get; }

    public bool IsWalkable { get; }

    public GuardGridNode(
        int gridX,
        int gridY,
        Vector2 worldPosition,
        bool isWalkable)
    {
        GridX = gridX;
        GridY = gridY;
        WorldPosition = worldPosition;
        IsWalkable = isWalkable;
    }
}
