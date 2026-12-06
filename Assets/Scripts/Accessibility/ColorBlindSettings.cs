using System;
using UnityEngine;

// Starting points for the colour mixer. Each one just fills in the 9 sliders; players can fine-tune from there.
// "-anomaly" = the colour is weak (most common). "-anopia" = the colour is missing.
public enum ColorBlindPreset
{
    Off,
    Deuteranomaly,        // green-weak, the most common type
    Protanomaly,          // red-weak
    Deuteranopia,         // green-blind
    Protanopia,           // red-blind
    Tritanomaly,          // blue-weak (rare)
    Tritanopia,           // blue-blind (rare)
    Achromatopsia,        // no colour at all, only brightness
    BlueConeMonochromacy  // only blue cones and rods work
}

/// <summary>
/// Colour-blind settings shared by every scene.
/// One 3x3 colour mixer (9 sliders) recolours the chosen UI canvases and world labels.
/// The same 9 values can also be applied to the whole game world (optional, off by default).
/// </summary>
public static class ColorBlindSettings
{
    // Which preset was picked last (only used to show it in the dropdown)
    public static ColorBlindPreset preset = ColorBlindPreset.Off;

    // Also run the mixer over the whole screen (the game world), off by default
    public static bool applyToWorld = false;

    // Row-major: Red out (from R,G,B), Green out (from R,G,B), Blue out (from R,G,B)
    public static float[] mixer = { 1, 0, 0, 0, 1, 0, 0, 0, 1 };

    // Fired after any change so UI recolourers can refresh
    public static event Action Changed;

    // Preset values (Red out R,G,B, Green out R,G,B, Blue out R,G,B). Every row adds up to about 1 so white stays white.
    // The "-anopia" presets are the daltonization correction (Machado 2009) written as one matrix.
    // The "-anomaly" presets are about half as strong, because the colour is only weak, not missing.
    public static readonly float[] PresetOff                  = { 1, 0, 0,          0, 1, 0,              0, 0, 1 };
    public static readonly float[] PresetDeuteranomaly        = { 1, 0, 0,          0.05f, 0.9f, 0.05f,   0.2f, -0.3f, 1.1f };
    public static readonly float[] PresetProtanomaly          = { 1, 0, 0,          0.25f, 0.75f, 0,      0.3f, -0.35f, 1.05f };
    public static readonly float[] PresetDeuteranopia         = { 1, 0, 0,          0.15f, 0.75f, 0.1f,   0.45f, -0.65f, 1.2f };
    public static readonly float[] PresetProtanopia           = { 1, 0, 0,          0.5f, 0.5f, 0.05f,    0.6f, -0.7f, 1.1f };
    public static readonly float[] PresetTritanomaly          = { 0.9f, -0.2f, 0.3f, 0.05f, 0.8f, 0.15f,  0, 0, 1 };
    public static readonly float[] PresetTritanopia           = { 0.75f, -0.4f, 0.65f, 0.1f, 0.6f, 0.35f, 0, 0, 1 };
    // Achromatopsia: gives red, green and blue clearly different brightness
    public static readonly float[] PresetAchromatopsia        = { 1, 0, 0,          0, 0.65f, 0.9f,       0, 0.3f, 1 };
    // Blue cone monochromacy: blue still works a little, so red/green differences are moved into blue
    public static readonly float[] PresetBlueConeMonochromacy = { 1, 0, 0,          0, 1, 0,              0.6f, -0.5f, 0.9f };

    // Returns the 9 values for a preset
    public static float[] GetPresetValues(ColorBlindPreset p)
    {
        switch (p)
        {
            case ColorBlindPreset.Deuteranomaly: return PresetDeuteranomaly;
            case ColorBlindPreset.Protanomaly: return PresetProtanomaly;
            case ColorBlindPreset.Deuteranopia: return PresetDeuteranopia;
            case ColorBlindPreset.Protanopia: return PresetProtanopia;
            case ColorBlindPreset.Tritanomaly: return PresetTritanomaly;
            case ColorBlindPreset.Tritanopia: return PresetTritanopia;
            case ColorBlindPreset.Achromatopsia: return PresetAchromatopsia;
            case ColorBlindPreset.BlueConeMonochromacy: return PresetBlueConeMonochromacy;
            default: return PresetOff;
        }
    }

