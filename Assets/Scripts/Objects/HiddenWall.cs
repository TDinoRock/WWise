using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Looks and acts like a wall until it is revealed.
/// The character's ability script (e.g. WizardAbilities) calls Reveal() when it steps into the wall.
/// Revealing dissolves it: it stops blocking and its picture and shadows go away.
/// </summary>
public class HiddenWall : GridObject
{
    [Header("Hidden wall")]
    [Tooltip("This wall's shadow caster. Keep it as a child of the Walls tilemap so its shadow merges with the real walls " +
             "(the Walls tilemap's Composite Shadow Caster 2D combines all child casters into one shadow). Switched off when revealed.")]
    public ShadowCaster2D shadowCaster;

    [Header("Events")]
    [Tooltip("Fires once, when the wall is revealed. Hook doors or effects here.")]
    public UnityEvent onRevealed = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool isRevealed;

    protected override void Awake()
    {
        base.Awake();
        // Acts like a wall until it is revealed, for walkers and flyers alike.
        blocksMovement = true;
        blocksFlyers = true;
    }

    /// <summary>Called by a character's ability. Dissolves the wall: it stops blocking and its picture and shadows are hidden.</summary>
    public void Reveal()
    {
        isRevealed = true;
        blocksMovement = false;
        blocksFlyers = false;

        // Hide the picture and the shadow casters so light passes through where the wall was.
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null) sprite.enabled = false;

        if (shadowCaster != null) shadowCaster.enabled = false;

        // Also any caster still sitting under this object (older setup).
        ShadowCaster2D[] casters = GetComponentsInChildren<ShadowCaster2D>(true);
        foreach (ShadowCaster2D caster in casters)
        {
            caster.enabled = false;
        }

        onRevealed.Invoke();
    }
}
