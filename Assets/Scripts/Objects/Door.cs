using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A door that puzzles open. Closed doors block movement; open doors let everyone through.
/// Puzzle parts (buttons, targets, locks) call Open() or OpenFor() through their UnityEvents.
/// A door can close again (Close / OpenFor) but only when nothing is standing in the doorway.
/// </summary>
public class Door : GridObject
{
    [Header("Door")]
    [Tooltip("Sprite to swap to when the door opens. Leave empty to hide the door's sprite instead.")]
    public Sprite openSprite;
    [Tooltip("Sprite shown while closed. Saved automatically from the door's sprite at start; used to restore it after closing.")]
    public Sprite closedSprite;

    [Header("Events")]
    [Tooltip("Fires once, when the door opens.")]
    public UnityEvent onOpened = new UnityEvent();
    [Tooltip("Fires each time the door closes again.")]
    public UnityEvent onClosed = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool isOpen;
    [Tooltip("The door wants to close but something is in the doorway; it keeps trying each frame.")]
    public bool closePending;
    [Tooltip("Seconds left before an OpenFor door starts closing. 0 = no timer running.")]
    public float closeTimer;
    [Tooltip("True after Open() (not OpenFor): the door stays open until Close() is called.")]
    public bool openForGood;

    protected override void Awake()
    {
        base.Awake();
        // Starts solid unless it was set to open in the Inspector.
        blocksMovement = !isOpen;

        // Remember the closed look so Close() can restore it.
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null && closedSprite == null && !isOpen) closedSprite = sprite.sprite;
    }

    private void Update()
    {
        // Count down an OpenFor timer, then ask to close.
        if (closeTimer > 0f)
        {
            closeTimer -= Time.deltaTime;
            if (closeTimer <= 0f)
            {
                closeTimer = 0f;
                closePending = true;
            }
        }

        // Keep trying until the doorway is clear, so the door never closes on someone.
        if (closePending) TryCloseNow();
    }

    /// <summary>Opens the door. Does nothing if it is already open.</summary>
    public void Open()
    {
        // Opened for good: cancel any timer, so a later OpenFor can't close it again.
        openForGood = true;
        closeTimer = 0f;
        OpenNow();
    }

    private void OpenNow()
    {
        // A fresh open cancels any close that was waiting.
        closePending = false;
        if (isOpen) return;

        isOpen = true;
        blocksMovement = false;

        // Show the open sprite if we have one, otherwise just hide the closed door.
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            if (openSprite != null) sprite.sprite = openSprite;
            else sprite.enabled = false;
        }

        onOpened.Invoke();
    }

    /// <summary>Opens the door, then closes it after the given seconds. Calling again restarts the timer.</summary>
    public void OpenFor(float seconds)
    {
        if (isOpen && openForGood) return; // already solved for good
        OpenNow();
        closeTimer = seconds;
    }

    /// <summary>Closes the door. If something is in the doorway it keeps trying each frame until clear.</summary>
    public void Close()
    {
        openForGood = false;
        closeTimer = 0f;
        if (!isOpen)
        {
            closePending = false;
            return;
        }
        closePending = true;
        TryCloseNow();
    }

    private void TryCloseNow()
    {
        if (DoorwayBlocked()) return;

        closePending = false;
        isOpen = false;
        blocksMovement = true;

        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sprite.enabled = true;
            if (closedSprite != null) sprite.sprite = closedSprite;
        }

        onClosed.Invoke();
    }

    // True if a character, a boulder or any other blocking object is on the door's square.
    private bool DoorwayBlocked()
    {
        Vector3Int here = Cell;
        if (PlayerMover.FindAt(here) != null) return true;

        foreach (GridObject obj in GridObject.FindAll(here))
        {
            if (obj == this) continue;
            if (obj is Boulder || obj.blocksMovement) return true;
        }
        return false;
    }
}
