using UnityEngine;

/// <summary>
/// Shows one game picture across two monitors, side by side.
///
/// How it works:
///   - Cinemachine controls the Main Camera as usual (follow, zoom, and the Confiner 2D that keeps
///     the view inside the dungeon walls).
///   - We tell the Main Camera its picture is TWO screens wide. Cinemachine then frames and confines
///     the whole two-monitor picture correctly. The Main Camera itself doesn't draw anything.
///   - Two child cameras do the drawing: the Left Camera draws the left half on monitor 1, the
///     Right Camera draws the right half on monitor 2. Being children, they follow the Main Camera.
///
/// In the Editor, set one Game view to "Display 1" and another to "Display 2".
/// In a build, Unity switches on the second monitor at start.
/// </summary>
[DefaultExecutionOrder(10000)] // run after Cinemachine has moved and zoomed the Main Camera this frame
public class DualMonitorCamera : MonoBehaviour
{
    [Header("Cameras")]
    [Tooltip("The Main Camera (with the Cinemachine Brain). It decides where to look but doesn't draw.")]
    public Camera mainCamera;
    [Tooltip("Child camera that draws the left half on the left monitor.")]
    public Camera leftCamera;
    [Tooltip("Child camera that draws the right half on the right monitor.")]
    public Camera rightCamera;

    [Header("Monitors")]
    [Tooltip("Off = play on one monitor only (the Left Camera shows the whole picture).")]
    public bool useTwoMonitors = true;
    [Tooltip("Shape of ONE monitor: width / height. 1920x1080 = 1.7778.")]
    public float monitorAspect = 16f / 9f;
    [Tooltip("Monitor number for the left half (0 = main monitor).")]
    public int leftDisplay = 0;
    [Tooltip("Monitor number for the right half.")]
    public int rightDisplay = 1;
    [Tooltip("A monitor number nobody uses, so the Main Camera's own picture is never seen.")]
    public int unusedDisplay = 7;

    [Header("Zoom (all room cameras)")]
    [Tooltip("Closest zoom, when the characters bunch up: how many squares tall the view is.\n" +
             "This replaces Ortho Size Range on every room camera's Cinemachine Group Framing.")]
    [Min(1f)]
    public float closestSquaresTall = 12f;
    [Tooltip("Widest zoom, when the characters spread apart: how many squares tall the view is.\n" +
             "The dungeon is 32 squares tall, so anything above 32 looks the same as 32.")]
    [Min(1f)]
    public float widestSquaresTall = 32f;
    [Tooltip("Room cameras to control. Left empty = every room camera in the scene is found at start.")]
    public Unity.Cinemachine.CinemachineGroupFraming[] roomCameras;

    [Header("State (shown for debugging)")]
    public bool secondMonitorFound;
    [Tooltip("Width of one monitor's view, in world units.")]
    public float oneScreenWidth;
    [Tooltip("At the closest zoom, how many squares wide the view is across both monitors.")]
    public float closestSquaresWide;
    [Tooltip("At the widest zoom, how many squares wide the view is across both monitors.")]
    public float widestSquaresWide;

    private void Start()
    {
        // Find every room camera that frames the group, if none were listed by hand
        if (roomCameras == null || roomCameras.Length == 0)
        {
            roomCameras = FindObjectsByType<Unity.Cinemachine.CinemachineGroupFraming>(FindObjectsInactive.Include);
        }

        mainCamera.targetDisplay = unusedDisplay;
        leftCamera.targetDisplay = leftDisplay;
        rightCamera.targetDisplay = rightDisplay;

        // Unity only switches on extra monitors when asked (and only in a build).
        secondMonitorFound = Display.displays.Length > rightDisplay;
        if (useTwoMonitors && secondMonitorFound)
            Display.displays[rightDisplay].Activate();
    }

    private void LateUpdate()
    {
        int screens = useTwoMonitors ? 2 : 1;

        // The Main Camera "sees" all monitors at once, so Cinemachine frames and confines all of it.
        mainCamera.aspect = monitorAspect * screens;

        ApplyZoomLimits(screens);

        // Both drawing cameras zoom exactly like the Main Camera.
        float size = mainCamera.orthographicSize;
        leftCamera.orthographicSize = size;
        rightCamera.orthographicSize = size;
        leftCamera.aspect = monitorAspect;
        rightCamera.aspect = monitorAspect;

        // One monitor's width = height (2 x size) times the monitor's shape.
        oneScreenWidth = 2f * size * monitorAspect;

        if (useTwoMonitors)
        {
            // Left half sits half a screen to the left of centre, right half half a screen to the right.
            leftCamera.transform.localPosition = new Vector3(-oneScreenWidth / 2f, 0f, 0f);
            rightCamera.transform.localPosition = new Vector3(oneScreenWidth / 2f, 0f, 0f);
            rightCamera.enabled = true;
        }
        else
        {
            leftCamera.transform.localPosition = Vector3.zero;
            rightCamera.enabled = false;
        }
        leftCamera.transform.localRotation = Quaternion.identity;
        rightCamera.transform.localRotation = Quaternion.identity;
    }

    // Copies the closest / widest zoom onto every room camera, every frame,
    // so changing the numbers in Play mode shows the result straight away.
    private void ApplyZoomLimits(int screens)
    {
        // Closest can't be wider than widest
        if (closestSquaresTall > widestSquaresTall)
        {
            closestSquaresTall = widestSquaresTall;
        }

        // Cinemachine's "ortho size" is half the view's height, in squares
        Vector2 sizeRange = new Vector2(closestSquaresTall / 2f, widestSquaresTall / 2f);

        foreach (Unity.Cinemachine.CinemachineGroupFraming roomCamera in roomCameras)
        {
            if (roomCamera != null)
            {
                roomCamera.OrthoSizeRange = sizeRange;
            }
        }

        // Shown in the Inspector so you can see what the numbers mean across both monitors
        closestSquaresWide = closestSquaresTall * monitorAspect * screens;
        widestSquaresWide = widestSquaresTall * monitorAspect * screens;
    }
}
