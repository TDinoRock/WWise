using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A torch on one grid square. It starts dark and lights once the fairy has hovered over it
/// long enough. Once lit it stays lit. The light itself is a GameLight on this object or a child.
/// </summary>
public class Torch : MonoBehaviour
{
    [Tooltip("The level Grid, used to know which square this torch is on.")]
    public Grid grid;
    [Tooltip("Seconds the fairy must hover over the torch to light it.")]
    [Min(0f)] public float secondsToLight = 3f;
    [Tooltip("Only objects with this tag can light the torch.")]
    public string lighterTag = "Fairy";
    [Tooltip("The torch's light. Found automatically on this object or a child if left empty.")]
    public GameLight torchLight;

    [Tooltip("Sprite while dark. Empty = leave the sprite alone.")]
    public Sprite unlitSprite;
    [Tooltip("Sprite once lit. Empty = leave the sprite alone.")]
    public Sprite litSprite;

    [Header("State (shown for debugging)")]
    public bool isLit;
    [Range(0f, 1f)] public float progress;

    [Tooltip("Fires once when the torch lights (hook puzzle doors etc. here).")]
    public UnityEvent onLit = new UnityEvent();

    private float hoverTime;

    /// <summary>The grid square the torch is on.</summary>
    public Vector3Int Cell => grid.WorldToCell(transform.position);

    private void Awake()
    {
        if (torchLight == null) torchLight = GetComponentInChildren<GameLight>(true);
        if (grid == null) grid = FindAnyObjectByType<Grid>(); // placed from a prefab
    }

    private void Start()
    {
        // Game rule: only the fairy lights torches, so every torch starts unlit. Once lit it stays lit
        // (nothing ever puts a torch out).
        isLit = false;
        ShowSprite();

        // Dark until the fairy lights it.
        if (torchLight != null)
        {
            torchLight.lightOn = isLit;
            torchLight.brightness = isLit ? 1f : 0f; // start there instead of fading
        }
    }

    /// <summary>Called every frame something hovers over the torch. Only the right tag counts.</summary>
    public void Hover(GameObject who, float deltaTime)
    {
        if (isLit || !who.CompareTag(lighterTag)) return;

        hoverTime += deltaTime;
        progress = secondsToLight > 0f ? Mathf.Clamp01(hoverTime / secondsToLight) : 1f;
        if (progress >= 1f) Light();
    }

    // Swaps the sprite to match the lit state (only the sprites that were given).
    private void ShowSprite()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr == null) return;
        if (isLit && litSprite != null) sr.sprite = litSprite;
        if (!isLit && unlitSprite != null) sr.sprite = unlitSprite;
    }

    public void Light()
    {
        if (isLit) return;
        isLit = true;
        progress = 1f;
        ShowSprite();
        if (torchLight != null) torchLight.TurnOn();
        onLit.Invoke();
    }
}
