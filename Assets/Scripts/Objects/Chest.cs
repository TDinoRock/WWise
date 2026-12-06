using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A treasure chest. Anyone can walk over it (it is never a blocker).
/// The character's ability script (e.g. RogueAbilities) calls Open() when it steps onto the chest.
/// Opening adds gold to a shared total, so a menu or the exit can show the score.
/// The level never requires a chest to be opened.
/// </summary>
public class Chest : GridObject
{
    [Header("Settings")]
    [Tooltip("Gold added to the total when this chest is opened.")]
    public int goldInside = 10;
    [Tooltip("Sprite shown once opened. Left empty, the sprite stays the same.")]
    public Sprite openSprite;

    [Tooltip("The Rogue must spend a key to open this chest.")]
    public bool needsKey = false;
    [Tooltip("Name of the key that fits. Empty = any key fits.")]
    public string keyName = "";

    [Header("State (shown for debugging)")]
    public bool isOpen;

    [Header("Events")]
    [Tooltip("Fired once, when the chest is opened.")]
    public UnityEvent onOpened = new UnityEvent();

    [Tooltip("Fires when the Rogue tries to open this without the right key (hint line or sound).")]
    public UnityEvent onNeedKey = new UnityEvent();

    // Gold from every chest added together. Static so any script can read it without finding a chest.
    public static int totalGoldCollected = 0;

    protected override void Awake()
    {
        base.Awake();

        // Anyone may walk onto a chest.
        blocksMovement = false;
    }

    /// <summary>Called by a character's ability. Opens the chest once, adds its gold to the total, and updates its look.</summary>
    public void Open()
    {
        // Already open: do nothing, so the gold is only added once.
        if (isOpen) return;

        isOpen = true;
        totalGoldCollected += goldInside;

        if (openSprite != null)
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.sprite = openSprite;
        }

        onOpened.Invoke();
        Debug.Log("Chest opened: +" + goldInside + " gold. Total gold: " + totalGoldCollected);
    }
}
