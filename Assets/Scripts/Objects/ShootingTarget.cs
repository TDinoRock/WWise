using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A solid target that arrows hit. The first hit tints it and fires onHit,
/// which is where doors and other puzzle parts get hooked up.
/// It can reset itself after a while (Reset After Seconds) so timed puzzles can be repeated.
/// The Ranger's arrow calls Hit() on the target it strikes.
/// </summary>
public class ShootingTarget : GridObject
{
    [Header("Target")]
    [Tooltip("Colour the target turns when it is hit.")]
    public Color hitColor = Color.green;
    [Tooltip("Sprite shown while hit. Empty = only the tint changes.")]
    public Sprite hitSprite;
    [Tooltip("Seconds after a hit before the target resets and can be hit again. 0 = stays hit forever.")]
    [Min(0f)] public float resetAfterSeconds = 0f;

    [Header("Events")]
    [Tooltip("Fires on each hit that counts (once, unless it resets). Hook doors and other objects here.")]
    public UnityEvent onHit = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool isHit;
    [Tooltip("Seconds left until the target resets.")]
    public float resetTimer;

    // blocksMovement is already true by default in GridObject, so the target stays solid.

    private Color normalColor = Color.white;
    private Sprite normalSprite;

    protected override void Awake()
    {
        base.Awake();
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            normalColor = sprite.color;
            normalSprite = sprite.sprite;
        }
    }

    private void Update()
    {
        if (isHit && resetTimer > 0f)
        {
            resetTimer -= Time.deltaTime;
            if (resetTimer <= 0f) ResetTarget();
        }
    }

    /// <summary>Called by an arrow. Ignored while already hit, so onHit only fires once per reset.</summary>
    public void Hit()
    {
        if (isHit) return;

        isHit = true;
        resetTimer = resetAfterSeconds;
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sprite.color = hitColor;
            if (hitSprite != null) sprite.sprite = hitSprite;
        }

        onHit.Invoke();
    }

    /// <summary>Puts the target back to its normal look so it can be hit again.</summary>
    public void ResetTarget()
    {
        isHit = false;
        resetTimer = 0f;
        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            sprite.color = normalColor;
            sprite.sprite = normalSprite;
        }
    }
}
