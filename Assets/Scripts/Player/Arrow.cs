using UnityEngine;

/// <summary>
/// A flying arrow, created at runtime by RangerAbilities.Shoot().
/// It slides from square to square so players can SEE the shot, and checks each square it enters.
/// The Ranger fills in the public fields right after creating it; nothing here is set up by hand.
/// </summary>
public class Arrow : MonoBehaviour
{
    [Header("Set by the Ranger when the arrow is created")]
    [Tooltip("The Ranger that fired this arrow (its lastAction text and sounds are used).")]
    public RangerAbilities owner;
    [Tooltip("Direction of flight, one of up/down/left/right.")]
    public Vector2Int direction = Vector2Int.up;
    [Tooltip("Squares the arrow can still fly before it runs out.")]
    public int squaresLeft = 10;
    [Tooltip("Seconds to cross one square (1 / squares per second).")]
    public float secondsPerSquare = 0.083f;

    [Header("State (shown for debugging)")]
    [Tooltip("The square the arrow is on (or flying towards).")]
    public Vector3Int cell;
    public bool isMoving;

    private Vector3 stepFrom;
    private Vector3 stepTo;
    private float stepTimer;

    private void Update()
    {
        if (owner == null || owner.mover == null) { Destroy(gameObject); return; }

        if (isMoving)
        {
            // Slide smoothly towards the next square.
            stepTimer += Time.deltaTime;
            float t = Mathf.Clamp01(stepTimer / secondsPerSquare);
            transform.position = Vector3.Lerp(stepFrom, stepTo, t);
            if (t >= 1f)
            {
                isMoving = false;
                ArrivedOnSquare();
            }
            return;
        }

        if (squaresLeft <= 0)
        {
            Finish("Ranger shot ran out of range");
            return;
        }

        Vector3Int next = cell + new Vector3Int(direction.x, direction.y, 0);

        // A wall stops the arrow before it enters the wall's square. Pits are ignored: arrows fly over them.
        if (owner.mover.walls != null && owner.mover.walls.HasTile(next))
        {
            Finish("Ranger shot stopped by a wall at " + next);
            return;
        }

        cell = next;
        squaresLeft--;
        stepFrom = transform.position;
        stepTo = owner.mover.grid.GetCellCenterWorld(next);
        stepTo.z = stepFrom.z; // keep our own z so 2D sorting isn't affected
        stepTimer = 0f;
        isMoving = true;
    }

    // Checks everything on the square the arrow just reached.
    private void ArrivedOnSquare()
    {
        foreach (GridObject obj in GridObject.FindAll(cell))
        {
            // An unhit target is hit and ends the flight.
            ShootingTarget target = obj as ShootingTarget;
            if (target != null && !target.isHit)
            {
                target.Hit();
                owner.PlayHitSound();
                Finish("Ranger hit a shooting target at " + cell);
                return;
            }

            // Monsters that arrows can defeat (bats, imps). Check this BEFORE "blocks" so they aren't just a wall.
            Monster monster = obj as Monster;
            if (monster != null && monster.arrowCanDefeat && !monster.isDefeated)
            {
                monster.Defeat();
                owner.PlayHitSound();
                Finish("Ranger defeated " + monster.name + " at " + cell);
                return;
            }

            // Any other solid object stops the arrow without being changed.
            if (obj.blocksMovement)
            {
                Finish("Ranger shot stopped by " + obj.name + " at " + cell);
                return;
            }
        }
    }

    private void Finish(string message)
    {
        owner.lastAction = message;
        Debug.Log(message);
        Destroy(gameObject);
    }
}
