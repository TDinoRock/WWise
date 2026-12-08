using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The Wizard's fairy. It isn't steered directly: the Wizard gives it commands
/// (Search, Light torch, Mark event squares) and it finds its own way around the room.
///
/// It moves with a PlayerMover (Can Cross Pits ticked), so it uses the same grid and speed as
/// the players and flies over pits. It carries its own light (a child GameLight).
/// </summary>
[RequireComponent(typeof(PlayerMover))]
public class Fairy : MonoBehaviour
{
    public enum State { Idle, Searching, LightingTorch, Marking, PickingUp, Returning }

    [Header("Senses")]
    [Tooltip("How far the fairy can see, in squares (for finding torches and event squares).")]
    [Min(1f)] public float sightRange = 6f;
    [Tooltip("Layers that block the fairy's sight (walls).")]
    public LayerMask wallMask;

    [Header("Search")]
    [Tooltip("Seconds the fairy pauses at each spot before flying to the next random one.")]
    [Min(0f)] public float searchPause = 0.5f;

    [Tooltip("Search only goes to squares this close to where the Wizard summoned the fairy (in squares). Keeps her in her own room, " +
             "so she can't wander off through an open doorway into another room. Must reach the farthest torch or key she should find.")]
    [Min(1)] public int searchRadius = 30;

    [Header("Pick up")]
    [Tooltip("Tag on small items the fairy may pick up (e.g. keys). Bigger collectables like gold use a different tag and are for players only.")]
    public string pickupTag = "FairyPickup";

    [Header("State (shown for debugging)")]
    public State state = State.Idle;
    [Tooltip("Items the fairy is carrying. Handed to the Wizard when it returns.")]
    public List<Pickup> carrying = new List<Pickup>();

    [Tooltip("Fires when the fairy is killed (the Wizard listens to this).")]
    public UnityEvent onDied = new UnityEvent();

    [HideInInspector] public PlayerMover mover;

    private List<Vector3Int> path;
    private float pauseTimer;
    private Torch targetTorch;
    private EventSquare targetSquare;
    private Pickup targetPickup;
    private PlayerMover returnTarget;
    private System.Action onReturned;
    private Vector3Int searchOrigin;
    private bool hasSearchOrigin;

    private void Awake()
    {
        mover = GetComponent<PlayerMover>();
        mover.canCrossPits = true;
        mover.movementLocked = true; // never driven by buttons, only by commands
        if (wallMask == 0) wallMask = LayerMask.GetMask("SolidObstacle");
    }

    /// <summary>Where the fairy was summoned: Search never goes farther than Search Radius from here.</summary>
    public void SetSearchOrigin(Vector3Int square)
    {
        searchOrigin = square;
        hasSearchOrigin = true;
    }

    // ---------------------------------------------------------------- commands

    /// <summary>Wander to random squares anywhere in the room (pits included) until told otherwise.</summary>
    public void Search() { SetState(State.Searching); }

    /// <summary>Go to the nearest unlit torch it can see and hover until it lights.</summary>
    public void LightTorch() { SetState(State.LightingTorch); }

    /// <summary>Visit every unmarked event square it can see and mark it.</summary>
    public void MarkEventSquares() { SetState(State.Marking); }

    /// <summary>Fly to every small item (pickupTag) it can see and pick it up.</summary>
    public void PickUpItems() { SetState(State.PickingUp); }

    /// <summary>Fly back to the Wizard; "arrived" is called when it gets there.</summary>
    public void ReturnTo(PlayerMover wizard, System.Action arrived)
    {
        returnTarget = wizard;
        onReturned = arrived;
        SetState(State.Returning);
        path = GridPath.FindPath(mover.cell, wizard.cell, mover.CanEnter);
    }

    /// <summary>Back with the Wizard instantly (e.g. the party changed rooms): carried items go to the Wizard.</summary>
    public void ReturnInstantly(Transform wizard)
    {
        HandItemsTo(wizard);
        SetState(State.Idle);
    }

    /// <summary>Called by flying enemies later. The fairy disappears at once.</summary>
    public void Kill()
    {
        SetState(State.Idle);
        DropItems(); // carried items fall where the fairy died, so they can be fetched again
        gameObject.SetActive(false);
        onDied.Invoke();
    }

    private void SetState(State newState)
    {
        state = newState;
        path = null;
        pauseTimer = 0f;
        targetTorch = null;
        targetSquare = null;
        targetPickup = null;
    }

    // ---------------------------------------------------------------- behaviour

    private void Update()
    {
        switch (state)
        {
            case State.Searching: UpdateSearch(); break;
            case State.LightingTorch: UpdateTorch(); break;
            case State.Marking: UpdateMarking(); break;
            case State.PickingUp: UpdatePickUp(); break;
            case State.Returning: UpdateReturn(); break;
        }
    }

    private void UpdateSearch()
    {
        if (FollowPath()) return;

        // Arrived (or no path yet): pause, then pick a new random reachable square.
        pauseTimer += Time.deltaTime;
        if (pauseTimer < searchPause) return;
        pauseTimer = 0f;

        List<Vector3Int> squares = GridPath.Reachable(mover.cell, mover.CanEnter);
        if (hasSearchOrigin)
            squares.RemoveAll(s => Mathf.Abs(s.x - searchOrigin.x) > searchRadius || Mathf.Abs(s.y - searchOrigin.y) > searchRadius);
        if (squares.Count <= 1) return;
        Vector3Int goal = squares[Random.Range(0, squares.Count)];
        path = GridPath.FindPath(mover.cell, goal, mover.CanEnter);
    }

