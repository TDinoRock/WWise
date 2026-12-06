using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A floor plate that is pressed while a character or a boulder sits on it, and released when
/// they leave. Hook onPressed / onReleased to a PuzzleCounter's Add / Remove.
/// </summary>
public class PressurePlate : GridObject
{
    [Header("Plate")]
    [Tooltip("A character standing on the plate presses it. Flying characters (the fairy) are too light.")]
    public bool countsPlayers = true;
    [Tooltip("A boulder sitting on the plate presses it.")]
    public bool countsBoulders = true;
    [Tooltip("Sprite while pressed. Empty = leave the sprite alone.")]
    public Sprite pressedSprite;
    [Tooltip("Sprite while released. Empty = the sprite the plate started with.")]
    public Sprite releasedSprite;

    [Header("Events")]
    [Tooltip("Fires when the plate becomes pressed.")]
    public UnityEvent onPressed = new UnityEvent();
    [Tooltip("Fires when the plate becomes released.")]
    public UnityEvent onReleased = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool isPressed;

    protected override void Awake()
    {
        base.Awake();
        blocksMovement = false; // things must be able to roll or walk onto it

        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null && releasedSprite == null) releasedSprite = sprite.sprite;
    }

    private void Update()
    {
        bool nowPressed = SomethingOnPlate();
        if (nowPressed == isPressed) return;

        isPressed = nowPressed;
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            if (isPressed && pressedSprite != null) sprite.sprite = pressedSprite;
            if (!isPressed && releasedSprite != null) sprite.sprite = releasedSprite;
        }

        if (isPressed) onPressed.Invoke();
        else onReleased.Invoke();
    }

    private bool SomethingOnPlate()
    {
        Vector3Int here = Cell;

        if (countsPlayers)
        {
            foreach (PlayerMover mover in PlayerMover.FindAllAt(here))
            {
                // A mover's cell changes when its step STARTS, so wait until it has arrived.
                if (!mover.isMoving && !mover.canCrossPits) return true;
            }
        }

        if (countsBoulders)
        {
            foreach (GridObject obj in GridObject.FindAll(here))
            {
                if (obj is Boulder) return true;
            }
        }
        return false;
    }
}
