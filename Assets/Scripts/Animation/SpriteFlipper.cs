using UnityEngine;

/// <summary>
/// Flips a SpriteRenderer through a list of sprites, one after another, like a flip-book.
/// Example: FungleNeutral, FungleTalk switching every 0.2 seconds while a character talks.
///
/// Call Play() / Stop() from other scripts or from a UnityEvent (for example a Button's On Click)
/// to start and stop it. When stopped it shows the "stopped sprite".
/// </summary>
public class SpriteFlipper : MonoBehaviour
{
    [Tooltip("The SpriteRenderer whose picture is changed. Left empty = the one on this GameObject.")]
    public SpriteRenderer spriteRenderer;

    [Tooltip("The sprites to flip through, in order. Example: FungleNeutral, FungleTalk.")]
    public Sprite[] sprites;

    [Tooltip("How long each sprite stays on screen, in seconds. Smaller = faster flipping.")]
    [Min(0.01f)]
    public float secondsPerSprite = 0.2f;

    [Tooltip("Start flipping as soon as the game starts.")]
    public bool playOnStart = true;

    [Tooltip("On: go back to the first sprite after the last one. Off: stop on the last sprite.")]
    public bool loop = true;

    [Tooltip("Sprite shown while stopped. Left empty = the first sprite in the list.")]
    public Sprite stoppedSprite;

    [Tooltip("Is it flipping right now? You can tick this in Play mode to test.")]
    public bool isPlaying;

    [Tooltip("Which sprite in the list is showing (0 = first).")]
    public int currentIndex;

    [Tooltip("Seconds since the sprite last changed.")]
    public float timer;

    private void Start()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        if (playOnStart)
        {
            Play();
        }
        else if (!isPlaying)
        {
            // Another script may already have called Play() before this Start (e.g. a speech
            // bubble that just switched this object on); don't cancel that.
            Stop();
        }
    }

    private void Update()
    {
        if (!isPlaying || sprites == null || sprites.Length == 0)
        {
            return;
        }

        // Count up time; when a sprite has been shown long enough, move to the next one
        timer += Time.deltaTime;
        if (timer < secondsPerSprite)
        {
            return;
        }
        timer = 0f;

        currentIndex++;
        if (currentIndex >= sprites.Length)
        {
            if (loop)
            {
                currentIndex = 0;
            }
            else
            {
                // Hold the last sprite and stop
                currentIndex = sprites.Length - 1;
                isPlaying = false;
            }
        }

        ShowSprite(sprites[currentIndex]);
    }

    /// <summary>Starts flipping from the first sprite.</summary>
    public void Play()
    {
        isPlaying = true;
        currentIndex = 0;
        timer = 0f;
        if (sprites != null && sprites.Length > 0)
        {
            ShowSprite(sprites[0]);
        }
    }

    /// <summary>Stops flipping and shows the stopped sprite.</summary>
    public void Stop()
    {
        isPlaying = false;
        timer = 0f;
        if (stoppedSprite != null)
        {
            ShowSprite(stoppedSprite);
        }
        else if (sprites != null && sprites.Length > 0)
        {
            ShowSprite(sprites[0]);
        }
    }

    /// <summary>Changes how fast it flips while the game is running.</summary>
    public void SetSecondsPerSprite(float seconds)
    {
        secondsPerSprite = Mathf.Max(0.01f, seconds);
    }

    private void ShowSprite(Sprite sprite)
    {
        if (spriteRenderer != null && sprite != null)
        {
            spriteRenderer.sprite = sprite;
        }
    }
}
