using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A floor button. Anyone can walk onto it (it is never a blocker).
/// The character's ability script (e.g. WizardAbilities) calls Activate() when it steps on.
/// If staysActive is off, the same script calls Deactivate() when it steps off.
/// Pressing it fires onActivated, which is where doors and other puzzle parts get hooked up.
/// </summary>
public class MagicButton : GridObject
{
    [Header("Button")]
    [Tooltip("Once pressed it stays pressed. Off = the character calls Deactivate() when it steps off, so the button pops back up.")]
    public bool staysActive = true;

    [Tooltip("Seconds it stays pressed before popping back up by itself. 0 = use Stays Active instead. Can be pressed again afterwards.")]
    [Min(0f)] public float activeSeconds = 0f;

    [Tooltip("Tint of the button sprite while it is pressed.")]
    public Color activeColor = Color.cyan;

    [Tooltip("Sprite shown while pressed. Empty = only the tint changes.")]
    public Sprite activeSprite;

    [Header("Events")]
    [Tooltip("Fires each time the button is pressed. Hook doors and other objects here.")]
    public UnityEvent onActivated = new UnityEvent();

    [Header("State (shown for debugging)")]
    public bool isActive;
    [Tooltip("Seconds left until an Active Seconds button pops up.")]
    public float activeTimer;

    // The sprite's normal look, so we can put it back when the button pops up.
    private Color normalColor = Color.white;
    private Sprite normalSprite;

    protected override void Awake()
    {
        base.Awake();
        // Buttons must be walkable, because stepping onto them is how they are pressed.
        blocksMovement = false;

        SpriteRenderer sprite = GetComponent<SpriteRenderer>();
        if (sprite != null)
        {
            normalColor = sprite.color;
            normalSprite = sprite.sprite;
        }
    }

    private void Update()
    {
        // Timed buttons pop back up on their own.
        if (isActive && activeTimer > 0f)
        {
            activeTimer -= Time.deltaTime;
            if (activeTimer <= 0f) Deactivate();
        }
    }

    /// <summary>Called by a character's ability when it steps on. Presses the button. Ignored if already pressed.</summary>
    public void Activate()
    {
        if (isActive) return;

        isActive = true;
        // A button that doesn't stay pressed pops back up after Active Seconds (1 s if left at 0),
        // so timed puzzles can always be retried.
        activeTimer = staysActive ? 0f : (activeSeconds > 0f ? activeSeconds : 1f);
        SetLook(activeColor, activeSprite);
        onActivated.Invoke();
    }

    /// <summary>Called by a character's ability when it steps off a pop-up button. Resets it to the up look.</summary>
    public void Deactivate()
    {
        isActive = false;
        activeTimer = 0f;
        SetLook(normalColor, normalSprite);
    }

    // A null sprite leaves the current sprite alone.
    private void SetLook(Color color, Sprite sprite)
    {
        SpriteRenderer renderer2d = GetComponent<SpriteRenderer>();
        if (renderer2d == null) return;
        renderer2d.color = color;
        if (sprite != null) renderer2d.sprite = sprite;
    }
}
