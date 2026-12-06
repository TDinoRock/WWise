using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

/// <summary>
/// Moves a character one grid square at a time.
///
/// This script doesn't read any buttons itself. Whatever controls the character (the keyboard
/// script now, the Arduino script later) just calls Press(direction) and Release(direction).
/// That keeps movement identical no matter where the input comes from.
///
/// Uses Unity's Grid to convert between world positions and squares, and the Tilemaps to decide
/// which squares can be walked on.
/// </summary>
public class PlayerMover : MonoBehaviour
{
    [Header("Level")]
    [Tooltip("The Grid that the tilemaps belong to.")]
    public Grid grid;
    [Tooltip("A square must have a floor tile to be walkable.")]
    public Tilemap floor;
    [Tooltip("Squares with a wall tile block movement.")]
    public Tilemap walls;
    [Tooltip("Squares with a pit tile block walking.")]
    public Tilemap pits;

    [Header("Movement")]
    [Tooltip("Seconds to move one square. Keep the same on every character so they all move at the same speed.")]
    [Min(0.01f)] public float stepTime = 0.2f;
    [Tooltip("Rotate the character to face the direction pressed. The sprite should point up by default.")]
    public bool rotateToFace = true;
    [Tooltip("Can fly over pit squares (the fairy). Walls still block.")]
    public bool canCrossPits = false;
    [Tooltip("Ignore direction buttons (e.g. the Wizard stands still while the fairy is out).")]
    public bool movementLocked = false;

    [Tooltip("Fires every time this character finishes a step (e.g. the Ranger shoots).")]
    public UnityEvent onStepFinished = new UnityEvent();

    [Tooltip("This character's abilities (PaladinAbilities, RogueAbilities...). Found automatically. Empty for the fairy.")]
    public CharacterAbility ability;

    [Header("Current state (shown for debugging)")]
    public Vector3Int cell;
    public Vector2Int facing = Vector2Int.up;
    public bool isMoving;

    /// <summary>Every active character (including the fairy while it is out). Other scripts use this to find who stands where.</summary>
    public static List<PlayerMover> All = new List<PlayerMover>();

    // Directions currently held down. The most recently pressed one wins.
    private readonly List<Vector2Int> held = new List<Vector2Int>();

    private Vector3 stepFrom;
    private Vector3 stepTo;
    private float stepTimer;

    private void OnEnable()
    {
        All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    /// <summary>Every character standing on a square (a copy, so it is safe to change things while looping).</summary>
    public static List<PlayerMover> FindAllAt(Vector3Int cell)
    {
        List<PlayerMover> found = new List<PlayerMover>();
        foreach (PlayerMover mover in All)
        {
            if (mover.cell == cell) found.Add(mover);
        }
        return found;
    }

    /// <summary>The first character on a square, or null if nobody is there.</summary>
    public static PlayerMover FindAt(Vector3Int cell)
    {
        foreach (PlayerMover mover in All)
        {
            if (mover.cell == cell) return mover;
        }
        return null;
    }

    /// <summary>
    /// Instantly puts the character on a square (e.g. a monster carries it off). Cancels a step in
    /// progress and forgets held buttons, so it doesn't slide or walk away from the new spot.
    /// </summary>
    public void Teleport(Vector3Int square)
    {
        ReleaseAll(); // otherwise a still-held direction would start a step right away
        stepTimer = 0f; // a half-finished step must not carry on from the old spot
        SnapTo(square); // also sets isMoving = false
    }

    private void Start()
    {
        if (ability == null) ability = GetComponent<CharacterAbility>();

        // Snap onto the centre of whatever square we were placed on in the editor.
        cell = grid.WorldToCell(transform.position);
        transform.position = CellCenter(cell);
        Face(facing);
    }

    // Centre of a square in world space, keeping our own z so 2D sorting isn't affected.
    private Vector3 CellCenter(Vector3Int square)
    {
        Vector3 center = grid.GetCellCenterWorld(square);
        center.z = transform.position.z;
        return center;
    }

    // ---------------------------------------------------------------- input (called by input scripts)

    /// <summary>A direction button went down. The character turns to face it right away, even if it can't move there.</summary>
    public void Press(Vector2Int direction)
    {
        if (movementLocked) return; // e.g. the Wizard while the fairy is out
        if (!held.Contains(direction)) held.Add(direction);
        Face(direction);

        // Step right away, so even a very quick tap (pressed and released before the next frame) moves.
        if (!isMoving) TryStep(direction);
    }

    /// <summary>A direction button came up.</summary>
    public void Release(Vector2Int direction)
    {
        held.Remove(direction);
    }

    /// <summary>Forget every held direction (so the character stops after its current step).</summary>
    public void ReleaseAll()
    {
        held.Clear();
    }

    /// <summary>
    /// One step for scripted movers (like the fairy) that don't use buttons: face and step if possible.
    /// Returns false if already moving or the square can't be entered.
    /// </summary>
    public bool TryMove(Vector2Int direction)
    {
        if (isMoving) return false;
        Face(direction);
        Vector3Int before = cell;
        TryStep(direction);
        return cell != before;
    }

    /// <summary>Jump straight onto a square (no sliding), e.g. when the fairy appears on the Wizard.</summary>
    public void SnapTo(Vector3Int square)
    {
        cell = square;
        isMoving = false;
        transform.position = CellCenter(square);
    }

    // ---------------------------------------------------------------- movement

    private void Update()
    {
        if (isMoving)
        {
            // Slide from the old square to the new one over stepTime seconds.
            stepTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stepTimer / stepTime);
            transform.position = Vector3.Lerp(stepFrom, stepTo, t);
            if (t >= 1f)
            {
                isMoving = false;
                ArrivedOnSquare();
            }
            return;
        }

        // Holding a direction keeps walking: start the next step as soon as the last one ends.
        if (held.Count > 0)
        {
            Vector2Int direction = held[held.Count - 1];
            Face(direction);
            TryStep(direction);
        }
    }

