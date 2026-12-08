using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Edit-mode "no skip" checker. Flood-fills the grid from a start square. Blocked = no floor, wall,
/// pit (walkers only) and every closed blocking object. Objects listed as "opened" (solved steps)
/// no longer block. Each Check() adds a PASS/FAIL line.
/// </summary>
public class TutorialRouteChecker
{
    readonly TutorialBuildKit.Level level;
    readonly Dictionary<Vector3Int, List<GridObject>> byCell = new Dictionary<Vector3Int, List<GridObject>>();
    public readonly List<string> lines = new List<string>();
    public int failures;

    public TutorialRouteChecker(TutorialBuildKit.Level level, Transform root)
    {
        this.level = level;
        foreach (GridObject o in root.GetComponentsInChildren<GridObject>(true))
        {
            Vector3Int cell = CellOf(o);
            if (!byCell.ContainsKey(cell)) byCell[cell] = new List<GridObject>();
            byCell[cell].Add(o);
        }
    }

    public Vector3Int CellOf(Component c)
    {
        return level.grid.WorldToCell(c.transform.position);
    }

    // Objects that never block anyone (their Awake turns blocking off at runtime).
    static bool NeverBlocks(GridObject o)
    {
        return o is EventSquare || o is MagicButton || o is TriggerSquare || o is PressurePlate || o is Chest || o is RoomEntrance;
    }

    static bool Blocks(GridObject o, bool flying, HashSet<GridObject> opened)
    {
        if (opened.Contains(o) || NeverBlocks(o)) return false;
        if (o is Door door && door.isOpen) return false;
        if (o is Lock doorLock && !doorLock.isLocked) return false;
        if (flying)
        {
            // Hidden walls, closed gates and locks stop flyers too; monsters, boulders and targets do not.
            return o is HiddenWall || o is Door || o is Lock || o.blocksFlyers;
        }
        return o.blocksMovement;
    }

    public bool CanStand(Vector3Int cell, bool flying)
    {
        if (!level.floor.HasTile(cell) || level.walls.HasTile(cell)) return false;
        if (!flying && level.pits.HasTile(cell)) return false;
        return true;
    }

    bool CellBlocked(Vector3Int cell, bool flying, HashSet<GridObject> opened)
    {
        if (!CanStand(cell, flying)) return true;
        List<GridObject> here;
        if (!byCell.TryGetValue(cell, out here)) return false;
        foreach (GridObject o in here)
            if (Blocks(o, flying, opened)) return true;
        return false;
    }

    public HashSet<Vector3Int> Reach(Vector3Int start, bool flying, params GridObject[] opened)
    {
        return ReachAvoiding(start, flying, null, opened);
    }

    // Like Reach, but the squares in "avoid" are treated as walls (e.g. the square a bat sits on).
    public HashSet<Vector3Int> ReachAvoiding(Vector3Int start, bool flying, ICollection<Vector3Int> avoid, params GridObject[] opened)
    {
        HashSet<GridObject> open = new HashSet<GridObject>(opened);
        HashSet<Vector3Int> seen = new HashSet<Vector3Int>();
        Queue<Vector3Int> queue = new Queue<Vector3Int>();
        seen.Add(start);
        queue.Enqueue(start);
        Vector3Int[] steps = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
        while (queue.Count > 0)
        {
            Vector3Int c = queue.Dequeue();
            foreach (Vector3Int s in steps)
            {
                Vector3Int n = c + s;
                if (seen.Contains(n) || CellBlocked(n, flying, open)) continue;
                if (avoid != null && avoid.Contains(n)) continue;
                seen.Add(n);
                queue.Enqueue(n);
            }
        }
        return seen;
    }

    // Number of steps of the shortest walk (or flight) from a to b, or -1 if there is none.
    public int Distance(Vector3Int a, Vector3Int b, bool flying, params GridObject[] opened)
    {
        HashSet<GridObject> open = new HashSet<GridObject>(opened);
        Dictionary<Vector3Int, int> dist = new Dictionary<Vector3Int, int>();
        Queue<Vector3Int> queue = new Queue<Vector3Int>();
        dist[a] = 0;
        queue.Enqueue(a);
        Vector3Int[] steps = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
        while (queue.Count > 0)
        {
            Vector3Int c = queue.Dequeue();
            if (c == b) return dist[c];
            foreach (Vector3Int s in steps)
            {
                Vector3Int n = c + s;
                if (dist.ContainsKey(n) || (n != b && CellBlocked(n, flying, open))) continue;
                dist[n] = dist[c] + 1;
                queue.Enqueue(n);
            }
        }
        return -1;
    }

