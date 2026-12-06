using UnityEngine;
using GameAudio;

/// <summary>
/// Ranger (ranged). The CHARACTER acts on the objects: the objects stay passive.
/// The Ranger shoots a visible Arrow along its facing direction. The Arrow script flies it
/// square by square and decides what it hits.
/// </summary>
public class RangerAbilities : CharacterAbility
{
    [Header("Ranger abilities")]
    [Tooltip("How many squares the arrow flies before it runs out.")]
    public int range = 10;
    [Tooltip("Shoots an arrow automatically when the Ranger lands on an event square.")]
    public bool shootOnEventSquares = true;
    [Tooltip("Minimum seconds between two shots, so the arrow can't be spammed.")]
    public float shootCooldown = 0.5f;

    [Header("Arrow")]
    [Tooltip("Picture of the arrow.")]
    public Sprite arrowSprite;
    [Tooltip("How fast the arrow flies, in squares per second.")]
    public float arrowSquaresPerSecond = 12f;
    [Tooltip("Sorting layer for the arrow's sprite (must exist in Project Settings > Tags and Layers).")]
    public string arrowSortingLayer = "Default";
    [Tooltip("Sorting order inside that layer. Higher draws on top.")]
    public int arrowSortingOrder = 10;
    [Tooltip("Degrees added so the picture points along the flight. -90 if the art points up, 0 if it points right.")]
    public float arrowAngleOffset = -90f;

    [Header("Sounds (optional)")]
    [Tooltip("Played when an arrow is fired.")]
    public RoutedSound shootSound;
    [Tooltip("Played when an arrow hits a target or monster.")]
    public RoutedSound hitSound;

    [Header("Events")]
    [Tooltip("Fires when the Ranger lands on an event square.")]
    public UnityEngine.Events.UnityEvent onEventSquare;
    [Tooltip("The last ability used. Shown for debugging.")]
    public string lastAction;

    [Header("State (shown for debugging)")]
    [Tooltip("Time.time when the Ranger may shoot again.")]
    public float nextShootTime;

    public override void OnEventSquare(EventSquare square)
    {
        onEventSquare.Invoke();
        if (shootOnEventSquares)
        {
            Shoot();
        }
    }

    /// <summary>Fires an arrow from the Ranger's square along its facing.</summary>
    public void Shoot()
    {
        if (Time.time < nextShootTime) return;
        nextShootTime = Time.time + shootCooldown;

        // The arrow is a plain GameObject made on the fly, so no prefab is needed.
        GameObject arrowObject = new GameObject("Arrow");
        Vector3 start = mover.grid.GetCellCenterWorld(mover.cell);
        start.z = transform.position.z;
        arrowObject.transform.position = start;

        // Rotate to face the flight direction.
        float angle = Mathf.Atan2(mover.facing.y, mover.facing.x) * Mathf.Rad2Deg + arrowAngleOffset;
        arrowObject.transform.rotation = Quaternion.Euler(0f, 0f, angle);

        SpriteRenderer sprite = arrowObject.AddComponent<SpriteRenderer>();
        sprite.sprite = arrowSprite;
        sprite.sortingLayerName = arrowSortingLayer;
        sprite.sortingOrder = arrowSortingOrder;

        Arrow arrow = arrowObject.AddComponent<Arrow>();
        arrow.owner = this;
        arrow.direction = mover.facing;
        arrow.cell = mover.cell;
        arrow.squaresLeft = range;
        arrow.secondsPerSquare = 1f / Mathf.Max(0.01f, arrowSquaresPerSecond);

        lastAction = "Ranger shot an arrow";
        if (shootSound != null) shootSound.Play();
    }

    /// <summary>Called by the Arrow when it hits something.</summary>
    public void PlayHitSound()
    {
        if (hitSound != null) hitSound.Play();
    }
}
