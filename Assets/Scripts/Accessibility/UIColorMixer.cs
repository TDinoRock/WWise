using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Recolours UI and labels on the chosen Unity Layers using the ColorBlindSettings colour mixer.
/// To recolour something, put its GameObject on one of the chosen layers (Inspector, top right "Layer").
/// Images get the UI/ColorMixer material (pixel by pixel, so icons work), text gets its colour multiplied by the mixer.
/// Note: the layer of the object that HAS the Image or text counts, not the layer of its parent.
/// </summary>
public class UIColorMixer : MonoBehaviour
{
    [Tooltip("Images and TextMeshPro text on these layers are recoloured. Default: UI and ColourMixed.")]
    public LayerMask layers;

    [Tooltip("Material using the \"UI/ColorMixer\" shader. Recolours images pixel by pixel, including icons.")]
    public Material mixerMaterial;

    [Tooltip("Turn off to leave images alone.")]
    public bool recolourImages = true;

    [Tooltip("Turn off to leave text alone.")]
    public bool recolourText = true;

    [Tooltip("Write each recoloured object's name and layer to the Console on every refresh. For debugging.")]
    public bool logRecolouredObjects = false;

    // Remember each text's own colour the first time we see it, so repeated refreshes never stack up
    private Dictionary<TMPro.TMP_Text, Color> originalTextColours = new Dictionary<TMPro.TMP_Text, Color>();

    private void OnEnable()
    {
        // Refresh whenever the mixer values change (for example from the menu sliders)
        ColorBlindSettings.Changed += Refresh;
    }

    private void OnDisable()
    {
        // Stop listening when this object is off so we never call into a dead object
        ColorBlindSettings.Changed -= Refresh;
    }

    private void Start()
    {
        Refresh();
    }

    // True when the object's layer is ticked in the layers box
    public bool IsOnChosenLayer(GameObject obj)
    {
        return (layers.value & (1 << obj.layer)) != 0;
    }

    /// <summary>
    /// Recolours every Image and text on the chosen layers using the current mixer.
    /// Call this again after spawning new UI or labels so they get recoloured too.
    /// </summary>
    public void Refresh()
    {
        bool worldOn = ColorBlindSettings.applyToWorld;

        // 1) UI images and UI text (anything drawn on a Canvas), including inactive ones
        UnityEngine.UI.Graphic[] graphics = Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsInactive.Include);
        foreach (UnityEngine.UI.Graphic g in graphics)
        {
            if (!IsOnChosenLayer(g.gameObject))
            {
                continue;
            }

            // When "Also apply to the game world" is on, the whole-screen filter already recolours
            // canvases drawn by a camera. Mixing them here too would recolour them twice.
            // Overlay canvases are drawn after that filter, so they still need the mixer.
            bool drawnByCamera = g.canvas != null && g.canvas.rootCanvas.renderMode != RenderMode.ScreenSpaceOverlay;
            bool mix = !(worldOn && drawnByCamera);

            // TMP text is also a Graphic, so check for it first
            TMPro.TMP_Text t = g as TMPro.TMP_Text;
            if (t != null)
            {
                RecolourText(t, mix);
            }
            else if (recolourImages && mixerMaterial != null)
            {
                // null puts the image back on Unity's default UI material
                g.material = mix ? mixerMaterial : null;
            }

            if (logRecolouredObjects)
            {
                Debug.Log("UIColorMixer: " + g.name + " (layer " + LayerMask.LayerToName(g.gameObject.layer) + ")", g);
            }
        }

        // 2) World text (TextMeshPro placed in the level, not on a Canvas).
        //    The camera draws it, so the whole-screen filter covers it when that is on.
        TMPro.TextMeshPro[] worldTexts = Object.FindObjectsByType<TMPro.TextMeshPro>(FindObjectsInactive.Include);
        foreach (TMPro.TextMeshPro t in worldTexts)
        {
            if (!IsOnChosenLayer(t.gameObject))
            {
                continue;
            }

            RecolourText(t, !worldOn);

            if (logRecolouredObjects)
            {
                Debug.Log("UIColorMixer: " + t.name + " (layer " + LayerMask.LayerToName(t.gameObject.layer) + ")", t);
            }
        }
    }

    // Sets a text's colour to its original colour, run through the mixer when mix is true
    private void RecolourText(TMPro.TMP_Text t, bool mix)
    {
        if (!recolourText)
        {
            return;
        }

        // Store the original colour only once, the first time this text is seen
        if (!originalTextColours.ContainsKey(t))
        {
            originalTextColours[t] = t.color;
        }

        if (mix)
        {
            t.color = ColorBlindSettings.Mix(originalTextColours[t]);
        }
        else
        {
            t.color = originalTextColours[t];
        }
    }
}
