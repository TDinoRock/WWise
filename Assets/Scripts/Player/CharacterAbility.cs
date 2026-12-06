using UnityEngine;

/// <summary>
/// Base for each character's abilities (PaladinAbilities, RogueAbilities, WizardAbilities, RangerAbilities).
/// The CHARACTER decides what happens, not the object: it looks at what is on a square and acts on it.
///
/// PlayerMover calls these at the right moments:
///   BeforeEnter  - just before stepping onto a square (push a boulder, unlock a lock, defeat a monster...).
///                  After this, if something on the square still blocks, the step doesn't happen.
///   AfterArrive  - right after arriving on a square (open a chest, press a button...).
///   OnEventSquare - when the square it arrived on is an event square (each character's special action).
/// </summary>
[RequireComponent(typeof(PlayerMover))]
public class CharacterAbility : MonoBehaviour
{
    [HideInInspector] public PlayerMover mover;

    protected virtual void Awake()
    {
        mover = GetComponent<PlayerMover>();
    }

    /// <summary>About to step onto "square" while moving in "direction". Deal with what's there.</summary>
    public virtual void BeforeEnter(Vector3Int square, Vector2Int direction)
    {
    }

    /// <summary>Just arrived on "square". Deal with what's here.</summary>
    public virtual void AfterArrive(Vector3Int square)
    {
    }

    /// <summary>Just arrived on an event square. This character's special action goes here.</summary>
    public virtual void OnEventSquare(EventSquare square)
    {
    }
}
