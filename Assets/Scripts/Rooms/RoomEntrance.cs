using UnityEngine;

/// <summary>
/// A designated square where characters enter a room.
/// </summary>
public class RoomEntrance : GridObject
{
    [Header("Room Entrance")]
    [Tooltip("the room this entrance leads into, i.e. the room this square is inside")]
    public Room room;

    [Tooltip("optional; if set, arriving here loads this scene instead, e.g. the dungeon's final exit; must be in the Build Profiles scene list")]
    public string loadSceneName = "";

    protected override void Awake()
    {
        base.Awake();

        // Entrances are walkable squares where characters enter or teleport, so they must not block movement.
        blocksMovement = false;
    }
}
