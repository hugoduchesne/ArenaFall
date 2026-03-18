using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshSurface))]
public class GridNavSurface : MonoBehaviour
{
    [Header("Grid")]
    [SerializeField] private Vector2 gridWorldSize = new Vector2(20f, 20f);
    [SerializeField] private float cellSize = 1f;
    [SerializeField] private float navMeshSampleRadius = 0.75f;
    [SerializeField] private bool allowDiagonals = true;
    [SerializeField] private bool rebuildOnAwake = true;

    [Header("Connection Check")]
    [SerializeField] private float edgeSampleStep = 0.35f;
    [SerializeField] private float edgeSampleRadius = 0.6f;

    [Header("Debug")]
    [SerializeField] private bool drawGrid = true;
    [SerializeField] private bool drawConnections = false;
    [SerializeField] private float gizmoNodeRadius = 0.08f;

    private readonly Dictionary<int, GridNavNode> _nodes = new Dictionary<int, GridNavNode>();
    private readonly Dictionary<int, List<int>> _adjacency = new Dictionary<int, List<int>>();
    private readonly Dictionary<Vector2Int, int> _coordToNodeId = new Dictionary<Vector2Int, int>();

    public bool IsBuilt => _nodes.Count > 0;

    public void BuildGraph()
    {
        _nodes.Clear();
        _adjacency.Clear();
        _coordToNodeId.Clear();

        int width = Mathf.Max(1, Mathf.RoundToInt(gridWorldSize.x / cellSize));
        int height = Mathf.Max(1, Mathf.RoundToInt(gridWorldSize.y / cellSize));

        Vector3 origin = transform.position - new Vector3(gridWorldSize.x * 0.5f, 0f, gridWorldSize.y * 0.5f);

        int nextId = 0;

        for (int x = 0; x <= width; x++)
        {
            for (int y = 0; y <= height; y++)
            {
                Vector3 world = origin + new Vector3(x * cellSize, 0f, y * cellSize);

                if (NavMesh.SamplePosition(world, out NavMeshHit hit, navMeshSampleRadius, NavMesh.AllAreas))
                {
                    if (Vector3.Distance(hit.position, world) <= navMeshSampleRadius)
                    {
                        Vector2Int coord = new Vector2Int(x, y);
                        GridNavNode node = new GridNavNode(nextId, hit.position, coord);

                        _nodes[nextId] = node;
                        _adjacency[nextId] = new List<int>();
                        _coordToNodeId[coord] = nextId;

                        nextId++;
                    }
                }
            }
        }

        Vector2Int[] directions4 =
        {
            new Vector2Int( 1,  0),
            new Vector2Int(-1,  0),
            new Vector2Int( 0,  1),
            new Vector2Int( 0, -1),
        };

        Vector2Int[] diagonals =
        {
            new Vector2Int( 1,  1),
            new Vector2Int( 1, -1),
            new Vector2Int(-1,  1),
            new Vector2Int(-1, -1),
        };

        foreach (var kvp in _coordToNodeId)
        {
            Vector2Int coord = kvp.Key;
            int nodeId = kvp.Value;

            TryConnectNeighbors(coord, nodeId, directions4);

            if (allowDiagonals)
                TryConnectNeighbors(coord, nodeId, diagonals);
        }

        int totalLinks = 0;
        foreach (var kvp in _adjacency)
            totalLinks += kvp.Value.Count;

        Debug.Log($"GridNavSurface: nodes built = {_nodes.Count}");
        Debug.Log($"GridNavSurface: adjacency links total = {totalLinks}");
    }

    private void TryConnectNeighbors(Vector2Int coord, int nodeId, Vector2Int[] dirs)
    {
        for (int i = 0; i < dirs.Length; i++)
        {
            Vector2Int neighborCoord = coord + dirs[i];

            if (!_coordToNodeId.TryGetValue(neighborCoord, out int neighborId))
                continue;

            if (_adjacency[nodeId].Contains(neighborId))
                continue;

            Vector3 a = _nodes[nodeId].WorldPosition;
            Vector3 b = _nodes[neighborId].WorldPosition;

            if (CanMoveOnNavMesh(a, b))
            {
                _adjacency[nodeId].Add(neighborId);
                _adjacency[neighborId].Add(nodeId);
            }
        }
    }

