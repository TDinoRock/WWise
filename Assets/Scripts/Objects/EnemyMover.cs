using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Moves a Monster over the grid one square at a time, like the players do.
/// Three behaviours: Patrol (loop through points), Wander (random steps near home),
/// Chase (follow the nearest player, else wander). Also handles contact with players.
/// </summary>
[RequireComponent(typeof(Monster))]
public class EnemyMover : MonoBehaviour
{
    public enum Mode { Patrol, Wander, Chase }

    [Header("Behaviour")]
    [Tooltip("Patrol = loop through the patrol points. Wander = random steps near home. Chase = follow the nearest player in range.")]
    public Mode mode = Mode.Wander;
    [Tooltip("Seconds to move one square.")]
    [Min(0.01f)] public float stepTime = 0.4f;

    [Header("Patrol")]
    [Tooltip("Child objects to drag around in the Scene view. The enemy visits them in order, then loops. Keep them in straight lines.")]
    public Transform[] patrolPoints;

    [Header("Wander")]
    [Tooltip("How many squares from its home square the enemy may wander.")]
    public int wanderRadius = 3;
    [Tooltip("Seconds the enemy stands still between wander steps.")]
    public float pauseSeconds = 0.5f;

    [Header("Chase")]
    [Tooltip("A player closer than this many squares is chased.")]
    public int chaseRadius = 4;

    [Tooltip("Flying enemies that kill the fairy attack it when it comes this many squares close " +
             "(1 = next to the enemy, 0 = only on the same square).")]
    [Min(0)] public int fairyAttackRange = 1;

    [Header("Level (found automatically if empty)")]
    [Tooltip("The level Grid.")]
    public Grid grid;
    [Tooltip("Squares need a floor tile. Copied from the first player if empty.")]
    public Tilemap floor;
    [Tooltip("Wall squares block the enemy. Copied from the first player if empty.")]
    public Tilemap walls;
    [Tooltip("Pit squares block ground enemies; flying ones cross them. Copied from the first player if empty.")]
    public Tilemap pits;

    [Header("State (shown for debugging)")]
    [Tooltip("The square the enemy is on (or moving onto).")]
    public Vector3Int cell;
    [Tooltip("The square the enemy started on; wandering stays near it.")]
    public Vector3Int homeCell;
    public bool isMoving;
    [Tooltip("Index of the patrol point being walked to.")]
    public int patrolIndex;

    private Monster monster;
    // Patrol squares saved at start: patrol points may be children of the enemy and would move with it.
    private Vector3Int[] patrolCells;
    private Vector3 stepFrom;
    private Vector3 stepTo;
    private float stepTimer;
    private float pauseTimer;

    private void Awake()
    {
        monster = GetComponent<Monster>();
    }

    private void Start()
    {
        if (grid == null) grid = FindAnyObjectByType<Grid>();

        // Borrow the tilemaps from a player so nobody has to wire them up on every enemy.
        if (PlayerMover.All.Count > 0)
        {
            PlayerMover first = PlayerMover.All[0];
            if (floor == null) floor = first.floor;
            if (walls == null) walls = first.walls;
            if (pits == null) pits = first.pits;
        }

        // Save the patrol squares now, before the enemy (and any child patrol points) moves.
        int pointCount = patrolPoints != null ? patrolPoints.Length : 0;
        System.Collections.Generic.List<Vector3Int> cells = new System.Collections.Generic.List<Vector3Int>();
        for (int i = 0; i < pointCount; i++)
        {
            if (patrolPoints[i] != null) cells.Add(grid.WorldToCell(patrolPoints[i].position));
        }
        patrolCells = cells.ToArray();

        // Snap onto the centre of the square we were placed on.
        cell = grid.WorldToCell(transform.position);
        homeCell = cell;
        transform.position = CellCenter(cell);
    }

    private Vector3 CellCenter(Vector3Int square)
    {
        Vector3 center = grid.GetCellCenterWorld(square);
        center.z = transform.position.z; // keep our own z so 2D sorting isn't affected
        return center;
    }

