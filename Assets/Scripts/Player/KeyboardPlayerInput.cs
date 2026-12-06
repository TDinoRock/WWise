using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Controls for one character, from its own Arduino controller and/or the keyboard.
/// Both just call Press / Release on the PlayerMover, so movement behaves the same either way.
///
/// FOUR CONTROLLERS (one Arduino per player, all on the USB hub)
/// Windows gives every Arduino its own COM port (COM3, COM4, ...). Each player GameObject gets:
///   - its own Ardity SerialController, with Port Name = that player's COM port and
///     Message Listener = this same player GameObject,
///   - this script.
/// Ardity then calls OnMessageArrived(text) on THIS player only, for every line its Arduino prints.
/// So four controllers simply means four SerialControllers, one per player; no extra code.
/// Tick "Log Available Ports" to print the COM ports Windows currently sees, then unplug/replug
/// one controller to see which port is which.
///
/// MESSAGES (must match the Arduino sketch)
///   "Up" / "Down" / "Left" / "Right"  - button pressed
///   "UpRelease" etc.                  - button let go (only if the sketch sends them)
///   "0" / "1"                         - tilt switch state (only the Wizard's controller uses this)
/// </summary>
[RequireComponent(typeof(PlayerMover))]
public class KeyboardPlayerInput : MonoBehaviour
{
    [Header("Keyboard (for testing without a controller)")]
    public bool useKeyboard = true;
    public Key north = Key.W;
    public Key east = Key.D;
    public Key south = Key.S;
    public Key west = Key.A;
    public Key action = Key.Space;
    [Tooltip("Keyboard stand-in for the Wizard's tilt switch.")]
    public Key tilt = Key.LeftShift;

    [Header("Arduino messages (must match the text the Arduino prints)")]
    public string northMessage = "Up";
    public string eastMessage = "Right";
    public string southMessage = "Down";
    public string westMessage = "Left";
    public string actionMessage = "Action";
    [Tooltip("ON if the sketch prints a release line (e.g. \"UpRelease\") when a button is let go: holding a button keeps walking.\n" +
             "OFF if it only prints on press: every press is exactly one step.")]
    public bool arduinoSendsReleases = false;
    [Tooltip("Added to a direction to mean 'let go', e.g. \"Up\" + \"Release\" = \"UpRelease\".")]
    public string releaseSuffix = "Release";

    [Header("Tilt switch (Wizard only)")]
    [Tooltip("Only the Wizard's controller has a tilt switch. Other players ignore \"0\"/\"1\" lines.")]
    public bool useTilt = false;
    [Tooltip("The tilt value that means 'tilted'. Tilting toggles the fairy (fires On Tilt).")]
    public string tiltedValue = "0";
    [Tooltip("The tilt value that means 'upright'.")]
    public string untiltedValue = "1";

    [Header("Events (hook abilities up here later)")]
    [Tooltip("Action button pressed (e.g. Paladin push, Ranger arrow).")]
    public UnityEvent onAction = new UnityEvent();
    [Tooltip("Controller tilted (Wizard: send out / call back the fairy).")]
    public UnityEvent onTilt = new UnityEvent();

    [Header("Debugging")]
    [Tooltip("Print every Arduino message to the Console.")]
    public bool logMessages = false;
    [Tooltip("Print the COM ports Windows can see when Play starts.")]
    public bool logAvailablePorts = false;
    public bool arduinoConnected;
    public string lastMessage = "";

    [Header("Wizard only")]
    [Tooltip("The Wizard's WizardFairy. While the fairy is out, direction buttons become fairy commands instead of moving.")]
    public WizardFairy fairyCommands;

    private PlayerMover mover;
    private readonly bool[] arduinoHeld = new bool[4];
    private static readonly Vector2Int[] Directions = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
    private string lastTilt = "";

    private void Awake()
    {
        mover = GetComponent<PlayerMover>();
    }

    private void Start()
    {
        if (logAvailablePorts)
            Debug.Log($"[{name}] COM ports: {string.Join(", ", System.IO.Ports.SerialPort.GetPortNames())}", this);
    }

    private void Update()
    {
        if (useKeyboard) ReadKeyboard();
    }

    // ---------------------------------------------------------------- keyboard

    private void ReadKeyboard()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return; // no keyboard connected

        CheckKey(keyboard[north], Vector2Int.up);
        CheckKey(keyboard[east], Vector2Int.right);
        CheckKey(keyboard[south], Vector2Int.down);
        CheckKey(keyboard[west], Vector2Int.left);
        if (keyboard[action].wasPressedThisFrame) onAction.Invoke();
        if (useTilt && keyboard[tilt].wasPressedThisFrame) onTilt.Invoke();
    }

    private void CheckKey(UnityEngine.InputSystem.Controls.KeyControl key, Vector2Int direction)
    {
        if (key.wasPressedThisFrame) PressDirection(direction);
        if (key.wasReleasedThisFrame) mover.Release(direction);
    }

    // ---------------------------------------------------------------- Arduino (called by Ardity's SerialController)

    // Ardity calls this for each line this player's Arduino prints.
    private void OnMessageArrived(string message)
    {
        if (string.IsNullOrEmpty(message)) return;
        message = message.Trim();
        lastMessage = message;
        if (logMessages) Debug.Log($"[{name}] Arduino: {message}", this);

        if (message == tiltedValue || message == untiltedValue) { HandleTilt(message); return; }
        if (message == actionMessage) { onAction.Invoke(); return; }

        for (int i = 0; i < 4; i++)
        {
            string press = DirectionMessage(i);

            if (message == press)
            {
                if (arduinoSendsReleases)
                {
                    // Held until the release line arrives, so holding keeps walking.
                    arduinoHeld[i] = true;
                    PressDirection(Directions[i]);
                }
                else
                {
                    // Press-only sketch: one message = one step. Press steps immediately,
                    // and releasing right away stops it from walking on.
                    PressDirection(Directions[i]);
                    mover.Release(Directions[i]);
                }
                return;
            }

            if (arduinoSendsReleases && message == press + releaseSuffix)
            {
                ReleaseArduino(i);
                return;
            }
        }
    }

    // The tilt switch reports its state ("0" or "1"). Only a CHANGE into the tilted state counts,
    // so a sketch that repeats the same value every second doesn't keep toggling the fairy.
    private void HandleTilt(string value)
    {
        if (!useTilt) return;
        bool changed = value != lastTilt;
        bool firstReading = lastTilt == "";
        lastTilt = value;
        if (changed && !firstReading && value == tiltedValue) onTilt.Invoke();
    }

    // Ardity calls this when the COM port connects (true) or disconnects / fails (false).
    private void OnConnectionEvent(bool success)
    {
        arduinoConnected = success;
        Debug.Log($"[{name}] Arduino {(success ? "connected" : "disconnected")}", this);

        // Don't keep walking if the cable is pulled while a button is held.
        if (!success) for (int i = 0; i < 4; i++) ReleaseArduino(i);
    }

    private void ReleaseArduino(int i)
    {
        if (!arduinoHeld[i]) return;
        arduinoHeld[i] = false;
        mover.Release(Directions[i]);
    }

    // Every direction press goes through here: it moves the character, or commands the fairy while it is out.
    private void PressDirection(Vector2Int direction)
    {
        if (fairyCommands != null && fairyCommands.IsFairyOut) fairyCommands.Command(direction);
        else mover.Press(direction);
    }

    private string DirectionMessage(int i) => i switch
    {
        0 => northMessage,
        1 => eastMessage,
        2 => southMessage,
        3 => westMessage,
    };
}
