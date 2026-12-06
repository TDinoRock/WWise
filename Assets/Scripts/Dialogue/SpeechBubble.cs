using System.Collections;
using System.Collections.Generic;
using GameAudio;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// A world-space speech bubble that says queued lines one after another with a typewriter effect.
/// Put it on the TextToSpeech object (or the character). Other scripts call Say / SayLine / SayLines.
///
/// Text colour is never touched (UIColorMixer owns TMP colours). The typewriter uses
/// maxVisibleCharacters, and the bubble is shown/hidden by turning its GameObject on and off.
/// </summary>
public class SpeechBubble : MonoBehaviour
{
    /// <summary>One thing to say: the words, plus an optional Wwise voice event.</summary>
    [System.Serializable]
    public class DialogueLine
    {
        [TextArea] public string text;
        [Tooltip("Optional sound played when this line starts. Leave empty to use the voice RoutedSound's own event.")]
        public AK.Wwise.Event voiceEvent;
    }

    [Tooltip("The bubble object (the 'Speech' sprite). Only active while talking.")]
    public GameObject bubble;

    [Tooltip("The TextMeshPro (world) text inside the bubble.")]
    public TMP_Text text;

    [Tooltip("Letters shown per second. 0 = show the whole line at once.")]
    [Min(0f)] public float lettersPerSecond = 30f;

    [Tooltip("Seconds the finished line stays up before the next one (or before the bubble hides).")]
    [Min(0f)] public float secondsAfterLine = 2f;

    [Tooltip("Optional: flips the character between neutral/talk sprites. Plays while letters appear, stops after.")]
    public SpriteFlipper talkFlipper;

    [Tooltip("Optional: plays the line's voice through the routed Wwise outputs.")]
    public RoutedSound voice;

    [Tooltip("True while a line is being said or waiting to hide.")]
    public bool isTalking;

    [Tooltip("Fires each time a line starts.")]
    public UnityEvent onLineStarted;

    [Tooltip("Fires when the queue is empty and the bubble has hidden.")]
    public UnityEvent onFinished;

    private readonly List<DialogueLine> queue = new List<DialogueLine>();
    private Coroutine runner;

    private void Awake()
    {
        // Hidden in Awake (before any Start), so a line triggered on Start isn't hidden afterwards.
        if (bubble != null) bubble.SetActive(false);
    }

    private void OnDisable()
    {
        // Coroutines stop when disabled; forget the runner so the next Say starts a new one.
        runner = null;
        isTalking = false;
    }

    /// <summary>Queues a plain text line (no voice event).</summary>
    public void Say(string line)
    {
        DialogueLine l = new DialogueLine();
        l.text = line;
        SayLine(l);
    }

    /// <summary>Queues one line.</summary>
    public void SayLine(DialogueLine line)
    {
        if (line == null) return;
        queue.Add(line);
        StartRunnerIfNeeded();
    }

    /// <summary>Queues several lines in order.</summary>
    public void SayLines(DialogueLine[] lines)
    {
        if (lines == null) return;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i] != null) queue.Add(lines[i]);
        }
        StartRunnerIfNeeded();
    }

    /// <summary>Drops all queued lines and hides the bubble immediately.</summary>
    public void Clear()
    {
        queue.Clear();
        if (runner != null) StopCoroutine(runner);
        runner = null;
        isTalking = false;
        if (talkFlipper != null) talkFlipper.Stop();
        if (bubble != null) bubble.SetActive(false);
    }

    private void StartRunnerIfNeeded()
    {
        // Only one coroutine runs; it keeps going until the queue is empty.
        if (runner == null) runner = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        isTalking = true;
        if (bubble != null) bubble.SetActive(true);

        while (queue.Count > 0)
        {
            DialogueLine line = queue[0];
            queue.RemoveAt(0);
            onLineStarted.Invoke();
            PlayVoice(line);

            if (text != null)
            {
                text.text = line.text;
                // Refresh so characterCount is correct for the new text.
                text.ForceMeshUpdate();
                int total = text.textInfo.characterCount;

                if (lettersPerSecond <= 0f)
                {
                    text.maxVisibleCharacters = total;
                }
                else
                {
                    if (talkFlipper != null) talkFlipper.Play();
                    float shown = 0f;
                    text.maxVisibleCharacters = 0;
                    while (shown < total)
                    {
                        shown += lettersPerSecond * Time.deltaTime;
                        text.maxVisibleCharacters = Mathf.Min(total, Mathf.FloorToInt(shown));
                        yield return null;
                    }
                    text.maxVisibleCharacters = total;
                    if (talkFlipper != null) talkFlipper.Stop();
                }
            }

            yield return new WaitForSeconds(secondsAfterLine);
        }

        if (bubble != null) bubble.SetActive(false);
        isTalking = false;
        runner = null;
        onFinished.Invoke();
    }

    // RoutedSound can only play its own playEvent, and sounds must go through its aux sends
    // (the dry path is muted). So for a line with its own event we swap it into playEvent,
    // call Play() (which applies the sends and posts), then put the original back.
    private void PlayVoice(DialogueLine line)
    {
        if (voice == null) return;

        if (line.voiceEvent != null && line.voiceEvent.IsValid())
        {
            AK.Wwise.Event original = voice.playEvent;
            voice.playEvent = line.voiceEvent;
            voice.Play();
            voice.playEvent = original;
        }
        else if (voice.playEvent != null && voice.playEvent.IsValid())
        {
            voice.Play();
        }
    }
}
