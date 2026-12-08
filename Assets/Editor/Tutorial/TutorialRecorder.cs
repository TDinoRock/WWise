using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Input;
using UnityEngine;

/// <summary>
/// Editor-only: records the Game view to an MP4 (Unity Recorder) while TutorialPlaytest plays.
/// Menu: Pandemonium/Tutorial/Playtest/Record Room A (30 fps). Output: Recordings/Tutorial_RoomA.mp4.
/// </summary>
[InitializeOnLoad]
public static class TutorialRecorder
{
    static RecorderController controller;
    static string outputFile;

    static TutorialRecorder()
    {
        TutorialPlaytest.onRunStarted += OnStart;
        TutorialPlaytest.onRunFinished += OnFinish;
    }

    [MenuItem("Pandemonium/Tutorial/Playtest/Record Room A (30 fps)")]
    static void Menu() { TutorialPlaytest.Arm(true, 1f, true); }

    static void Note(string m)
    {
        string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings");
        Directory.CreateDirectory(dir);
        File.AppendAllText(Path.Combine(dir, "recorder_log.txt"), System.DateTime.Now.ToString("HH:mm:ss") + " " + m + "\n");
    }

    static void OnStart(bool record)
    {
        try { Start(record); }
        catch (System.Exception e) { Note("start failed: " + e); }
    }

    static void Start(bool record)
    {
        if (!record) return;
        string dir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Recordings");
        Directory.CreateDirectory(dir);
        outputFile = Path.Combine(dir, "Tutorial_RoomA");

        RecorderControllerSettings settings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
        MovieRecorderSettings movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
        movie.name = "Tutorial Room A";
        movie.Enabled = true;
        movie.OutputFormat = MovieRecorderSettings.VideoRecorderOutputFormat.MP4;
        movie.VideoBitRateMode = VideoBitrateMode.High;
        movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
        movie.AudioInputSettings.PreserveAudio = false;
        movie.OutputFile = outputFile;
        settings.AddRecorderSettings(movie);
        settings.SetRecordModeToManual();
        settings.FrameRate = 30f;
        settings.CapFrameRate = true;

        controller = new RecorderController(settings);
        // Recorder needs a few live frames after entering Play before it can begin.
        double t0 = EditorApplication.timeSinceStartup;
        bool started = false;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (controller == null || !EditorApplication.isPlaying) { EditorApplication.update -= tick; return; }
            if (EditorApplication.timeSinceStartup - t0 < 2.0) return;
            if (!started)
            {
                started = true;
                controller.PrepareRecording(); bool ok = true;
                controller.StartRecording();
                Note("prepare=" + ok + " IsRecording=" + controller.IsRecording());
            }
            if (controller.IsRecording()) { Note("recording confirmed"); EditorApplication.update -= tick; }
            else if (EditorApplication.timeSinceStartup - t0 > 8.0) { Note("never started"); EditorApplication.update -= tick; }
        };
        EditorApplication.update += tick;
        Note("scheduled start to " + outputFile);
        Debug.Log("[Recorder] recording to " + outputFile + ".mp4");
    }

    static void OnFinish()
    {
        Note("finish; controller=" + (controller != null) + " recording=" + (controller != null && controller.IsRecording()));
        if (controller != null && controller.IsRecording()) controller.StopRecording();
        controller = null;
        EditorApplication.delayCall += () => EditorApplication.delayCall += () => EditorApplication.isPlaying = false;
    }
}
