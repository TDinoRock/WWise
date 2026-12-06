using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Counts puzzle parts (pressure plates, buttons, targets) and fires onComplete when enough are done.
/// Hook each part's event to Add() (and a plate's onReleased to Remove()), and onComplete to a door.
/// </summary>
public class PuzzleCounter : MonoBehaviour
{
    [Tooltip("How many Add() calls are needed to complete the puzzle.")]
    [Min(1)] public int required = 4;

    [Header("State (shown for debugging)")]
    public int count;
    public bool isComplete;

    [Header("Events")]
    [Tooltip("Fires when the count reaches Required.")]
    public UnityEvent onComplete = new UnityEvent();
    [Tooltip("Fires if the puzzle was complete and Remove() dropped it below Required again.")]
    public UnityEvent onUncomplete = new UnityEvent();
    [Tooltip("Fires with the new count whenever it changes.")]
    public UnityEvent<int> onCountChanged = new UnityEvent<int>();

    // Sources already counted by AddOnce, so one button/target/monster can never count twice.
    private readonly System.Collections.Generic.List<Object> countedSources = new System.Collections.Generic.List<Object>();

    /// <summary>
    /// One more part done, counted only the first time for this source (e.g. a seal's button).
    /// Wire it with the source object as the argument. Use this for "one per character" seals.
    /// </summary>
    public void AddOnce(Object source)
    {
        if (source != null)
        {
            if (countedSources.Contains(source)) return;
            countedSources.Add(source);
        }
        Add();
    }

    /// <summary>One more part done. Keeps counting past Required so a later Remove can't undo a real solve.</summary>
    public void Add()
    {
        count++;
        onCountChanged.Invoke(count);

        if (!isComplete && count >= required)
        {
            isComplete = true;
            onComplete.Invoke();
        }
    }

    /// <summary>One part undone (a plate released). Never goes below 0.</summary>
    public void Remove()
    {
        if (count <= 0) return;

        count--;
        onCountChanged.Invoke(count);

        if (isComplete && count < required)
        {
            isComplete = false;
            onUncomplete.Invoke();
        }
    }

    /// <summary>Back to zero and not complete (no events except the count change).</summary>
    public void ResetCounter()
    {
        count = 0;
        isComplete = false;
        countedSources.Clear();
        onCountChanged.Invoke(count);
    }
}
