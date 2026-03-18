using System.Collections.Generic;
using UnityEngine;

public static class GridAStarPathfinder
{
    public static List<int> FindPath(
        Dictionary<int, GridNavNode> nodes,
        Dictionary<int, List<int>> adjacency,
        int startNodeId,
        int goalNodeId)
    {
        if (!nodes.ContainsKey(startNodeId) || !nodes.ContainsKey(goalNodeId))
            return null;

        List<int> openSet = new List<int> { startNodeId };
        HashSet<int> closedSet = new HashSet<int>();

        Dictionary<int, int> cameFrom = new Dictionary<int, int>();
        Dictionary<int, float> gScore = new Dictionary<int, float>();
        Dictionary<int, float> fScore = new Dictionary<int, float>();

        foreach (var kvp in nodes)
        {
            gScore[kvp.Key] = float.PositiveInfinity;
            fScore[kvp.Key] = float.PositiveInfinity;
        }

        gScore[startNodeId] = 0f;
        fScore[startNodeId] = Heuristic(nodes[startNodeId].WorldPosition, nodes[goalNodeId].WorldPosition);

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
                                   Vector3.Distance(nodes[current].WorldPosition, nodes[neighbor].WorldPosition);

                if (!openSet.Contains(neighbor))
                    openSet.Add(neighbor);
                else if (tentativeG >= gScore[neighbor])
                    continue;

                cameFrom[neighbor] = current;
                gScore[neighbor] = tentativeG;
                fScore[neighbor] = tentativeG +
                                   Heuristic(nodes[neighbor].WorldPosition, nodes[goalNodeId].WorldPosition);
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
        int best = openSet[0];
        float bestScore = fScore[best];

        for (int i = 1; i < openSet.Count; i++)
        {
            int node = openSet[i];
            if (fScore[node] < bestScore)
            {
                best = node;
                bestScore = fScore[node];
            }
        }

        return best;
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