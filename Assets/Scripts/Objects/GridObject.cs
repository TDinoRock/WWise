using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Base for anything that sits on a grid square: boulders, monsters, locks, chests, buttons,
/// hidden walls, targets, doors, event squares, the exit.
///
/// Objects are PASSIVE: they only know whether they block movement and offer simple actions
/// (Open, Unlock, Defeat...). The CHARACTERS decide what to do with them: each character has a
/// CharacterAbility script that checks the square it is stepping into or standing on.
/// </summary>
public class GridObject : MonoBehaviour
{
    // Every active GridObject in the scene, so movers can find what is on a square.
    public static List<GridObject> All = new List<GridObject>();

    [Header("Grid object")]
    [Tooltip("The level Grid. Found automatically if left empty.")]
    public Grid grid;
    [Tooltip("Characters can't walk onto this square (unless the object lets a specific character through).")]
    public bool blocksMovement = true;
    [Tooltip("Also blocks the fairy and other flying movers. Off = flyers pass over it.")]
    public bool blocksFlyers = false;

    /// <summary>The grid square this object is on.</summary>
    public Vector3Int Cell
    {
        get { return grid.WorldToCell(transform.position); }
    }

    protected virtual void Awake()
    {
        if (grid == null) grid = FindAnyObjectByType<Grid>();
    }

    protected virtual void OnEnable()
    {
        All.Add(this);
    }

    protected virtual void OnDisable()
    {
        All.Remove(this);
    }

    /// <summary>All grid objects on one square (a copy, so it's safe if one turns itself off).</summary>
    public static List<GridObject> FindAll(Vector3Int cell)
    {
        List<GridObject> found = new List<GridObject>();
        foreach (GridObject obj in All)
        {
            if (obj.Cell == cell) found.Add(obj);
        }
        return found;
    }

    /// <summary>True if some object on the square blocks movement (used e.g. when pushing a boulder).</summary>
    public static bool IsBlocked(Vector3Int cell)
    {
        foreach (GridObject obj in FindAll(cell))
        {
            if (obj.blocksMovement) return true;
        }
        return false;
    }

    /// <summary>Keeps our own z when moving onto a square, so 2D sorting isn't affected.</summary>
    protected void MoveTo(Vector3Int cell)
    {
        Vector3 position = grid.GetCellCenterWorld(cell);
        position.z = transform.position.z;
        transform.position = position;
    }
}
