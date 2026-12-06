using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A floor square that fires events when a character finishes a step onto it.
/// PlayerMover calls PlayerArrived. Use it for hint lines, reset squares, one-shot switches...
/// </summary>
public class TriggerSquare : GridObject
{
    [Header("Trigger")]
    [Tooltip("Only a character with this tag counts. Empty = any character.")]
    public string onlyTag = "";
    [Tooltip("Fires only the first time.")]
    public bool onlyOnce = false;
    [Tooltip("Optional: stepping here rolls this boulder back to its start (a reset square, so pressure-plate puzzles can't jam).")]
    public Boulder resetBoulder;

    [Header("Events")]
    [Tooltip("Fires with the character that arrived.")]
    public UnityEvent<GameObject> onPlayerArrived = new UnityEvent<GameObject>();
    [Tooltip("Fires every time the square triggers (no arguments, easy to hook up).")]
    public UnityEvent onTriggered = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool hasTriggered;

    protected override void Awake()
    {
        base.Awake();
        blocksMovement = false; // characters walk onto it
    }

    /// <summary>Called by PlayerMover when a character finishes a step on this square.</summary>
    public void PlayerArrived(GameObject who)
    {
        if (onlyOnce && hasTriggered) return;
        if (!string.IsNullOrEmpty(onlyTag) && !who.CompareTag(onlyTag)) return;

        hasTriggered = true;
        if (resetBoulder != null) resetBoulder.TryResetToStart();
        onPlayerArrived.Invoke(who);
        onTriggered.Invoke();
    }
}
