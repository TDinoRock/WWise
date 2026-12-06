using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using GameAudio;

/// <summary>
/// Goes on every player character. Holds the keys the character has found.
/// Walking onto a key picks it up; walking onto a friend who has keys while you have none
/// (or the other way round) passes all the keys to the one with none, so keys can be shared.
/// Locks and chests are opened by the Rogue spending a key (RogueAbilities).
/// </summary>
public class KeyCarrier : MonoBehaviour
{
    [Header("Keys held (shown for debugging)")]
    [Tooltip("Names of the keys held. The HUD shows the count.")]
    public List<string> keys = new List<string>();
    [Tooltip("The Pickup object behind each key, in the same order as Keys (empty if the key was added by name only).")]
    public List<Pickup> heldPickups = new List<Pickup>();

    [Header("Events")]
    [Tooltip("Fires when this character picks up a key (the key's name).")]
    public UnityEvent<string> onKeyPickedUp = new UnityEvent<string>();
    [Tooltip("Fires on the giver when its keys are passed to another character.")]
    public UnityEvent onKeyPassed = new UnityEvent();

    [Header("Sounds (optional)")]
    [Tooltip("Played when a key is picked up.")]
    public RoutedSound pickupSound;
    [Tooltip("Played when keys are passed to a friend.")]
    public RoutedSound passSound;

    [Tooltip("Tag of the only character who can use keys on locks. Meeting them hands over every key.")]
    public string keyUserTag = "Rogue";

    /// <summary>True if a held key fits. An empty name matches any key.</summary>
    public bool HasKey(string keyName)
    {
        return IndexOfKey(keyName) >= 0;
    }

    /// <summary>Spends the first matching key. Returns false if none fits.</summary>
    public bool UseKey(string keyName)
    {
        int index = IndexOfKey(keyName);
        if (index < 0) return false;

        keys.RemoveAt(index);
        heldPickups.RemoveAt(index);
        return true;
    }

    /// <summary>Adds a key by name (no Pickup object behind it).</summary>
    public void AddKey(string keyName)
    {
        AddKey(keyName, null);
    }

    /// <summary>Adds a key and remembers its Pickup so it could be respawned.</summary>
    public void AddKey(string keyName, Pickup pickup)
    {
        keys.Add(keyName);
        heldPickups.Add(pickup);
    }

    /// <summary>Takes a Pickup as a key (used by the fairy when it hands items over). The item is hidden.</summary>
    public void TakePickup(Pickup pickup)
    {
        pickup.isHeld = true;
        pickup.holder = transform;
        pickup.transform.SetParent(null, true); // not a child, or hiding us would hide it too
        pickup.gameObject.SetActive(false);
        AddKey(pickup.itemName, pickup);
    }

    /// <summary>Called by PlayerMover each time this character finishes a step.</summary>
    public void OnArrived(Vector3Int cell)
    {
        PickUpKeysAt(cell);
        PassKeysAt(cell);
    }

    private void PickUpKeysAt(Vector3Int cell)
    {
        Pickup[] pickups = FindObjectsByType<Pickup>(FindObjectsInactive.Exclude);
        foreach (Pickup pickup in pickups)
        {
            if (!pickup.pickableByPlayers || pickup.isHeld) continue;
            if (pickup.grid == null || pickup.Cell != cell) continue;

            TakePickup(pickup);
            onKeyPickedUp.Invoke(pickup.itemName);
            if (pickupSound != null) pickupSound.Play();
        }
    }

    // Keys always flow towards the key user (the Rogue), so meeting the Rogue hands over every key,
    // even if the Rogue already holds one. Between two other players, keys only pass when exactly
    // one of them has keys, so two key holders never swap back and forth.
    private void PassKeysAt(Vector3Int cell)
    {
        PlayerMover self = GetComponent<PlayerMover>();
        foreach (PlayerMover other in PlayerMover.FindAllAt(cell))
        {
            if (other == self) continue;
            KeyCarrier otherCarrier = other.GetComponent<KeyCarrier>();
            if (otherCarrier == null) continue;

            bool iAmKeyUser = CompareTag(keyUserTag);
            bool theyAreKeyUser = other.CompareTag(keyUserTag);
            if (iAmKeyUser != theyAreKeyUser)
            {
                if (theyAreKeyUser && keys.Count > 0) GiveAllTo(otherCarrier);
                else if (iAmKeyUser && otherCarrier.keys.Count > 0) otherCarrier.GiveAllTo(this);
                continue;
            }

            bool iHave = keys.Count > 0;
            bool theyHave = otherCarrier.keys.Count > 0;
            if (iHave == theyHave) continue;

            if (iHave) GiveAllTo(otherCarrier);
            else otherCarrier.GiveAllTo(this);
        }
    }

    private void GiveAllTo(KeyCarrier receiver)
    {
        for (int i = 0; i < keys.Count; i++) receiver.AddKey(keys[i], heldPickups[i]);
        keys.Clear();
        heldPickups.Clear();

        onKeyPassed.Invoke();
        if (passSound != null) passSound.Play();
    }

    // Index of the first key that fits, or -1. An empty lock name accepts any key.
    private int IndexOfKey(string keyName)
    {
        if (keys.Count == 0) return -1;
        if (string.IsNullOrEmpty(keyName)) return 0;
        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i] == keyName) return i;
        }
        return -1;
    }
}
