using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Simple path finding on the grid (breadth-first search, 4 directions).
/// Small rooms make this plenty fast, and it always finds the shortest path.
/// "canEnter" decides which squares are allowed, so the fairy (who can fly over pits)
/// and walking characters can share the same code.
/// </summary>
public static class GridPath
{
    public static readonly Vector3Int[] Steps =
        { Vector3Int.up, Vector3Int.right, Vector3Int.down, Vector3Int.left };

    /// <summary>Shortest path from "from" to "to", not including "from". Null if unreachable.</summary>
    public static List<Vector3Int> FindPath(Vector3Int from, Vector3Int to, Func<Vector3Int, bool> canEnter, int maxSearch = 4000)
    {
        if (from == to) return new List<Vector3Int>();

        var cameFrom = new Dictionary<Vector3Int, Vector3Int> { [from] = from };
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(from);

        while (queue.Count > 0 && cameFrom.Count < maxSearch)
        {
            Vector3Int current = queue.Dequeue();
            foreach (Vector3Int step in Steps)
            {
                Vector3Int next = current + step;
                if (cameFrom.ContainsKey(next) || !canEnter(next)) continue;
                cameFrom[next] = current;
                if (next == to) return Rebuild(cameFrom, from, to);
                queue.Enqueue(next);
            }
        }
        return null;
    }

    /// <summary>Every square reachable from "from" (used to pick random search targets).</summary>
    public static List<Vector3Int> Reachable(Vector3Int from, Func<Vector3Int, bool> canEnter, int maxSearch = 4000)
    {
        var seen = new HashSet<Vector3Int> { from };
        var queue = new Queue<Vector3Int>();
        queue.Enqueue(from);
        while (queue.Count > 0 && seen.Count < maxSearch)
        {
            Vector3Int current = queue.Dequeue();
            foreach (Vector3Int step in Steps)
            {
                Vector3Int next = current + step;
                if (seen.Contains(next) || !canEnter(next)) continue;
                seen.Add(next);
                queue.Enqueue(next);
            }
        }
        return new List<Vector3Int>(seen);
    }

    // Walk the "came from" links backwards from the goal, then reverse.
    private static List<Vector3Int> Rebuild(Dictionary<Vector3Int, Vector3Int> cameFrom, Vector3Int from, Vector3Int to)
    {
        var path = new List<Vector3Int>();
        for (Vector3Int c = to; c != from; c = cameFrom[c]) path.Add(c);
        path.Reverse();
        return path;
    }
}
