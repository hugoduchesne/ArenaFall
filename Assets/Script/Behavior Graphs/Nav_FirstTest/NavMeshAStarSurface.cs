using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshSurface))]
public class NavMeshAStarSurface : MonoBehaviour
{
    [SerializeField] private bool rebuildGraphOnAwake = true;
    [SerializeField] private float sampleDistance = 5f;

    [Header("Debug")]
    [SerializeField] private bool drawGraph = true;
    [SerializeField] private float nodeGizmoRadius = 0.12f;

    [Header("Edge Matching")]
    [SerializeField] private float edgeQuantization = 0.01f;
    [SerializeField] private bool addProximityLinks = true;
    [SerializeField] private float proximityLinkDistance = 6f;
    [SerializeField] private int maxProximityLinksPerNode = 15;

    private readonly List<NavMeshGraphNode> _nodes = new List<NavMeshGraphNode>();
    private readonly Dictionary<int, List<int>> _adjacency = new Dictionary<int, List<int>>();
    private Vector3[] _triVertices;

    public bool IsBuilt => _nodes.Count > 0;

    private void Awake()
    {
        if (rebuildGraphOnAwake)
            BuildGraph();
    }

    public void BuildGraph()
    {
        _nodes.Clear();
        _adjacency.Clear();

        NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
        _triVertices = triangulation.vertices;
        Debug.Log($"Triangles indices: {triangulation.indices.Length}, vertices: {triangulation.vertices.Length}");

        if (triangulation.vertices == null || triangulation.vertices.Length == 0)
        {
            Debug.LogWarning("NavMeshAStarSurface: aucun NavMesh triangulé trouvé.");
            return;
        }

        Dictionary<EdgeKey, int> edgeToNode = new Dictionary<EdgeKey, int>();
        int nodeId = 0;

        for (int i = 0; i < triangulation.indices.Length; i += 3)
        {
            int ia = triangulation.indices[i];
            int ib = triangulation.indices[i + 1];
            int ic = triangulation.indices[i + 2];

            Vector3 a = triangulation.vertices[ia];
            Vector3 b = triangulation.vertices[ib];
            Vector3 c = triangulation.vertices[ic];

            Vector3 centroid = (a + b + c) / 3f;

            NavMeshGraphNode node = new NavMeshGraphNode(nodeId, centroid, ia, ib, ic);
            _nodes.Add(node);
            _adjacency[nodeId] = new List<int>();

            RegisterEdge(edgeToNode, new EdgeKey(a, b, edgeQuantization), nodeId);
            RegisterEdge(edgeToNode, new EdgeKey(b, c, edgeQuantization), nodeId);
            RegisterEdge(edgeToNode, new EdgeKey(c, a, edgeQuantization), nodeId);

            nodeId++;
        }

        int adjacencyLinks = 0;
        foreach (var pair in _adjacency)
            adjacencyLinks += pair.Value.Count;
        
        if (addProximityLinks)
        {
            BuildProximityLinks();
        }

        Debug.Log($"Graph nodes built: {_nodes.Count}");
        Debug.Log($"Adjacency links total: {adjacencyLinks}");
    }

    public List<Vector3> FindPath(Vector3 startWorldPos, Vector3 targetWorldPos)
    {
        if (!IsBuilt)
            BuildGraph();

        if (_nodes.Count == 0)
            return null;

        if (!TrySamplePoint(startWorldPos, out NavMeshHit startHit))
        {
            Debug.LogWarning("Start position not found on NavMesh");
            return null;
        }

        if (!TrySamplePoint(targetWorldPos, out NavMeshHit targetHit))
        {
            Debug.LogWarning("Target position not found on NavMesh");
            return null;
        }

        int startNode = FindBestNodeForPoint(startHit.position);
        int goalNode = FindBestNodeForPoint(targetHit.position);

        if (!AreNodesConnected(startNode, goalNode))
        {
            Debug.Log($"Start sampled: {startHit.position}");
            Debug.Log($"Target sampled: {targetHit.position}");
            Debug.Log($"Start node: {startNode}, Goal node: {goalNode}");

            if (_adjacency.TryGetValue(startNode, out List<int> startNeighbors))
                Debug.Log($"Start neighbors: {startNeighbors.Count}");

            if (_adjacency.TryGetValue(goalNode, out List<int> goalNeighbors))
                Debug.Log($"Goal neighbors: {goalNeighbors.Count}");

            Debug.Log($"Connected? {AreNodesConnected(startNode, goalNode)}");
        }


        if (startNode < 0 || goalNode < 0)
        {
            return null;
        }

        List<int> nodePath = NavMeshAStarPathfinder.FindPath(_nodes, _adjacency, startNode, goalNode);
        if (nodePath == null || nodePath.Count == 0)
            return null;

        List<Vector3> worldPath = new List<Vector3>();
        worldPath.Add(startHit.position);

        for (int i = 0; i < nodePath.Count; i++)
        {
            Vector3 p = _nodes[nodePath[i]].Position;

            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 1.5f, NavMesh.AllAreas))
                p = hit.position;

