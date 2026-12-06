using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;

/// <summary>
/// A boulder that can be pushed one square at a time.
/// The character's ability script (e.g. PaladinAbilities) calls TryPushTo() with the square past the boulder.
/// This script only checks whether the boulder may roll there, and moves it if so.
/// </summary>
public class Boulder : GridObject
{
    [Header("Level tilemaps")]
    [Tooltip("Floor tilemap. The boulder can only roll onto floor. Left empty, the floor check is skipped.")]
    public Tilemap floor;
    [Tooltip("Wall tilemap. The boulder can't roll onto walls. Left empty, the wall check is skipped.")]
    public Tilemap walls;
    [Tooltip("Pit tilemap. The boulder can't roll into pits. Left empty, the pit check is skipped.")]
    public Tilemap pits;

    [Header("Events")]
    [Tooltip("Fired after the boulder is pushed one square.")]
    public UnityEvent onPushed = new UnityEvent();

    [Header("State (shown for debugging)")]
    [Tooltip("The square the boulder started on (saved automatically). ResetToStart sends it back here.")]
    public Vector3Int startCell;

    protected override void Awake()
    {
        base.Awake();
        startCell = Cell;

        // Placed from a prefab, the tilemaps are empty: borrow them from a player (they share the same maps).
        if (floor == null || walls == null || pits == null)
        {
            PlayerMover player = FindAnyObjectByType<PlayerMover>();
            if (player != null)
            {
                if (floor == null) floor = player.floor;
                if (walls == null) walls = player.walls;
                if (pits == null) pits = player.pits;
            }
        }
    }

    /// <summary>Rolls the boulder back to its start square if that is free. Does nothing otherwise.</summary>
    public void ResetToStart()
    {
        TryResetToStart();
    }

    /// <summary>Same as ResetToStart but tells you whether it worked (true also if it is already home).</summary>
    public bool TryResetToStart()
    {
        if (Cell == startCell) return true;
        if (GridObject.IsBlocked(startCell)) return false;
        if (PlayerMover.FindAt(startCell) != null) return false;
        MoveTo(startCell);
        return true;
    }

    /// <summary>
    /// Called by a character's ability to push the boulder onto destination.
    /// Returns false if the boulder can't go there, so the character knows it was blocked.
    /// </summary>
    public bool TryPushTo(Vector3Int destination)
    {
        // Must sit on floor, so the boulder doesn't fall off the map.
        if (floor != null && !floor.HasTile(destination)) return false;

        // Walls and pits stop the boulder.
        if (walls != null && walls.HasTile(destination)) return false;
        if (pits != null && pits.HasTile(destination)) return false;

        // Another object (e.g. a monster or another boulder) is already there.
        if (GridObject.IsBlocked(destination)) return false;

        // Don't roll the boulder onto a character. Check each mover's square.
        if (PlayerMover.FindAt(destination) != null) return false;

        // Don't cover squares that someone must stand on (event squares, buttons, entrances).
        // Pressure plates and invisible trigger squares are fine.
        foreach (GridObject obj in GridObject.FindAll(destination))
        {
            if (obj == this || obj is PressurePlate || obj is TriggerSquare) continue;
            return false;
        }

        MoveTo(destination);
        onPushed.Invoke();
        return true;
    }
}
