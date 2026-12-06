using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

/// <summary>
/// The room's goal. When every required character is standing on this square, the room is escaped:
/// the gold total is logged, onEscaped fires, and the next scene loads (if one is set).
/// </summary>
public class RoomExit : GridObject
{
    [Header("Exit")]
    [Tooltip("Tags of the characters that must all stand here to escape.")]
    public string[] playerTags = { "Paladin", "Rogue", "Wizard", "Ranger" };

    [Tooltip("Scene loaded when everyone has escaped. Empty = just log it. The scene must be in the Build Profiles scene list.")]
    public string nextSceneName = "";

    [Header("Events")]
    [Tooltip("Fires once, when the room is escaped.")]
    public UnityEvent onEscaped = new UnityEvent();

    [Header("State (shown for debugging)")]
    public int playersOnExit;
    public bool escaped;

    protected override void Awake()
    {
        base.Awake();
        // Characters walk onto the exit square, so it must not block.
        blocksMovement = false;
    }

    private void Update()
    {
        // Once escaped, stop checking so the escape only happens once.
        if (escaped) return;

        playersOnExit = CountPlayersOnExit();
        if (playersOnExit < playerTags.Length) return;

        escaped = true;
        Debug.Log("Room escaped! Gold: " + Chest.totalGoldCollected);
        onEscaped.Invoke();

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            SceneManager.LoadScene(nextSceneName);
        }
    }

    // How many required characters (by tag) are standing on this exit square right now.
    private int CountPlayersOnExit()
    {
        int count = 0;
        PlayerMover[] movers = FindObjectsByType<PlayerMover>(FindObjectsSortMode.None);
        foreach (PlayerMover mover in movers)
        {
            if (mover.cell == Cell && IsPlayerTag(mover)) count++;
        }
        return count;
    }

    // True if this mover's tag is one of the required player tags.
    private bool IsPlayerTag(PlayerMover mover)
    {
        for (int i = 0; i < playerTags.Length; i++)
        {
            if (mover.CompareTag(playerTags[i])) return true;
        }
        return false;
    }
}
