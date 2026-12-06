using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A generic event square. It does nothing by itself: when a character arrives on it, the
/// CHARACTER notices and does its own special action (e.g. the Ranger fires its arrow).
/// The square also fires On Triggered, so doors or effects can be hooked up in the Inspector.
///
/// The fairy can mark it: a glowing outline appears and stays for the rest of the room.
/// </summary>
public class EventSquare : GridObject
{
    [Header("Marking")]
    [Tooltip("Glowing outline shown once the fairy marks this square. Hidden until then.")]
    public SpriteRenderer outline;

    [Header("Events")]
    [Tooltip("Fires each time a character arrives on this square.")]
    public UnityEvent onTriggered = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool isMarked;
    [Tooltip("Name of the last character that arrived here.")]
    public string lastVisitor = "";

    protected override void Awake()
    {
        base.Awake();
        blocksMovement = false; // characters walk onto it
        if (outline != null) outline.enabled = isMarked;
    }

    /// <summary>Called by the fairy. The outline stays on for the rest of the room.</summary>
    public void Mark()
    {
        isMarked = true;
        if (outline != null) outline.enabled = true;
    }

    /// <summary>Called by a character that just arrived here.</summary>
    public void Trigger(GameObject who)
    {
        lastVisitor = who.name;
        onTriggered.Invoke();
    }
}
