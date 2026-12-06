using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes the Ranger shoot an arrow in the direction it faces after each step it finishes.
/// The arrow flies square by square. It stops at walls, at the first shooting target it reaches,
/// at the first flying monster, or at anything else that blocks movement (boulders, doors...).
/// Put this on the Ranger (it needs a PlayerMover on the same GameObject).
/// </summary>
[RequireComponent(typeof(PlayerMover))]
public class RangerShot : MonoBehaviour
{
    [Header("Shooting")]
    [Tooltip("How many squares the arrow flies before it runs out.")]
    public int range = 6;

    [Tooltip("Shoot automatically each time the Ranger finishes a step. Off = only shoots when Shoot() is called.")]
    public bool shootAfterEveryStep = true;

    [Header("State (shown for debugging)")]
    public string lastHit = "";

    private PlayerMover mover;

    private void Awake()
    {
        mover = GetComponent<PlayerMover>();

        // PlayerMover tells us each time a step ends; shoot then.
        if (shootAfterEveryStep) mover.onStepFinished.AddListener(Shoot);
    }

    /// <summary>Fires one arrow from the Ranger's square in the direction it faces.</summary>
    public void Shoot()
    {
        Vector3Int lastChecked = mover.cell;

        for (int step = 1; step <= range; step++)
        {
            Vector3Int square = mover.cell + new Vector3Int(mover.facing.x * step, mover.facing.y * step, 0);
            lastChecked = square;

            // Walls stop arrows before anything else gets checked.
            if (mover.walls != null && mover.walls.HasTile(square)) break;

            if (CheckSquare(square)) break;
        }

        // Show the arrow path in the Scene view for a moment, so it is easy to debug.
        Vector3 endPosition = mover.grid.GetCellCenterWorld(lastChecked);
        Debug.DrawLine(transform.position, endPosition, Color.yellow, 0.5f);
    }

    // Checks everything on one square. Returns true if the arrow stops here.
    private bool CheckSquare(Vector3Int square)
    {
        List<GridObject> objects = GridObject.FindAll(square);
        foreach (GridObject obj in objects)
        {
            ShootingTarget target = obj as ShootingTarget;
            if (target != null && !target.isHit)
            {
                target.Hit();
                lastHit = target.name;
                return true;
            }

            Monster monster = obj as Monster;
            if (monster != null && monster.isFlying)
            {
                monster.Defeat();
                lastHit = monster.name;
                return true;
            }

            // Anything solid (boulders, doors, ...) stops the arrow without being hit.
            if (obj.blocksMovement) return true;
        }
        return false;
    }
}
