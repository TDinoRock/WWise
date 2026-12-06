using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A monster that blocks the way until it is defeated.
/// Who can defeat it, and how, is set here (touch by a character tag, or an arrow);
/// the characters' ability scripts and EnemyMover call Defeat().
/// </summary>
public class Monster : GridObject
{
    [Header("Settings")]
    [Tooltip("Flying monsters (bats) fly over pits and are out of reach of melee unless listed in Defeated On Contact By.")]
    public bool isFlying = false;
    [Tooltip("Tags of characters that defeat this monster just by touching it (e.g. Paladin). Anyone else is sent back. Default: Paladin for ground monsters, nobody for flying ones.")]
    public string[] defeatedOnContactBy;
    [Tooltip("Can a Ranger's arrow defeat it? Default: yes for flying monsters.")]
    public bool arrowCanDefeat = false;
    [Tooltip("Flying monsters kill the Wizard's fairy when they touch it.")]
    public bool killsFairy = true;

    [Header("When defeated")]
    [Tooltip("Picture shown after the monster is defeated (e.g. a dead devil). Empty = vanish at once.")]
    public Sprite defeatedSprite;
    [Tooltip("Seconds the defeated picture stays before the monster disappears.")]
    public float defeatedShowSeconds = 1f;

    [Header("State (shown for debugging)")]
    public bool isDefeated;

    [Header("Events")]
    [Tooltip("Fired once, when the monster is defeated.")]
    public UnityEvent onDefeated = new UnityEvent();

    // Reset runs when the component is added in the editor: fill in the defaults.
    private void Reset()
    {
        SetDefaults();
    }

    protected override void Awake()
    {
        base.Awake();
        // Monsters saved before these fields existed have no array yet: give them the defaults too.
        if (defeatedOnContactBy == null) SetDefaults();
    }

    private void SetDefaults()
    {
        defeatedOnContactBy = isFlying ? new string[0] : new string[] { "Paladin" };
        arrowCanDefeat = isFlying;
    }

    /// <summary>True if a character with this tag defeats the monster by touching it.</summary>
    public bool IsDefeatedByTag(string characterTag)
    {
        if (defeatedOnContactBy == null) return false;
        for (int i = 0; i < defeatedOnContactBy.Length; i++)
        {
            if (defeatedOnContactBy[i] == characterTag) return true;
        }
        return false;
    }

    /// <summary>Marks the monster defeated, shows the defeated picture, then hides it. Safe to call more than once.</summary>
    public void Defeat()
    {
        if (isDefeated) return;

        isDefeated = true;
        // A defeated monster stops blocking the square.
        blocksMovement = false;
        onDefeated.Invoke();

        // Hiding the picture (instead of destroying) keeps the object around for anything that still references it.
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite == null) return;

        if (defeatedSprite != null && defeatedShowSeconds > 0f && gameObject.activeInHierarchy)
        {
            sprite.sprite = defeatedSprite;
            StartCoroutine(HideAfterDelay(sprite));
        }
        else
        {
            sprite.enabled = false;
        }
    }

    private IEnumerator HideAfterDelay(SpriteRenderer sprite)
    {
        yield return new WaitForSeconds(defeatedShowSeconds);
        sprite.enabled = false;
    }
}