    private void Update()
    {
        // A defeated monster stops moving and stops hurting anyone.
        if (monster.isDefeated) return;

        if (isMoving)
        {
            stepTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stepTimer / stepTime);
            transform.position = Vector3.Lerp(stepFrom, stepTo, t);
            if (t >= 1f) isMoving = false;
        }
        else
        {
            pauseTimer -= Time.deltaTime;
            if (pauseTimer <= 0f) DecideStep();
        }

        // Checked every frame (and so after every step too): players can walk into us as well.
        CheckContact();
    }

    // ---------------------------------------------------------------- deciding where to go

    private void DecideStep()
    {
        if (mode == Mode.Patrol)
        {
            StepAlongPatrol();
        }
        else if (mode == Mode.Chase)
        {
            PlayerMover target = NearestPlayerInRange();
            if (target != null) StepToward(target.cell);
            else Wander();
        }
        else
        {
            Wander();
        }
    }

    private void StepAlongPatrol()
    {
        if (patrolCells == null || patrolCells.Length == 0) return;
        if (patrolIndex >= patrolCells.Length) patrolIndex = 0;

        Vector3Int target = patrolCells[patrolIndex];
        if (target == cell)
        {
            // Reached this point: aim for the next one (loops back to the first).
            patrolIndex = (patrolIndex + 1) % patrolCells.Length;
            target = patrolCells[patrolIndex];
        }

        // Straight lines only: take the longer axis. If something blocks it we simply wait.
        Vector3Int delta = target - cell;
        if (delta == Vector3Int.zero) return;
        Vector2Int dir = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
            ? new Vector2Int((int)Mathf.Sign(delta.x), 0)
            : new Vector2Int(0, (int)Mathf.Sign(delta.y));
        TryStep(dir);
    }

    private void Wander()
    {
        // Pause between wander steps so it looks like idling, not marching.
        pauseTimer = pauseSeconds;

        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        int start = Random.Range(0, 4);
        for (int i = 0; i < 4; i++)
        {
            Vector2Int dir = dirs[(start + i) % 4];
            Vector3Int next = cell + new Vector3Int(dir.x, dir.y, 0);
            // Stay inside the wander box around home.
            if (Mathf.Abs(next.x - homeCell.x) > wanderRadius || Mathf.Abs(next.y - homeCell.y) > wanderRadius) continue;
            if (TryStep(dir)) return;
        }
    }

    private void StepToward(Vector3Int target)
    {
        Vector3Int delta = target - cell;
        if (delta == Vector3Int.zero) return;

        Vector2Int horizontal = new Vector2Int((int)Mathf.Sign(delta.x), 0);
        Vector2Int vertical = new Vector2Int(0, (int)Mathf.Sign(delta.y));

        // Try the axis with the larger distance first, then the other one.
        bool horizontalFirst = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y);
        Vector2Int first = horizontalFirst ? horizontal : vertical;
        Vector2Int second = horizontalFirst ? vertical : horizontal;

        if (first != Vector2Int.zero && TryStep(first)) return;
        if (second != Vector2Int.zero) TryStep(second);
    }

    private PlayerMover NearestPlayerInRange()
    {
        PlayerMover best = null;
        float bestDistance = chaseRadius + 0.01f;
        foreach (PlayerMover p in PlayerMover.All)
        {
            if (p.GetComponent<Fairy>() != null) continue; // the fairy is not chased
            Vector3Int d = p.cell - cell;
            float distance = Mathf.Sqrt(d.x * d.x + d.y * d.y);
            if (distance <= bestDistance)
            {
                best = p;
                bestDistance = distance;
            }
        }
        return best;
    }

    // ---------------------------------------------------------------- moving

    private bool TryStep(Vector2Int dir)
    {
        Vector3Int target = cell + new Vector3Int(dir.x, dir.y, 0);
        if (!CanEnter(target)) return false;

        cell = target;
        stepFrom = transform.position;
        stepTo = CellCenter(target);
        stepTimer = 0f;
        isMoving = true;
        return true;
    }

    // Ground enemies: floor, no wall, no pit, nothing solid. Flying ones ignore pits.
    // Players do NOT block: stepping onto a player is how contact happens.
    private bool CanEnter(Vector3Int target)
    {
        if (floor != null && !floor.HasTile(target)) return false;
        if (walls != null && walls.HasTile(target)) return false;
        if (!monster.isFlying && pits != null && pits.HasTile(target)) return false;

        foreach (GridObject obj in GridObject.FindAll(target))
        {
            if (obj == monster) continue;
            if (monster.isFlying && !obj.blocksFlyers) continue; // flyers pass over most objects
            if (obj.blocksMovement) return false;
        }
        return true;
    }

    // ---------------------------------------------------------------- contact with players

    private void CheckContact()
    {
        // Copy-free loop by index: Defeat/SendBack/Kill may change the list.
        for (int i = PlayerMover.All.Count - 1; i >= 0; i--)
        {
            if (i >= PlayerMover.All.Count) continue;
            PlayerMover p = PlayerMover.All[i];
            // The fairy is not a player: flying killer monsters attack it when it comes near.
            Fairy fairy = p.GetComponent<Fairy>();
            if (fairy != null)
            {
                int dx = Mathf.Abs(p.cell.x - cell.x);
                int dy = Mathf.Abs(p.cell.y - cell.y);
                bool near = Mathf.Max(dx, dy) <= fairyAttackRange;
                if (near && monster.isFlying && monster.killsFairy) fairy.Kill();
                continue;
            }

            if (p.cell != cell) continue;

            if (monster.IsDefeatedByTag(p.gameObject.tag))
            {
                monster.Defeat();
                return; // defeated: nothing else to check
            }

            if (RoomManager.Instance != null) RoomManager.Instance.SendBack(p);
        }
    }

    // ---------------------------------------------------------------- editor help

    private void OnDrawGizmos()
    {
        Gizmos.color = Color.red;
        if (mode == Mode.Patrol && patrolPoints != null)
        {
            DrawPatrolRouteGizmo();
        }
        else if (mode == Mode.Wander)
        {
            // Box of squares the enemy may wander in (around where it stands in the editor).
            Gizmos.DrawWireCube(transform.position, new Vector3(wanderRadius * 2 + 1, wanderRadius * 2 + 1, 0f));
        }
        else if (mode == Mode.Chase)
        {
            Gizmos.DrawWireSphere(transform.position, chaseRadius);
        }
    }

    // Draws every square the patrol really flies over, step by step on the grid, the same way
    // StepAlongPatrol moves (longer axis first). To edit the route, drag the patrol point
    // children anywhere: each one counts as the square it sits in (yellow boxes).
    private void DrawPatrolRouteGizmo()
    {
        Grid g = grid != null ? grid : FindAnyObjectByType<Grid>();
        if (g == null) return;

        Vector3Int at = g.WorldToCell(transform.position);
        Vector3 half = new Vector3(0.5f, 0.5f, 0f);
        for (int i = 0; i <= patrolPoints.Length; i++)
        {
            Transform point = patrolPoints[i % patrolPoints.Length];
            if (point == null) continue;
            Vector3Int goal = g.WorldToCell(point.position);

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(g.CellToWorld(goal) + half, new Vector3(0.9f, 0.9f, 0f));

            // Walk square by square to the point, like the enemy does.
            int guard = 0;
            while (at != goal && guard++ < 200)
            {
                Vector3Int delta = goal - at;
                Vector3Int step = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y)
                    ? new Vector3Int((int)Mathf.Sign(delta.x), 0, 0)
                    : new Vector3Int(0, (int)Mathf.Sign(delta.y), 0);
                Gizmos.color = Color.red;
                Gizmos.DrawLine(g.CellToWorld(at) + half, g.CellToWorld(at + step) + half);
                at += step;
            }
        }
    }
}
