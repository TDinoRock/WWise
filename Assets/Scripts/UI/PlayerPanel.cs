using UnityEngine;

/// <summary>
/// Small HUD panel for one player character.
/// It sits in a corner of the screen and moves itself between monitor canvases
/// so it stays on whichever monitor its character is currently exploring.
/// </summary>
public class PlayerPanel : MonoBehaviour
{
    [Header("Who")]
    [Tooltip("The character this panel belongs to.")]
    public PlayerMover character;

    [Tooltip("Name shown at the top of the panel.")]
    public string displayName = "Player";

    [Header("UI parts")]
    [Tooltip("Portrait icon image for the character.")]
    public UnityEngine.UI.Image icon;

    [Tooltip("Text label showing the character's name.")]
    public TMPro.TMP_Text nameText;

    [Tooltip("Text label showing whether the controller is connected.")]
    public TMPro.TMP_Text statusText;

    [Tooltip("Text label showing recent abilities or fairy status.")]
    public TMPro.TMP_Text abilityText;

    [Header("Monitors")]
    [Tooltip("Screen Space Overlay canvas with Target Display 1.")]
    public Canvas leftMonitorCanvas;

    [Tooltip("Target Display 2.")]
    public Canvas rightMonitorCanvas;

    [Tooltip("the Main Camera; its x position is where the two monitors meet. If empty, Camera.main.")]
    public Camera seamCamera;

    [Header("Corner")]
    [Tooltip("bottom-right corner instead of bottom-left.")]
    public bool rightCorner = false;

    [Tooltip("0 = lowest; 1 sits above it, so panels on the same monitor never overlap.")]
    public int stackSlot = 0;

    [Tooltip("Distance in pixels from the corner of the screen.")]
    public Vector2 margin = new Vector2(20, 20);

    [Tooltip("Vertical space in pixels between stacked panels.")]
    public float panelSpacing = 10f;

    [Header("State (shown for debugging)")]
    [Tooltip("True if this panel is currently placed on the right monitor.")]
    public bool onRightMonitor;

    private void Start()
    {
        // Fall back to the main camera if no seam camera was assigned in the inspector.
        if (seamCamera == null)
        {
            seamCamera = Camera.main;
        }

        // Show the character's name on the panel label.
        if (nameText != null)
        {
            nameText.text = displayName;
        }

        PlaceInCorner();
    }

    private void LateUpdate()
    {
        // Don't do anything if no character is assigned to track.
        if (character == null)
        {
            return;
        }

        // Make sure we have the seam camera to compare horizontal positions.
        if (seamCamera == null)
        {
            seamCamera = Camera.main;
        }

        if (seamCamera == null)
        {
            return;
        }

        // The seam camera's x position is where the two monitors meet.
        bool right = character.transform.position.x >= seamCamera.transform.position.x;

        // Pick which monitor canvas the panel should belong to.
        Canvas chosenCanvas = leftMonitorCanvas;
        if (right)
        {
            chosenCanvas = rightMonitorCanvas;
        }

        // Move to the other canvas when the player crosses monitors (or the panel isn't on the right one yet).
        if (chosenCanvas != null && transform.parent != chosenCanvas.transform)
        {
            // false keeps the panel's RectTransform settings instead of adapting to world space.
            transform.SetParent(chosenCanvas.transform, false);
        }
        onRightMonitor = right;

        // Every frame, so corner/margin/slot changes made in the Inspector show straight away.
        PlaceInCorner();

        UpdateTexts();
    }

    public void PlaceInCorner()
    {
        RectTransform rt = (RectTransform)transform;

        // Offset upward for higher stack slots so multiple panels on one monitor do not overlap.
        float y = margin.y + stackSlot * (rt.rect.height + panelSpacing);

        if (rightCorner)
        {
            // Pin to the bottom-right corner of the canvas.
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-margin.x, y);
        }
        else
        {
            // Pin to the bottom-left corner of the canvas.
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(margin.x, y);
        }
    }

    private void UpdateTexts()
    {
        // Update controller connection status.
        if (statusText != null)
        {
            KeyboardPlayerInput input = character.GetComponent<KeyboardPlayerInput>();

            if (input == null)
            {
                statusText.text = "Controller: none";
            }
            else if (input.arduinoConnected)
            {
                statusText.text = "Controller: connected";
            }
            else if (input.useKeyboard)
            {
                statusText.text = "Controller: keyboard";
            }
            else
            {
                statusText.text = "Controller: disconnected";
            }
        }

        // Update ability and inventory status based on character class.
        if (abilityText != null)
        {
            string line = "Last: -";

            PaladinAbilities paladin = character.GetComponent<PaladinAbilities>();
            RogueAbilities rogue = character.GetComponent<RogueAbilities>();
            RangerAbilities ranger = character.GetComponent<RangerAbilities>();
            WizardAbilities wizard = character.GetComponent<WizardAbilities>();
            WizardFairy wizardFairy = character.GetComponent<WizardFairy>();

            if (paladin != null) line = LastLine(paladin.lastAction);
            else if (rogue != null) line = LastLine(rogue.lastAction);
            else if (ranger != null) line = LastLine(ranger.lastAction);
            else if (wizard != null || wizardFairy != null) line = FairyLine(wizardFairy);

            // Every character shows its keys (one line, so it fits the panel).
            abilityText.text = line + "   Keys: " + KeyCount();
        }
    }

    private string LastLine(string lastAction)
    {
        if (string.IsNullOrEmpty(lastAction)) return "Last: -";
        return "Last: " + lastAction;
    }

    private string FairyLine(WizardFairy wizardFairy)
    {
        if (wizardFairy == null) return "Fairy: ready";
        if (wizardFairy.cooldownRemaining > 0f) return "Fairy: recovering " + Mathf.CeilToInt(wizardFairy.cooldownRemaining) + "s";
        if (wizardFairy.fairyReturning) return "Fairy: returning";
        if (wizardFairy.fairyOut)
        {
            if (wizardFairy.fairy != null) return "Fairy: " + wizardFairy.fairy.state;
            return "Fairy: out";
        }
        return "Fairy: ready";
    }

    // Keys held, from the KeyCarrier. Falls back to counting held Pickups on characters without one.
    private int KeyCount()
    {
        KeyCarrier carrier = character.GetComponent<KeyCarrier>();
        if (carrier != null) return carrier.keys.Count;

        int count = 0;
        Pickup[] pickups = character.GetComponentsInChildren<Pickup>();
        for (int i = 0; i < pickups.Length; i++)
        {
            if (pickups[i] != null && pickups[i].isHeld) count++;
        }
        return count;
    }
}
