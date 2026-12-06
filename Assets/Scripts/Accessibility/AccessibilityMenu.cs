using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Accessibility menu for colour blindness.
/// A preset dropdown fills the 9 colour mixer sliders; the sliders can then be fine-tuned.
/// The mixer recolours the UI, and optionally the whole game world (toggle).
/// </summary>
public class AccessibilityMenu : MonoBehaviour
{
    [Header("Colour mixer")]
    [Tooltip("Dropdown that picks a preset for the colour mixer.")]
    public TMPro.TMP_Dropdown presetDropdown;

    [Tooltip("Display names for each preset. Order must match ColorBlindPreset (Off first).")]
    public string[] presetNames =
    {
        "Normal (no change)",
        "Deuteranomaly (green-weak, most common)",
        "Protanomaly (red-weak)",
        "Deuteranopia (green-blind)",
        "Protanopia (red-blind)",
        "Tritanomaly (blue-weak)",
        "Tritanopia (blue-blind)",
        "Achromatopsia (no colour)",
        "Blue cone monochromacy"
    };

    [Tooltip("9 sliders in this order: Red out R, G, B, Green out R, G, B, Blue out R, G, B.")]
    public UnityEngine.UI.Slider[] mixerSliders;

    [Tooltip("Optional: 9 text labels, one per mixer slider, showing the value.")]
    public TMPro.TMP_Text[] mixerValueLabels;

    [Tooltip("Button that puts the colour mixer back to normal.")]
    public UnityEngine.UI.Button resetButton;

    [Header("Game world (optional)")]
    [Tooltip("Toggle that also runs the 9 mixer values over the whole game world. Off by default.")]
    public UnityEngine.UI.Toggle applyToWorldToggle;

    private void Start()
    {
        // Fill the preset dropdown and show the last chosen preset
        if (presetDropdown != null)
        {
            presetDropdown.ClearOptions();
            presetDropdown.AddOptions(new List<string>(presetNames));
            presetDropdown.SetValueWithoutNotify((int)ColorBlindSettings.preset);
            presetDropdown.onValueChanged.AddListener(OnPresetChanged);
        }

        // Set up the 9 mixer sliders; the mixer only has 9 values, so stop at 9
        for (int i = 0; i < 9 && i < mixerSliders.Length; i++)
        {
            if (mixerSliders[i] == null)
            {
                continue;
            }

            // Allow values from -1 to 2 so the mixer can do more than plain recolouring
            mixerSliders[i].minValue = -1f;
            mixerSliders[i].maxValue = 2f;
            mixerSliders[i].wholeNumbers = false;
            mixerSliders[i].SetValueWithoutNotify(ColorBlindSettings.mixer[i]);
            mixerSliders[i].onValueChanged.AddListener(OnMixerSliderChanged);
        }

        if (resetButton != null)
        {
            resetButton.onClick.AddListener(OnReset);
        }

        // Optional whole-screen toggle, off unless saved as on
        if (applyToWorldToggle != null)
        {
            applyToWorldToggle.SetIsOnWithoutNotify(ColorBlindSettings.applyToWorld);
            applyToWorldToggle.onValueChanged.AddListener(OnApplyToWorldChanged);
        }

        UpdateMixerLabels();
    }

    /// <summary>
    /// Called by each mixer slider. Rounds to steps of 0.05 and pushes all 9 values to the mixer.
    /// </summary>
    public void OnMixerSliderChanged(float unused)
    {
        for (int i = 0; i < 9 && i < mixerSliders.Length; i++)
        {
            if (mixerSliders[i] == null)
            {
                continue;
            }

            // Round to 0.05 steps so the numbers stay tidy and easy to reset by eye
            float v = Mathf.Round(mixerSliders[i].value * 20f) / 20f;
            ColorBlindSettings.SetMixer(i, v);
        }

        UpdateMixerLabels();
    }

    /// <summary>
    /// Loads a preset into the mixer and moves the sliders to match.
    /// </summary>
    public void OnPresetChanged(int index)
    {
        ColorBlindSettings.ApplyPreset((ColorBlindPreset)index);
        RefreshMixerSliders();
    }

    /// <summary>
    /// Puts the colour mixer back to normal (no change).
    /// </summary>
    public void OnReset()
    {
        ColorBlindSettings.ApplyPreset(ColorBlindPreset.Off);

        if (presetDropdown != null)
        {
            presetDropdown.SetValueWithoutNotify(0);
        }

        RefreshMixerSliders();
    }

    /// <summary>
    /// Turns the mixer on or off for the whole game world.
    /// </summary>
    public void OnApplyToWorldChanged(bool on)
    {
        ColorBlindSettings.SetApplyToWorld(on);
    }

    // Copies the saved mixer values onto the sliders without firing their events
    private void RefreshMixerSliders()
    {
        for (int i = 0; i < 9 && i < mixerSliders.Length; i++)
        {
            if (mixerSliders[i] == null)
            {
                continue;
            }

            mixerSliders[i].SetValueWithoutNotify(ColorBlindSettings.mixer[i]);
        }

        UpdateMixerLabels();
    }

    // Shows each mixer value as text with two decimal places
    private void UpdateMixerLabels()
    {
        for (int i = 0; i < 9 && i < mixerValueLabels.Length; i++)
        {
            if (mixerValueLabels[i] == null)
            {
                continue;
            }

            mixerValueLabels[i].text = ColorBlindSettings.mixer[i].ToString("0.00");
        }
    }
}
