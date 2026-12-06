using UnityEngine;

/// <summary>
/// Wizard (ranged). The CHARACTER checks the square and acts on the object:
/// the objects stay passive. The Wizard reveals hidden walls when stepping into them
/// and presses magic buttons once it is standing on them.
/// </summary>
public class WizardAbilities : CharacterAbility
{
    [Header("Wizard abilities")]
    [Tooltip("Reveals a hidden wall when stepping into it.")]
    public bool canRevealHiddenWalls = true;
    [Tooltip("Activates a magic button when standing on it.")]
    public bool canActivateMagicButtons = true;

    [Header("Events")]
    [Tooltip("Fires when the Wizard lands on an event square.")]
    public UnityEngine.Events.UnityEvent onEventSquare;
    [Tooltip("The last ability used. Shown for debugging.")]
    public string lastAction;

    public override void BeforeEnter(Vector3Int square, Vector2Int direction)
    {
        // Reveal before the step, so the wall is gone when the Wizard tries to pass it.
        foreach (GridObject obj in GridObject.FindAll(square))
        {
            HiddenWall hiddenWall = obj as HiddenWall;
            if (hiddenWall != null && canRevealHiddenWalls && !hiddenWall.isRevealed)
            {
                hiddenWall.Reveal();
                lastAction = "Wizard revealed a hidden wall at " + square;
            }
        }
    }

    public override void AfterArrive(Vector3Int square)
    {
        // Activate after arriving, because the Wizard has to stand on the button.
        foreach (GridObject obj in GridObject.FindAll(square))
        {
            MagicButton button = obj as MagicButton;
            if (button != null && canActivateMagicButtons && !button.isActive)
            {
                button.Activate();
                lastAction = "Wizard activated a magic button at " + square;
            }
        }
    }

    public override void OnEventSquare(EventSquare square)
    {
        onEventSquare.Invoke();
        // Wizard's special event-square action goes here (not decided yet).
        lastAction = "Wizard reached an event square";
        Debug.Log(lastAction);
    }
}
