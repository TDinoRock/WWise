using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using GameAudio;

/// <summary>
/// Switches rooms when a player steps onto a room entrance.
/// </summary>
public class RoomManager : MonoBehaviour
{
    // Global reference so entrances and abilities can easily trigger room transitions.
    public static RoomManager Instance;

    [Header("Rooms")]
    [Tooltip("The starting room when the scene begins.")]
    public Room startRoom;

    [Tooltip("the four characters; don't include the fairy")]
    public PlayerMover[] players;

    [Tooltip("so the fairy can be recalled when the party changes rooms")]
    public WizardFairy wizardFairy;

    [Tooltip("Fires when the active room changes.")]
    public UnityEngine.Events.UnityEvent onRoomChanged = new UnityEngine.Events.UnityEvent();

    [Header("Send back (enemy contact)")]
    [Tooltip("Seconds a player can't be sent back again after being sent back, so one enemy can't do it twice instantly.")]
    public float sendBackInvulnerableSeconds = 1f;
    [Tooltip("Fires when a player is sent back. Passes the player's GameObject (use for a flash, a sound, dialogue...).")]
    public UnityEvent<GameObject> onPlayerSentBack = new UnityEvent<GameObject>();
    [Tooltip("Optional sound played when a player is sent back.")]
    public RoutedSound sentBackSound;

    [Header("State (shown for debugging)")]
    [Tooltip("The room currently active.")]
    public Room currentRoom;

    // Where each player goes when sent back: the last entrance they came through, else where they started.
    // (Dictionaries can't be shown in the Inspector, so these are private.)
    private readonly Dictionary<PlayerMover, Vector3Int> lastEntranceCell = new Dictionary<PlayerMover, Vector3Int>();
    private readonly Dictionary<PlayerMover, Vector3Int> startCell = new Dictionary<PlayerMover, Vector3Int>();
    private readonly Dictionary<PlayerMover, float> invulnerableUntil = new Dictionary<PlayerMover, float>();

    private void Awake()
    {
        // Store singleton instance.
        Instance = this;
    }

    private void Start()
    {
        currentRoom = startRoom;

        // Remember each player's start square. Worked out from the transform because
        // the player's own Start may not have run yet.
        if (players != null)
        {
            foreach (PlayerMover player in players)
            {
                if (player == null || player.grid == null) continue;
                startCell[player] = player.grid.WorldToCell(player.transform.position);
            }
        }

        // Ensure only the starting room's camera is active at start.
        Room[] allRooms = FindObjectsByType<Room>(FindObjectsSortMode.None);
        foreach (Room room in allRooms)
        {
            room.SetActive(room == currentRoom);
        }
    }

    /// <summary>
    /// Handles moving the party to a new room or loading a scene when reaching an entrance.
    /// </summary>
    public void PlayerReachedEntrance(PlayerMover who, RoomEntrance entrance)
    {
        // If an entrance specifies a scene (e.g. dungeon exit), load it directly.
        if (!string.IsNullOrEmpty(entrance.loadSceneName))
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene(entrance.loadSceneName);
            return;
        }

        // Do nothing if no room is specified or we are already inside that room.
        if (entrance.room == null || entrance.room == currentRoom)
        {
            return;
        }

        // Deactivate the old room camera and activate the new one.
        if (currentRoom != null)
        {
            currentRoom.SetActive(false);
        }
        currentRoom = entrance.room;
        currentRoom.SetActive(true);

        // The player who stepped on the entrance arrived through it.
        if (who != null) lastEntranceCell[who] = entrance.Cell;

        // Bring the other party members along to the new room, snapping them to the nearest entrance.
        if (players != null)
        {
            foreach (PlayerMover player in players)
            {
                // Skip null references and the player who triggered the entrance.
                if (player == null || player == who)
                {
                    continue;
                }

                RoomEntrance nearest = currentRoom.NearestEntranceTo(player.transform.position);
                if (nearest != null)
                {
                    player.ReleaseAll();
                    player.SnapTo(nearest.Cell);
                    lastEntranceCell[player] = nearest.Cell; // this is the entrance they now stand on
                }
            }
        }

        // Recall the wizard's fairy if it is active.
        if (wizardFairy != null)
        {
            wizardFairy.RecallInstantly();
        }

        // Notify listeners and log the transition.
        onRoomChanged.Invoke();
        Debug.Log(currentRoom.roomName);
    }

    /// <summary>
    /// Sends a player back to the entrance they last came through (or their start square).
    /// Keys stay with the player. Ignored for a moment after a send-back.
    /// </summary>
    public void SendBack(PlayerMover player)
    {
        if (player == null) return;

        float until;
        if (invulnerableUntil.TryGetValue(player, out until) && Time.time < until) return;
        invulnerableUntil[player] = Time.time + sendBackInvulnerableSeconds;

        Vector3Int target;
        if (!lastEntranceCell.TryGetValue(player, out target) && !startCell.TryGetValue(player, out target))
        {
            return; // no known place to go
        }

        // Teleport cancels the step in progress and releases held input.
        player.Teleport(target);

        // The fairy can't stay out in the room the Wizard was just pulled out of.
        WizardFairy wizard = player.GetComponent<WizardFairy>();
        if (wizard != null) wizard.RecallInstantly();

        onPlayerSentBack.Invoke(player.gameObject);
        if (sentBackSound != null) sentBackSound.Play();
    }
}