    private void UpdateTorch()
    {
        if (targetTorch == null || targetTorch.isLit)
        {
            targetTorch = FindNearestVisible(FindObjectsByType<Torch>(), t => !t.isLit, t => t.Cell);
            if (targetTorch == null)
            {
                Debug.Log("[Fairy] No unlit torch in sight.", this);
                SetState(State.Idle);
                return;
            }
            path = GridPath.FindPath(mover.cell, targetTorch.Cell, mover.CanEnter);
        }

        // Hovering over the torch: keep counting until it lights.
        if (mover.cell == targetTorch.Cell && !mover.isMoving)
        {
            targetTorch.Hover(gameObject, Time.deltaTime);
            if (targetTorch.isLit) SetState(State.Idle);
            return;
        }

        if (!FollowPath()) SetState(State.Idle); // can't reach it
    }

    private void UpdateMarking()
    {
        if (targetSquare == null)
        {
            targetSquare = FindNearestVisible(FindObjectsByType<EventSquare>(), e => !e.isMarked, e => e.Cell);
            if (targetSquare == null) { SetState(State.Idle); return; } // nothing left in sight
            path = GridPath.FindPath(mover.cell, targetSquare.Cell, mover.CanEnter);
        }

        if (mover.cell == targetSquare.Cell && !mover.isMoving)
        {
            targetSquare.Mark();
            targetSquare = null; // look for the next one
            return;
        }

        if (!FollowPath()) { targetSquare.Mark(); targetSquare = null; } // unreachable: mark from here so we don't get stuck
    }

    private void UpdatePickUp()
    {
        if (targetPickup == null || targetPickup.isHeld)
        {
            targetPickup = FindNearestVisible(FindPickups(), p => !p.isHeld, p => p.Cell);
            if (targetPickup == null) { SetState(State.Idle); return; } // nothing left in sight
            path = GridPath.FindPath(mover.cell, targetPickup.Cell, mover.CanEnter);
        }

        if (mover.cell == targetPickup.Cell && !mover.isMoving)
        {
            if (targetPickup.TryPickUp(gameObject)) carrying.Add(targetPickup);
            targetPickup = null; // look for the next one
            return;
        }

        if (!FollowPath()) SetState(State.Idle); // can't reach it
    }

    // Small items are found by tag, so designers only need to tag them (and add Pickup).
    private Pickup[] FindPickups()
    {
        var found = new List<Pickup>();
        foreach (GameObject go in GameObject.FindGameObjectsWithTag(pickupTag))
            if (go.TryGetComponent(out Pickup p)) found.Add(p);
        return found.ToArray();
    }

    private void HandItemsTo(Transform wizard)
    {
        // Keys go into the Wizard's KeyCarrier (the HUD and locks read it); other items just follow her.
        KeyCarrier keyCarrier = wizard.GetComponent<KeyCarrier>();
        foreach (Pickup p in carrying)
        {
            if (p == null) continue;
            if (keyCarrier != null) keyCarrier.TakePickup(p);
            else p.HandTo(wizard);
        }
        carrying.Clear();
    }

    private void DropItems()
    {
        foreach (Pickup p in carrying)
        {
            if (p == null) continue;
            // Dropped into a pit: it would be lost, so it goes back to where it started.
            if (mover.pits != null && mover.pits.HasTile(mover.cell))
            {
                p.ReturnToSpawn();
                continue;
            }

            p.transform.SetParent(null, true);
            p.transform.position = mover.grid.GetCellCenterWorld(mover.cell);
            p.isHeld = false;
            p.holder = null;
        }
        carrying.Clear();
    }

    private void UpdateReturn()
    {
        if (returnTarget == null) return;

        if (mover.cell == returnTarget.cell && !mover.isMoving)
        {
            HandItemsTo(returnTarget.transform);
            SetState(State.Idle);
            System.Action done = onReturned;
            onReturned = null;
            done?.Invoke();
            return;
        }

        if (!FollowPath()) path = GridPath.FindPath(mover.cell, returnTarget.cell, mover.CanEnter);
    }

    /// <summary>
    /// Takes the next step along the current path. Returns true while there is still path to follow
    /// (including while mid-step), false when there's no path or it has run out.
    /// </summary>
    private bool FollowPath()
    {
        if (mover.isMoving) return true;
        if (path == null || path.Count == 0) return false;

        Vector3Int next = path[0];
        Vector3Int delta = next - mover.cell;
        if (mover.TryMove(new Vector2Int(delta.x, delta.y))) path.RemoveAt(0);
        else path = null; // blocked (something changed): caller will re-plan
        return path != null && (path.Count > 0 || mover.isMoving);
    }

    // ---------------------------------------------------------------- sight

    /// <summary>True if the square is within sight range and no wall is in the way.</summary>
    public bool CanSee(Vector3Int square)
    {
        Vector3 from = mover.grid.GetCellCenterWorld(mover.cell);
        Vector3 to = mover.grid.GetCellCenterWorld(square);
        float squares = Vector2.Distance(from, to) / mover.grid.cellSize.x;
        if (squares > sightRange) return false;
        return !Physics2D.Linecast(from, to, wallMask);
    }

    // Nearest object (by path length) that passes "wanted", is in sight and reachable.
    private T FindNearestVisible<T>(T[] candidates, System.Func<T, bool> wanted, System.Func<T, Vector3Int> cellOf) where T : Component
    {
        T best = null;
        int bestLength = int.MaxValue;
        foreach (T c in candidates)
        {
            if (!wanted(c) || !CanSee(cellOf(c))) continue;
            List<Vector3Int> p = GridPath.FindPath(mover.cell, cellOf(c), mover.CanEnter);
            if (p != null && p.Count < bestLength) { best = c; bestLength = p.Count; }
        }
        return best;
    }
}