            worldPath.Add(p);
        }

        worldPath.Add(targetHit.position);

        RemoveNearDuplicatePoints(worldPath);

        return worldPath;
    }
    
    
    private void BuildProximityLinks()
    {
        for (int i = 0; i < _nodes.Count; i++)
        {
            List<(int nodeId, float dist)> candidates = new List<(int, float)>();

            for (int j = 0; j < _nodes.Count; j++)
            {
                if (i == j)
                    continue;

                if (_adjacency.TryGetValue(i, out List<int> neighbors) && neighbors.Contains(j))
                    continue;

                float dist = Vector3.Distance(_nodes[i].Position, _nodes[j].Position);
                if (dist <= proximityLinkDistance)
                {
                    candidates.Add((j, dist));
                }
            }

            candidates.Sort((a, b) => a.dist.CompareTo(b.dist));

            int added = 0;
            for (int k = 0; k < candidates.Count && added < maxProximityLinksPerNode; k++)
            {
                int otherId = candidates[k].nodeId;

                if (CanMoveOnNavMesh(_nodes[i].Position, _nodes[otherId].Position))
                {
                    AddNeighbor(i, otherId);
                    AddNeighbor(otherId, i);
                    added++;
                }
            }
        }
    }
    
    private bool CanMoveOnNavMesh(Vector3 from, Vector3 to)
    {
        Vector3 dir = to - from;
        float distance = dir.magnitude;

        if (distance < 0.01f)
            return true;

        int steps = Mathf.Max(2, Mathf.CeilToInt(distance / 0.5f));

        for (int i = 1; i <= steps; i++)
        {
            float t = i / (float)steps;
            Vector3 sample = Vector3.Lerp(from, to, t);

            if (!NavMesh.SamplePosition(sample, out NavMeshHit hit, 0.75f, NavMesh.AllAreas))
                return false;

            if (Vector3.Distance(hit.position, sample) > 1.0f)
                return false;
        }

        return true;
    }
    
    private bool TrySamplePoint(Vector3 worldPos, out NavMeshHit hit)
    {
        // On essaie avec plusieurs rayons croissants
        float[] radii = { sampleDistance, sampleDistance * 2f, sampleDistance * 4f };

        for (int i = 0; i < radii.Length; i++)
        {
            if (NavMesh.SamplePosition(worldPos, out hit, radii[i], NavMesh.AllAreas))
                return true;
        }

        hit = default;
        return false;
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
    
    private bool PointInTriangleXZ(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector2 p2 = new Vector2(p.x, p.z);
        Vector2 a2 = new Vector2(a.x, a.z);
        Vector2 b2 = new Vector2(b.x, b.z);
        Vector2 c2 = new Vector2(c.x, c.z);

        float d1 = Sign(p2, a2, b2);
        float d2 = Sign(p2, b2, c2);
        float d3 = Sign(p2, c2, a2);

        bool hasNeg = (d1 < 0f) || (d2 < 0f) || (d3 < 0f);
        bool hasPos = (d1 > 0f) || (d2 > 0f) || (d3 > 0f);

        return !(hasNeg && hasPos);
    }

    private float Sign(Vector2 p1, Vector2 p2, Vector2 p3)
    {
        return (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);
    }

    private void RegisterEdge(Dictionary<EdgeKey, int> edgeToNode, EdgeKey edge, int currentNodeId)
    {
        if (edgeToNode.TryGetValue(edge, out int otherNodeId))
        {
            AddNeighbor(currentNodeId, otherNodeId);
            AddNeighbor(otherNodeId, currentNodeId);
        }
        else
        {
            edgeToNode[edge] = currentNodeId;
        }
    }

    private void AddNeighbor(int from, int to)
    {
        if (!_adjacency.TryGetValue(from, out List<int> neighbors))
        {
            neighbors = new List<int>();
            _adjacency[from] = neighbors;
        }

        if (!neighbors.Contains(to))
            neighbors.Add(to);
    }

    private int FindBestNodeForPoint(Vector3 position)
    {
        // 1) Essayer de trouver le triangle qui contient le point
        for (int i = 0; i < _nodes.Count; i++)
        {
            Vector3 a = _triVertices[_nodes[i].VertexA];
            Vector3 b = _triVertices[_nodes[i].VertexB];
            Vector3 c = _triVertices[_nodes[i].VertexC];

            if (PointInTriangleXZ(position, a, b, c))
                return _nodes[i].Id;
        }

        // 2) Fallback : noeud le plus proche ET localement atteignable
        int bestNodeId = -1;
        float bestDist = float.PositiveInfinity;

        for (int i = 0; i < _nodes.Count; i++)
        {
            float d = Vector3.SqrMagnitude(_nodes[i].Position - position);

            if (d < bestDist && CanMoveOnNavMesh(position, _nodes[i].Position))
            {
                bestDist = d;
                bestNodeId = _nodes[i].Id;
            }
        }

        // 3) Dernier fallback : centre le plus proche
        if (bestNodeId == -1)
        {
            for (int i = 0; i < _nodes.Count; i++)
            {
                float d = Vector3.SqrMagnitude(_nodes[i].Position - position);
                if (d < bestDist)
                {
                    bestDist = d;
                    bestNodeId = _nodes[i].Id;
                }
            }
        }

        return bestNodeId;
    }

    private void SimplifyPath(List<Vector3> path)
    {
        if (path == null || path.Count < 3)
            return;

        for (int i = path.Count - 2; i > 0; i--)
        {
            Vector3 prev = path[i - 1];
            Vector3 current = path[i];
            Vector3 next = path[i + 1];

            Vector3 dirA = (current - prev).normalized;
            Vector3 dirB = (next - current).normalized;

            if (Vector3.Dot(dirA, dirB) > 0.995f)
                path.RemoveAt(i);
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!drawGraph || _nodes.Count == 0)
            return;

        Gizmos.color = Color.cyan;

        for (int i = 0; i < _nodes.Count; i++)
        {
            Gizmos.DrawSphere(_nodes[i].Position, nodeGizmoRadius);

            if (_adjacency.TryGetValue(_nodes[i].Id, out List<int> neighbors))
            {
                for (int j = 0; j < neighbors.Count; j++)
                {
                    if (neighbors[j] > _nodes[i].Id)
                        Gizmos.DrawLine(_nodes[i].Position, _nodes[neighbors[j]].Position);
                }
            }
        }
    }

    private readonly struct EdgeKey : IEquatable<EdgeKey>
    {
        private readonly QuantizedVector3 _a;
        private readonly QuantizedVector3 _b;

        public EdgeKey(Vector3 p1, Vector3 p2, float precision)
        {
            QuantizedVector3 q1 = new QuantizedVector3(p1, precision);
            QuantizedVector3 q2 = new QuantizedVector3(p2, precision);

            if (q1.CompareTo(q2) <= 0)
            {
                _a = q1;
                _b = q2;
            }
            else
            {
                _a = q2;
                _b = q1;
            }
        }

        public bool Equals(EdgeKey other)
        {
            return _a.Equals(other._a) && _b.Equals(other._b);
        }

        public override bool Equals(object obj)
        {
            return obj is EdgeKey other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                return (_a.GetHashCode() * 397) ^ _b.GetHashCode();
            }
        }
    }

    private readonly struct QuantizedVector3 : IEquatable<QuantizedVector3>, IComparable<QuantizedVector3>
    {
        private readonly int _x;
        private readonly int _y;
        private readonly int _z;

        public QuantizedVector3(Vector3 v, float precision)
        {
            _x = Mathf.RoundToInt(v.x / precision);
            _y = Mathf.RoundToInt(v.y / precision);
            _z = Mathf.RoundToInt(v.z / precision);
        }

        public bool Equals(QuantizedVector3 other)
        {
            return _x == other._x && _y == other._y && _z == other._z;
        }

        public int CompareTo(QuantizedVector3 other)
        {
            if (_x != other._x) return _x.CompareTo(other._x);
            if (_y != other._y) return _y.CompareTo(other._y);
            return _z.CompareTo(other._z);
        }

        public override bool Equals(object obj)
        {
            return obj is QuantizedVector3 other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = _x;
                hash = (hash * 397) ^ _y;
                hash = (hash * 397) ^ _z;
                return hash;
            }
        }
    }
    
    
    //Debug method
    public bool AreNodesConnected(int startNode, int goalNode)
    {
        if (startNode < 0 || goalNode < 0)
            return false;

        Queue<int> queue = new Queue<int>();
        HashSet<int> visited = new HashSet<int>();

        queue.Enqueue(startNode);
        visited.Add(startNode);

        while (queue.Count > 0)
        {
            int current = queue.Dequeue();
            if (current == goalNode)
                return true;

            if (!_adjacency.TryGetValue(current, out List<int> neighbors))
                continue;

            for (int i = 0; i < neighbors.Count; i++)
            {
                int neighbor = neighbors[i];
                if (visited.Add(neighbor))
                    queue.Enqueue(neighbor);
            }
        }

        return false;
    }
}