    public List<Vector3> FindPath(Vector3 startWorldPos, Vector3 targetWorldPos)
    {
        if (!IsBuilt)
            BuildGraph();

        if (_nodes.Count == 0)
            return null;

        if (!TrySamplePoint(startWorldPos, out NavMeshHit startHit))
            return null;

        if (!TrySamplePoint(targetWorldPos, out NavMeshHit targetHit))
            return null;

        int startNode = FindClosestReachableNode(startHit.position);
        int goalNode = FindClosestReachableNode(targetHit.position);

        if (startNode < 0 || goalNode < 0)
            return null;

        List<int> nodePath = GridAStarPathfinder.FindPath(_nodes, _adjacency, startNode, goalNode);
        if (nodePath == null || nodePath.Count == 0)
            return null;

        List<Vector3> worldPath = new List<Vector3> { startHit.position };

        for (int i = 0; i < nodePath.Count; i++)
            worldPath.Add(_nodes[nodePath[i]].WorldPosition);

        worldPath.Add(targetHit.position);

        RemoveNearDuplicatePoints(worldPath);
        return worldPath;
    }

    private bool TrySamplePoint(Vector3 worldPos, out NavMeshHit hit)
    {
        float[] radii = { navMeshSampleRadius, navMeshSampleRadius * 2f, navMeshSampleRadius * 4f };

        for (int i = 0; i < radii.Length; i++)
        {
            if (NavMesh.SamplePosition(worldPos, out hit, radii[i], NavMesh.AllAreas))
                return true;
        }

        hit = default;
        return false;
    }

    private int FindClosestReachableNode(Vector3 position)
    {
        int bestNodeId = -1;
        float bestDist = float.PositiveInfinity;

        foreach (var kvp in _nodes)
        {
            float dist = Vector3.SqrMagnitude(kvp.Value.WorldPosition - position);

            if (dist < bestDist && CanMoveOnNavMesh(position, kvp.Value.WorldPosition))
            {
                bestDist = dist;
                bestNodeId = kvp.Key;
            }
        }

        return bestNodeId;
    }

    private bool CanMoveOnNavMesh(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float distance = dir.magnitude;

        if (distance < 0.01f)
            return true;

        int steps = Mathf.Max(2, Mathf.CeilToInt(distance / edgeSampleStep));

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 sample = Vector3.Lerp(from, to, t);

            if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, edgeSampleRadius, NavMesh.AllAreas))
                return false;

            if (Vector3.Distance(hit.position, sample) > edgeSampleRadius + 0.35f)
                return false;
        }

        return true;
    }

    private void RemoveNearDuplicatePoints(List<Vector3> path)
    {
        if (path == null || path.Count < 2)
            return;

        for (int i = path.Count - 2; i >= 0; i--)
        {
            if (Vector3.Distance(path[i], path[i + 1]) < 0.15f)
                path.RemoveAt(i + 1);
        }
    }

    private void Awake()
    {
        if (rebuildOnAwake)
            BuildGraph();
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGrid || _nodes.Count == 0)
            return;

        Gizmos.color = Color.green;

        foreach (var kvp in _nodes)
            Gizmos.DrawSphere(kvp.Value.WorldPosition, gizmoNodeRadius);

        if (!drawConnections)
            return;

        Gizmos.color = Color.cyan;
        foreach (var kvp in _adjacency)
        {
            Vector3 from = _nodes[kvp.Key].WorldPosition;
            for (int i = 0; i < kvp.Value.Count; i++)
            {
                int neighbor = kvp.Value[i];
                if (neighbor > kvp.Key)
                    Gizmos.DrawLine(from, _nodes[neighbor].WorldPosition);
            }
        }
    }
    
    
    public bool TryGetClosestPointOnNavMesh(Vector3 worldPos, out Vector3 navPoint)
    {
        if (TrySamplePoint(worldPos, out NavMeshHit hit))
        {
            navPoint = hit.position;
            return true;
        }

        navPoint = default;
        return false;
    }
}