
using System.Collections.Generic;
using UnityEngine;

public class GuardPathfinder : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GuardGrid grid;

    [Header("Pathfinding Settings")]
    [SerializeField] private float maxSnapDistance = 0.75f;

    public GuardGrid Grid => grid;

    private void Awake()
    {
        if (grid == null)
            grid = FindObjectOfType<GuardGrid>();

        if (grid == null)
        {
            Debug.LogError(
                $"[{name}] GuardPathfinder: Không tìm thấy GuardGrid!",
                this
            );

            enabled = false;
        }
    }

    public bool FindPath(
        Vector2 startPosition,
        Vector2 targetPosition,
        out List<Vector2> path)
    {
        path = new List<Vector2>();

        if (!enabled || grid == null)
            return false;

        GuardGridNode startNode =
            grid.GetNearestWalkableNode(
                startPosition,
                maxSnapDistance
            );

        GuardGridNode targetNode =
            grid.GetNearestWalkableNode(
                targetPosition,
                maxSnapDistance
            );

        if (startNode == null || targetNode == null)
            return false;

        if (startNode == targetNode)
            return true;

        // Dữ liệu tìm kiếm riêng cho lần gọi này.
        // Nhiều Guard có thể tìm đường trên cùng Grid.
        List<GuardGridNode> openSet =
            new List<GuardGridNode>();

        HashSet<GuardGridNode> closedSet =
            new HashSet<GuardGridNode>();

        Dictionary<GuardGridNode, int> gCosts =
            new Dictionary<GuardGridNode, int>();

        Dictionary<GuardGridNode, int> hCosts =
            new Dictionary<GuardGridNode, int>();

        Dictionary<GuardGridNode, GuardGridNode> parents =
            new Dictionary<GuardGridNode, GuardGridNode>();

        List<GuardGridNode> neighbours =
            new List<GuardGridNode>();

        gCosts[startNode] = 0;
        hCosts[startNode] = GetDistance(startNode, targetNode);

        openSet.Add(startNode);

        while (openSet.Count > 0)
        {
            GuardGridNode currentNode = GetLowestCostNode(
                openSet,
                gCosts,
                hCosts
            );

            openSet.Remove(currentNode);
            closedSet.Add(currentNode);

            if (currentNode == targetNode)
            {
                path = RetracePath(
                    startNode,
                    targetNode,
                    parents
                );

                return true;
            }

            grid.GetNeighbours(currentNode, neighbours);

            foreach (GuardGridNode neighbour in neighbours)
            {
                if (closedSet.Contains(neighbour))
                    continue;

                int newCost = gCosts[currentNode] +
                              GetDistance(currentNode, neighbour);

                bool hasCost = gCosts.TryGetValue(
                    neighbour,
                    out int oldCost
                );

                if (hasCost && newCost >= oldCost)
                    continue;

                gCosts[neighbour] = newCost;
                hCosts[neighbour] = GetDistance(
                    neighbour,
                    targetNode
                );

                parents[neighbour] = currentNode;

                if (!openSet.Contains(neighbour))
                    openSet.Add(neighbour);
            }
        }

        return false;
    }

    private GuardGridNode GetLowestCostNode(
        List<GuardGridNode> openSet,
        Dictionary<GuardGridNode, int> gCosts,
        Dictionary<GuardGridNode, int> hCosts)
    {
        GuardGridNode bestNode = openSet[0];

        for (int i = 1; i < openSet.Count; i++)
        {
            GuardGridNode candidate = openSet[i];

            int candidateF =
                gCosts[candidate] + hCosts[candidate];

            int bestF =
                gCosts[bestNode] + hCosts[bestNode];

            if (candidateF < bestF ||
                (candidateF == bestF &&
                 hCosts[candidate] < hCosts[bestNode]))
            {
                bestNode = candidate;
            }
        }

        return bestNode;
    }

    private int GetDistance(
        GuardGridNode nodeA,
        GuardGridNode nodeB)
    {
        int distanceX = Mathf.Abs(
            nodeA.GridX - nodeB.GridX
        );

        int distanceY = Mathf.Abs(
            nodeA.GridY - nodeB.GridY
        );

        int diagonal = Mathf.Min(distanceX, distanceY);
        int straight = Mathf.Abs(distanceX - distanceY);

        return diagonal * 14 + straight * 10;
    }

    private List<Vector2> RetracePath(
        GuardGridNode startNode,
        GuardGridNode endNode,
        Dictionary<GuardGridNode, GuardGridNode> parents)
    {
        List<Vector2> result = new List<Vector2>();

        GuardGridNode currentNode = endNode;

        while (currentNode != startNode)
        {
            result.Add(currentNode.WorldPosition);

            if (!parents.TryGetValue(
                currentNode,
                out GuardGridNode parent))
            {
                result.Clear();
                return result;
            }

            currentNode = parent;
        }

        result.Reverse();

        return result;
    }

    public float GetPathLength(List<Vector2> path)
    {
        if (path == null || path.Count == 0)
            return 0f;

        float totalDistance = 0f;
        Vector2 previousPosition = transform.position;

        foreach (Vector2 point in path)
        {
            totalDistance += Vector2.Distance(
                previousPosition,
                point
            );

            previousPosition = point;
        }

        return totalDistance;
    }
}
