using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A locked door or gate. It blocks everyone while it is locked.
/// The character's ability script (e.g. RogueAbilities) calls Unlock() when it steps into the lock.
/// After that it is a normal walkable square for everyone.
/// </summary>
public class Lock : GridObject
{
    [Header("Settings")]
    [Tooltip("Sprite shown once unlocked. Left empty, the lock is simply hidden instead.")]
    public Sprite unlockedSprite;

    [Tooltip("The Rogue must spend a key to open this lock.")]
    public bool needsKey = true;
    [Tooltip("Name of the key that fits. Empty = any key fits.")]
    public string keyName = "";
    [Tooltip("Seconds between 'need a key' hints, so holding the button doesn't spam them.")]
    [Min(0f)] public float hintCooldown = 1f;

    [Header("State (shown for debugging)")]
    public bool isLocked = true;

    [Header("Events")]
    [Tooltip("Fired once, when the lock is opened.")]
    public UnityEvent onUnlocked = new UnityEvent();

    [Tooltip("Fires when the Rogue tries to open this without the right key (hint line or sound).")]
    public UnityEvent onNeedKey = new UnityEvent();

    private float lastHintTime = -100f;

    /// <summary>Called by the Rogue when it has no fitting key. Rate-limited.</summary>
    public void NeedKey()
    {
        if (Time.time - lastHintTime < hintCooldown) return;
        lastHintTime = Time.time;
        onNeedKey.Invoke();
    }

    protected override void Awake()
    {
        base.Awake();

        // Keep the blocking state in line with whether it starts locked.
        blocksMovement = isLocked;
    }

    /// <summary>Called by a character's ability. Opens the lock permanently. Does nothing if already unlocked.</summary>
    public void Unlock()
    {
        // Already open: do nothing, so onUnlocked only fires once.
        if (!isLocked) return;

        isLocked = false;
        blocksMovement = false;

        // Swap to the open look, or hide the lock if no open sprite was given.
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null)
        {
            if (unlockedSprite != null)
            {
                sr.sprite = unlockedSprite;
            }
            else
            {
                sr.enabled = false;
            }
        }

        onUnlocked.Invoke();
    }
}
