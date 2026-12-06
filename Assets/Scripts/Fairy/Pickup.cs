using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A small item, like a key, that only the fairy can pick up.
/// Once picked up, it follows whoever is holding it (the fairy, or the Wizard after she hands it over).
/// Bigger collectables like gold are a different thing and will be handled separately later.
/// </summary>
public class Pickup : MonoBehaviour
{
    [Tooltip("The level Grid, used to work out which square this item is on.")]
    public Grid grid;

    [Tooltip("Name of this item, used for display and debugging (e.g. Key).")]
    public string itemName = "Key";

    [Tooltip("Only an object with this tag can pick it up. Put the \"FairyPickup\" tag on this GameObject so the fairy can find it.")]
    public string pickableByTag = "Fairy";

    [Tooltip("Where the item floats while carried, relative to whoever holds it.")]
    public Vector3 carryOffset = new Vector3(0f, 0.4f, 0f);

    [Tooltip("Players can pick this up by walking onto it (KeyCarrier). Off = only the fairy can take it.")]
    public bool pickableByPlayers = true;

    [Tooltip("Where the item started (saved automatically). It returns here if the fairy drops it in a pit.")]
    public Vector3 spawnPosition;

    [Header("State (shown for debugging)")]
    public bool isHeld;
    public Transform holder;

    [Tooltip("Fired once when the item is picked up.")]
    public UnityEvent onPickedUp = new UnityEvent();

    private void Awake()
    {
        // Saved in world space before anyone carries it.
        spawnPosition = transform.position;
        if (grid == null) grid = FindAnyObjectByType<Grid>(); // placed from a prefab
    }

    /// <summary>Put the item back where it started, visible and free to be picked up again.</summary>
    public void ReturnToSpawn()
    {
        transform.SetParent(null, true);
        transform.position = spawnPosition;
        gameObject.SetActive(true);
        isHeld = false;
        holder = null;
    }

    // Which square the item sits on, so other scripts can compare positions in grid terms.
    public Vector3Int Cell => grid.WorldToCell(transform.position);

    public bool TryPickUp(GameObject who)
    {
        // Only one holder at a time, and only the right kind of character may take it.
        if (isHeld || !who.CompareTag(pickableByTag)) return false;

        isHeld = true;
        HandTo(who.transform);
        onPickedUp.Invoke();
        return true;
    }

    public void HandTo(Transform newHolder)
    {
        // Also used when the fairy hands the item to the Wizard.
        // worldPositionStays = false so the item snaps to carryOffset instead of keeping its old world position.
        holder = newHolder;
        transform.SetParent(newHolder, false);
        transform.localPosition = carryOffset;
    }
}