    private void TryStep(Vector2Int direction)
    {
        Vector3Int target = cell + new Vector3Int(direction.x, direction.y, 0);
        if (!CanEnter(target)) return; // blocked: we already turned to face it, so nothing else to do

        // The character deals with what's on that square first (Paladin pushes a boulder,
        // Rogue unlocks a lock, Wizard dissolves a hidden wall...).
        if (ability != null) ability.BeforeEnter(target, direction);

        // Whatever still blocks the square stops the step.
        foreach (GridObject obj in GridObject.FindAll(target))
        {
            if (canCrossPits && !obj.blocksFlyers) continue; // flyers pass over most objects
            if (!obj.blocksMovement) continue;

            // Walking into an enemy this character can't defeat sends it back to the room's entrance.
            Monster monster = obj as Monster;
            if (monster != null && !monster.isDefeated && !canCrossPits && RoomManager.Instance != null)
                RoomManager.Instance.SendBack(this);
            return;
        }

        cell = target;
        stepFrom = transform.position;
        stepTo = CellCenter(target);
        stepTimer = 0f;
        isMoving = true;
    }

    // Called once each step ends: tell the objects on this square (chests, buttons, the exit...).
    private void ArrivedOnSquare()
    {
        // Keys first: pick up keys lying here and pass keys to a friend standing here,
        // so a Rogue standing on a locked chest can use a key handed over this very step.
        KeyCarrier keyCarrier = GetComponent<KeyCarrier>();
        if (keyCarrier != null) keyCarrier.OnArrived(cell);

        if (ability != null)
        {
            // The character deals with what's here (Rogue opens a chest, Wizard presses a button...).
            ability.AfterArrive(cell);

            // Event squares: tell the square, then do this character's special action.
            foreach (GridObject obj in GridObject.FindAll(cell))
            {
                // A room entrance: the character tells the RoomManager, which moves everyone to that room.
                RoomEntrance entrance = obj as RoomEntrance;
                if (entrance != null && RoomManager.Instance != null)
                    RoomManager.Instance.PlayerReachedEntrance(this, entrance);

                EventSquare square = obj as EventSquare;
                if (square == null) continue;
                square.Trigger(gameObject);
                ability.OnEventSquare(square);
            }
        }

        // Trigger squares fire for the characters only (not the fairy flying over them).
        if (!canCrossPits)
        {
            foreach (GridObject obj in GridObject.FindAll(cell))
            {
                TriggerSquare trigger = obj as TriggerSquare;
                if (trigger != null) trigger.PlayerArrived(gameObject);
            }
        }

        onStepFinished.Invoke();
    }

    /// <summary>
    /// Walkable = has floor, no wall, no pit. Other players don't block (characters can stack).
    /// </summary>
    public bool CanEnter(Vector3Int target)
    {
        if (floor != null && !floor.HasTile(target)) return false;
        if (walls != null && walls.HasTile(target)) return false;
        if (!canCrossPits && pits != null && pits.HasTile(target)) return false;

        // Flyers (the fairy) plan their routes around closed gates and locks that block flyers.
        if (canCrossPits)
        {
            foreach (GridObject obj in GridObject.FindAll(target))
                if (obj.blocksFlyers && obj.blocksMovement) return false;
        }
        return true;
    }

    private void Face(Vector2Int direction)
    {
        facing = direction;
        if (rotateToFace)
        {
            // Angle measured from "up", because the sprite points up when not rotated.
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);
        }
    }
}
