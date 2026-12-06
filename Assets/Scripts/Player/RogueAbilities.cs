using UnityEngine;

/// <summary>
/// Rogue (melee). The CHARACTER checks the square and acts on the object:
/// the objects stay passive. The Rogue unlocks locks when stepping into them
/// and opens chests once it is standing on them.
/// </summary>
public class RogueAbilities : CharacterAbility
{
    [Header("Rogue abilities")]
    [Tooltip("Unlocks a lock when stepping into it.")]
    public bool canUnlockLocks = true;
    [Tooltip("Opens a chest when standing on it.")]
    public bool canOpenChests = true;

    [Header("Events")]
    [Tooltip("Fires when the Rogue lands on an event square.")]
    public UnityEngine.Events.UnityEvent onEventSquare;
    [Tooltip("The last ability used. Shown for debugging.")]
    public string lastAction;

    public override void BeforeEnter(Vector3Int square, Vector2Int direction)
    {
        // Unlock before the step, so the Rogue can walk through the lock's square.
        foreach (GridObject obj in GridObject.FindAll(square))
        {
            Lock doorLock = obj as Lock;
            if (doorLock != null && canUnlockLocks && doorLock.isLocked)
            {
                if (doorLock.needsKey && !SpendKey(doorLock.keyName))
                {
                    doorLock.NeedKey();
                    lastAction = "Lock needs a key";
                    continue;
                }
                doorLock.Unlock();
                lastAction = "Rogue unlocked a lock at " + square;
            }
        }
    }

    public override void AfterArrive(Vector3Int square)
    {
        // Open after arriving, because the Rogue has to stand on the chest's square.
        foreach (GridObject obj in GridObject.FindAll(square))
        {
            Chest chest = obj as Chest;
            if (chest != null && canOpenChests && !chest.isOpen)
            {
                if (chest.needsKey && !SpendKey(chest.keyName))
                {
                    chest.onNeedKey.Invoke();
                    lastAction = "Chest needs a key";
                    continue;
                }
                chest.Open();
                lastAction = "Rogue opened a chest at " + square;
            }
        }
    }

    // Uses up a matching key from this Rogue's KeyCarrier. False if none (or no carrier).
    private bool SpendKey(string keyName)
    {
        KeyCarrier carrier = GetComponent<KeyCarrier>();
        if (carrier == null) return false;
        return carrier.UseKey(keyName);
    }

    public override void OnEventSquare(EventSquare square)
    {
        onEventSquare.Invoke();
        // Rogue's special event-square action goes here (not decided yet).
        lastAction = "Rogue reached an event square";
        Debug.Log(lastAction);
    }
}
