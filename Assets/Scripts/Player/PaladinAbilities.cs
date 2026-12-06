using UnityEngine;

/// <summary>
/// Paladin (melee). The CHARACTER checks the square and acts on the object:
/// the objects stay passive. The Paladin pushes boulders and defeats ground monsters
/// when it steps into them.
/// </summary>
public class PaladinAbilities : CharacterAbility
{
    [Header("Paladin abilities")]
    [Tooltip("Pushes a boulder one square further when stepping into it.")]
    public bool canPushBoulders = true;
    [Tooltip("Defeats monsters that list this character's tag when stepping into them.")]
    public bool canDefeatGroundMonsters = true;

    [Header("Events")]
    [Tooltip("Fires when the Paladin lands on an event square.")]
    public UnityEngine.Events.UnityEvent onEventSquare;
    [Tooltip("The last ability used. Shown for debugging.")]
    public string lastAction;

    public override void BeforeEnter(Vector3Int square, Vector2Int direction)
    {
        // Check everything on the square we are about to step onto.
        foreach (GridObject obj in GridObject.FindAll(square))
        {
            Boulder boulder = obj as Boulder;
            if (boulder != null && canPushBoulders)
            {
                // Push the boulder one square further in the direction we walked.
                // The boulder checks whether that square is free.
                Vector3Int target = square + new Vector3Int(direction.x, direction.y, 0);
                bool moved = boulder.TryPushTo(target);
                lastAction = moved ? "Paladin pushed boulder to " + target : "Paladin's push was blocked at " + square;
            }

            // The monster itself says which characters defeat it by touch (its Defeated On Contact By tags).
            Monster monster = obj as Monster;
            if (monster != null && canDefeatGroundMonsters && !monster.isDefeated && monster.IsDefeatedByTag(gameObject.tag))
            {
                monster.Defeat();
                lastAction = "Paladin defeated monster at " + square;
            }
        }
    }

    public override void OnEventSquare(EventSquare square)
    {
        onEventSquare.Invoke();
        // Paladin's special event-square action goes here (not decided yet).
        lastAction = "Paladin reached an event square";
        Debug.Log(lastAction);
    }
}
