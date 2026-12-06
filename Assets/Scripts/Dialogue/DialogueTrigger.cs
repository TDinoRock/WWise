using System.Collections;
using UnityEngine;

/// <summary>
/// Makes a SpeechBubble say some lines when something happens. Hook Trigger() to any UnityEvent
/// (monster defeated, door opened...) or Trigger(GameObject) / TriggerIfTag(GameObject) to a
/// trigger square's "player arrived" event.
/// </summary>
public class DialogueTrigger : MonoBehaviour
{
    [Tooltip("Who speaks.")]
    public SpeechBubble speaker;

    [Tooltip("What they say, in order.")]
    public SpeechBubble.DialogueLine[] lines;

    [Tooltip("On: only plays the first time it is triggered.")]
    public bool onlyOnce = true;

    [Tooltip("True once it has played (or is waiting to play). Untick to allow it again.")]
    public bool hasPlayed;

    [Tooltip("Play automatically when the scene starts.")]
    public bool triggerOnStart;

    [Tooltip("Seconds to wait before the lines start.")]
    [Min(0f)] public float delaySeconds;

    [Tooltip("Used by TriggerIfTag: only this tag may start it (e.g. Paladin).")]
    public string requiredTag;

    private void Start()
    {
        if (triggerOnStart) Trigger();
    }

    public void Trigger()
    {
        if (onlyOnce && hasPlayed) return;
        if (speaker == null) return;
        // Mark now so a second trigger during the delay can't queue the lines twice.
        hasPlayed = true;

        if (delaySeconds > 0f) StartCoroutine(PlayAfterDelay());
        else speaker.SayLines(lines);
    }

    /// <summary>Same as Trigger(); lets it be hooked to a UnityEvent that passes a GameObject.</summary>
    public void Trigger(GameObject who)
    {
        Trigger();
    }

    /// <summary>Only triggers if "who" has the required tag (empty tag = anyone).</summary>
    public void TriggerIfTag(GameObject who)
    {
        if (who == null) return;
        if (requiredTag != "" && !who.CompareTag(requiredTag)) return;
        Trigger();
    }

    private IEnumerator PlayAfterDelay()
    {
        yield return new WaitForSeconds(delaySeconds);
        speaker.SayLines(lines);
    }
}