    // Straight line between two squares with no wall tile in between (like the fairy's sight line).
    public bool LineOfSight(Vector3Int a, Vector3Int b)
    {
        int steps = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y));
        for (int i = 1; i < steps; i++)
        {
            float t = (float)i / steps;
            Vector3Int c = new Vector3Int(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t)), 0);
            if (level.walls.HasTile(c)) return false;
        }
        return true;
    }

    // True if some square the walker can stand on is within the fairy's sight of the goal.
    public bool FairyCanSee(HashSet<Vector3Int> standable, Vector3Int goal, float sightRange)
    {
        foreach (Vector3Int c in standable)
        {
            if (Vector2.Distance(new Vector2(c.x, c.y), new Vector2(goal.x, goal.y)) <= sightRange && LineOfSight(c, goal))
                return true;
        }
        return false;
    }

    // The arrow flies square by square; walls and other blocking objects stop it before the target.
    public bool ArrowHits(Vector3Int from, Vector2Int direction, int range, GridObject target, params GridObject[] opened)
    {
        HashSet<GridObject> open = new HashSet<GridObject>(opened);
        Vector3Int cell = from;
        for (int i = 0; i < range; i++)
        {
            cell += new Vector3Int(direction.x, direction.y, 0);
            if (level.walls.HasTile(cell)) return false;
            List<GridObject> here;
            if (!byCell.TryGetValue(cell, out here)) continue;
            foreach (GridObject o in here)
            {
                if (o == target) return true;
                if (open.Contains(o)) continue;
                if (o is Door door && door.isOpen) continue;
                if (!NeverBlocks(o) && o.blocksMovement && !(o is Monster)) return false;
            }
        }
        return false;
    }

    // Squares the enemy's route visits: straight lines between the patrol points, looping back to the first.
    public HashSet<Vector3Int> RouteCells(EnemyMover mover)
    {
        HashSet<Vector3Int> cells = new HashSet<Vector3Int>();
        Transform[] pts = mover.patrolPoints;
        for (int i = 0; i < pts.Length; i++)
        {
            Vector3Int a = CellOf(pts[i]), b = CellOf(pts[(i + 1) % pts.Length]);
            Vector3Int c = a;
            cells.Add(c);
            while (c.x != b.x) { c.x += b.x > c.x ? 1 : -1; cells.Add(c); }
            while (c.y != b.y) { c.y += b.y > c.y ? 1 : -1; cells.Add(c); }
        }
        return cells;
    }

    // How many of the given squares lie on the arrow's flight line (range squares from "from" along "direction").
    public int ArrowLineCells(Vector3Int from, Vector2Int direction, int range, HashSet<Vector3Int> squares)
    {
        int n = 0;
        for (int i = 1; i <= range; i++)
            if (squares.Contains(from + new Vector3Int(direction.x * i, direction.y * i, 0))) n++;
        return n;
    }

    // A 1-wide corridor square: walkable, with walls on both sides of one axis and open along the other.
    public bool IsChokepoint(Vector3Int c)
    {
        if (!CanStand(c, false)) return false;
        bool l = CanStand(c + Vector3Int.left, false), r = CanStand(c + Vector3Int.right, false);
        bool u = CanStand(c + Vector3Int.up, false), d = CanStand(c + Vector3Int.down, false);
        return (!l && !r && u && d) || (l && r && !u && !d);
    }

    // True if any square the imp can wander onto (its start square +/- wanderRadius) is a 1-wide corridor.
    public bool WanderBoxHitsChokepoint(EnemyMover imp)
    {
        Vector3Int home = CellOf(imp);
        for (int x = -imp.wanderRadius; x <= imp.wanderRadius; x++)
            for (int y = -imp.wanderRadius; y <= imp.wanderRadius; y++)
                if (IsChokepoint(home + new Vector3Int(x, y, 0))) return true;
        return false;
    }

    // True if the event has a persistent listener aimed at the target object.
    public static bool WiresTo(UnityEventBase ev, Object target)
    {
        for (int i = 0; i < ev.GetPersistentEventCount(); i++)
            if (ev.GetPersistentTarget(i) == target) return true;
        return false;
    }

    public void Check(string label, bool ok)
    {
        lines.Add((ok ? "PASS: " : "FAIL: ") + label);
        if (!ok) failures++;
    }
}