    // Updates a single mixer value, clamps between -1 and 2, applies to shaders, and saves
    public static void SetMixer(int index, float value)
    {
        mixer[index] = Mathf.Clamp(value, -1f, 2f);
        Apply();
        Save();
    }

    // Turns the mixer on or off for the whole game world
    public static void SetApplyToWorld(bool on)
    {
        applyToWorld = on;
        Apply();
        Save();
    }

    // Copies a preset's 9 values into the mixer, then applies to shaders and saves
    public static void ApplyPreset(ColorBlindPreset newPreset)
    {
        preset = newPreset;
        float[] source = GetPresetValues(newPreset);

        for (int i = 0; i < 9; i++)
        {
            mixer[i] = source[i];
        }

        Apply();
        Save();
    }

    // Multiplies a colour by the 3x3 mixer matrix, used to recolour text
    public static Color Mix(Color c)
    {
        float r = Mathf.Clamp01(mixer[0] * c.r + mixer[1] * c.g + mixer[2] * c.b);
        float g = Mathf.Clamp01(mixer[3] * c.r + mixer[4] * c.g + mixer[5] * c.b);
        float b = Mathf.Clamp01(mixer[6] * c.r + mixer[7] * c.g + mixer[8] * c.b);
        return new Color(r, g, b, c.a);
    }

    // Sends the current values to the shaders as global values
    public static void Apply()
    {
        // The 3 mixer rows, read by the UI shader and by the whole-screen filter
        Shader.SetGlobalVector("_CM_Row0", new Vector4(mixer[0], mixer[1], mixer[2], 0f));
        Shader.SetGlobalVector("_CM_Row1", new Vector4(mixer[3], mixer[4], mixer[5], 0f));
        Shader.SetGlobalVector("_CM_Row2", new Vector4(mixer[6], mixer[7], mixer[8], 0f));

        // 1 = the whole-screen filter runs the mixer over the game world, 0 = it leaves the screen alone
        Shader.SetGlobalFloat("_CM_World", applyToWorld ? 1f : 0f);

        if (Changed != null)
        {
            Changed();
        }
    }

    // Saves settings to PlayerPrefs so they persist between sessions
    public static void Save()
    {
        PlayerPrefs.SetInt("colorblind.preset", (int)preset);
        PlayerPrefs.SetInt("colorblind.applyToWorld", applyToWorld ? 1 : 0);

        for (int i = 0; i < 9; i++)
        {
            PlayerPrefs.SetFloat("colorblind.mixer" + i, mixer[i]);
        }

        PlayerPrefs.Save();
    }

    // Loads settings from PlayerPrefs; defaults are "no change"
    public static void Load()
    {
        preset = (ColorBlindPreset)PlayerPrefs.GetInt("colorblind.preset", 0);
        applyToWorld = PlayerPrefs.GetInt("colorblind.applyToWorld", 0) == 1;

        for (int i = 0; i < 9; i++)
        {
            mixer[i] = PlayerPrefs.GetFloat("colorblind.mixer" + i, PresetOff[i]);
        }

        // Remove the old filter's saved values (type / mode / strength) from the previous version
        PlayerPrefs.DeleteKey("colorblind.type");
        PlayerPrefs.DeleteKey("colorblind.mode");
        PlayerPrefs.DeleteKey("colorblind.strength");
    }

    // Runs automatically before any scene loads, so the saved choice applies in every scene with no object needed
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void LoadAtStart()
    {
        Load();
        Apply();
    }
}
