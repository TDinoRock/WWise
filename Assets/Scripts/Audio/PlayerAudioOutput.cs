using UnityEngine;

namespace GameAudio
{
    /// <summary>
    /// Says which audio output (speakers / headphones) belongs to this player.
    /// Other scripts (for example ProximityLabel) read it so a sign's sound plays only to the player
    /// who lit it up. Put it on each player.
    /// </summary>
    public class PlayerAudioOutput : MonoBehaviour
    {
        [Tooltip("Which output this player hears: 0 = Primary, 1 = Secondary, 2 = Tertiary, 3 = Quadernary (spelling matches the Wwise project).")]
        [Range(0, 3)] public int outputIndex = 0;
    }
}
