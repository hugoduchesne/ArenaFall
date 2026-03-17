using System.Collections.Generic;
using UnityEngine;

public static class NavMeshAStarPathfinder
{
    public static List<int> FindPath(
        List<NavMeshGraphNode> nodes,
        Dictionary<int, List<int>> adjacency,
        int startNodeId,
        int goalNodeId)
    {
        if (startNodeId < 0 || goalNodeId < 0)
            return null;

        List<int> openSet = new List<int> { startNodeId };
        HashSet<int> closedSet = new HashSet<int>();

        Dictionary<int, int> cameFrom = new Dictionary<int, int>();

        Dictionary<int, float> gScore = new Dictionary<int, float>();
        Dictionary<int, float> fScore = new Dictionary<int, float>();

        for (int i = 0; i < nodes.Count; i++)
        {
            gScore[nodes[i].Id] = float.PositiveInfinity;
            fScore[nodes[i].Id] = float.PositiveInfinity;
        }

        gScore[startNodeId] = 0f;
        fScore[startNodeId] = Heuristic(nodes[startNodeId].Position, nodes[goalNodeId].Position);

        while (openSet.Count > 0)
        {
            int current = GetLowestFScore(openSet, fScore);

            if (current == goalNodeId)
                return ReconstructPath(cameFrom, current);

            openSet.Remove(current);
            closedSet.Add(current);

            if (!adjacency.TryGetValue(current, out List<int> neighbors))
                continue;

            for (int i = 0; i < neighbors.Count; i++)
            {
                int neighbor = neighbors[i];

                if (closedSet.Contains(neighbor))
                    continue;

                float tentativeG = gScore[current] +
                                   Vector3.Distance(nodes[current].Position, nodes[neighbor].Position);

                if (!openSet.Contains(neighbor))
                    openSet.Add(neighbor);
                else if (tentativeG >= gScore[neighbor])
                    continue;

                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeG;
                fScore[neighbor] = tentativeG +
                                   Heuristic(nodes[neighbor].Position, nodes[goalNodeId].Position);
            }
        }

        return null;
    }

    private static float Heuristic(Vector3 a, Vector3 b)
    {
        return Vector3.Distance(a, b);
    }

    private static int GetLowestFScore(List<int> openSet, Dictionary<int, float> fScore)
    {
        int bestNode = openSet[0];
        float bestScore = fScore[bestNode];

        for (int i = 1; i < openSet.Count; i++)
        {
            int node = openSet[i];
            if (fScore[node] < bestScore)
            {
                bestScore = fScore[node];
                bestNode = node;
            }
        }

        return bestNode;
    }

    private static List<int> ReconstructPath(Dictionary<int, int> cameFrom, int current)
    {
        List<int> path = new List<int> { current };

        while (cameFrom.ContainsKey(current))
        {
            current = cameFrom[current];
            path.Add(current);
        }

        path.Reverse();
        return path;
    }
}