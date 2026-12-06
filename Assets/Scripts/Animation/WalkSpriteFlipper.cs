using UnityEngine;

/// <summary>
/// Walking animation for a grid character. While the PlayerMover is moving, it flips through
/// the walk sprites for the direction the character faces (example: FungleFront1, FungleFront2).
/// When the character stops, it shows that direction's standing sprite.
///
/// Only the Front sprites are needed. Any direction left empty uses the Front sprites instead,
/// so Back / Left / Right can be added later when the art exists.
/// Tip: turn off "Rotate To Face" on the PlayerMover, or the whole sprite will spin when turning.
/// </summary>
public class WalkSpriteFlipper : MonoBehaviour
{
    [Tooltip("The SpriteRenderer whose picture is changed. Left empty = the one on this GameObject.")]
    public SpriteRenderer spriteRenderer;

    [Tooltip("The character's PlayerMover. Left empty = the one on this GameObject or its parent.")]
    public PlayerMover mover;

    [Tooltip("How long each walk sprite stays on screen, in seconds. Smaller = faster steps.")]
    [Min(0.01f)]
    public float secondsPerSprite = 0.15f;

    [Tooltip("How long the character must stay still before the standing sprite shows, in seconds.")]
    [Min(0f)]
    public float secondsBeforeStanding = 0.1f;

    [Header("Facing down (towards the camera)")]
    [Tooltip("Walk sprites in order. Example: FungleFront1, FungleFront2.")]
    public Sprite[] frontWalk;
    [Tooltip("Sprite shown when standing still. Left empty = the first walk sprite.")]
    public Sprite frontStanding;

    [Header("Facing up (away from the camera), optional")]
    public Sprite[] backWalk;
    public Sprite backStanding;

    [Header("Facing left, optional")]
    public Sprite[] leftWalk;
    public Sprite leftStanding;

    [Header("Facing right, optional")]
    public Sprite[] rightWalk;
    public Sprite rightStanding;

    [Header("Read only (for watching in Play mode)")]
    [Tooltip("Which walk sprite is showing (0 = first).")]
    public int currentIndex;
    [Tooltip("Seconds since the sprite last changed.")]
    public float timer;
    [Tooltip("Seconds the character has been standing still.")]
    public float stoppedTimer = 999f;
    [Tooltip("True while the standing sprite is showing.")]
    public bool isStanding;

    private void Start()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (mover == null)
        {
            mover = GetComponentInParent<PlayerMover>();
        }
    }

    private void Update()
    {
        if (spriteRenderer == null || mover == null)
        {
            return;
        }

        Sprite[] walk = GetWalkSprites();
        if (walk == null || walk.Length == 0)
        {
            return;
        }

        // Holding a direction makes many short steps in a row. Wait a moment before counting
        // the character as stopped, so the walk doesn't flash the standing sprite between steps.
        if (mover.isMoving)
        {
            stoppedTimer = 0f;
        }
        else
        {
            stoppedTimer += Time.deltaTime;
        }

        if (stoppedTimer >= secondsBeforeStanding)
        {
            // Just stopped: show the standing sprite once and start the walk from the first sprite next time.
            // Only on the change to standing, so a talk SpriteFlipper on the same renderer can
            // flip Neutral/Talk while the character stands still.
            if (!isStanding)
            {
                isStanding = true;
                spriteRenderer.sprite = GetStandingSprite(walk);
                currentIndex = 0;
                timer = 0f;
            }
            return;
        }

        isStanding = false;

        // Walking: change to the next walk sprite every secondsPerSprite
        timer += Time.deltaTime;
        if (timer >= secondsPerSprite)
        {
            timer = 0f;
            currentIndex++;
        }

        if (currentIndex >= walk.Length)
        {
            currentIndex = 0;
        }

        spriteRenderer.sprite = walk[currentIndex];
    }

    // Picks the walk sprites for the way the character faces; empty directions use the front ones
    private Sprite[] GetWalkSprites()
    {
        Sprite[] chosen = frontWalk;

        if (mover.facing == Vector2Int.up)
        {
            chosen = backWalk;
        }
        else if (mover.facing == Vector2Int.left)
        {
            chosen = leftWalk;
        }
        else if (mover.facing == Vector2Int.right)
        {
            chosen = rightWalk;
        }

        if (chosen == null || chosen.Length == 0)
        {
            chosen = frontWalk;
        }

        return chosen;
    }

    // Picks the standing sprite that goes with the walk sprites in use
    private Sprite GetStandingSprite(Sprite[] walk)
    {
        Sprite standing = frontStanding;

        if (walk == backWalk)
        {
            standing = backStanding;
        }
        else if (walk == leftWalk)
        {
            standing = leftStanding;
        }
        else if (walk == rightWalk)
        {
            standing = rightStanding;
        }

        // No standing sprite set for this direction: use the first walk sprite
        if (standing == null)
        {
            standing = walk[0];
        }

        return standing;
    }
}
