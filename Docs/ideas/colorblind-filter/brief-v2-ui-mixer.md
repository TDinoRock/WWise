# Colour-blind UI colour mixer (v2) — brief

Replaces the v1 approach (whole-screen filter by default) after playtesting with colour-blind players.

## Goal
Let colour-blind players make the **interface** readable without changing the **game world's** colours, using a fully customisable colour mixer, with the four colour-blindness types as starting presets.

## Player/user experience
- Accessibility panel: a **Preset** dropdown (Off/Identity, Deuteranopia, Protanopia, Tritanopia, Achromatopsia), then a **channel mixer**: three rows **Red out / Green out / Blue out**, each with **R, G, B sliders** (how much of each input colour feeds that output). Picking a preset moves the 9 sliders, so players see what each preset changes and can fine-tune from there. A **Reset** button returns to Identity.
- The rainbow **preview swatches** in the panel update live (they are UI, so the mixer recolours them).
- Only chosen **canvases** change (menus, the HUD panels on both monitors) plus **world labels/signs** and **icons inside UI** (full-colour icon pictures are recoloured pixel by pixel, not just tinted).
- The old **whole-screen gameplay filter stays as an option**, off by default ("Also apply to the game world" toggle).
- All settings are saved between sessions and apply in every scene.

## Scope
- **v1 must-have:** 3x3 channel mixer (9 sliders) + 4 presets + reset; recolour on listed canvases (Images incl. icons, TextMeshPro text) and world labels; optional gameplay filter toggle; saved settings; live preview.
- **Out of scope:** per-player different settings, per-monitor different settings, recolouring gameplay sprites/tilemaps (only via the optional whole-screen filter).

## Constraints
- Unity 6000.5.7f1, URP 2D, uGUI + TextMeshPro. Simple, readable code; every setting public with tooltips; built-in components first.
- Presets for Deuteranopia/Protanopia/Tritanopia are the daltonization correction written as a single matrix: **I + E·(I − S)** (S = Machado simulation matrix, E = error-shift matrix used before), so they match what v1 did. Achromatopsia preset: a matrix that gives red, green and blue different brightness (a linear version of the hue-to-brightness idea).

## Integration
- `ColorBlindSettings` (extended with the 9 mixer values + "apply to world" flag), `AccessibilityMenu` (new controls), existing `ColorBlindFilter` shader + Full Screen Pass feature (kept, only enabled when the toggle is on).
- New: a UI shader that multiplies pixel colour by the mixer matrix (for UI Images/icons), and a small `UIColorMixer` component with a **Canvas list** (+ a list of world-label parents) that applies it: Images get the mixer material; TextMeshPro text colours are recalculated from their original colours.
- Canvases: `MainMenu` (Intro_MainMenu), `HUD Left Monitor`, `HUD Right Monitor`; world labels: the `Label` children in Pandemonium_Level.

## Done when
- Changing any slider recolours the preview swatches, menu, HUD panels (including their icons) and world labels immediately; gameplay sprites/tiles don't change unless the toggle is on.
- Each preset sets the 9 sliders; Reset gives identity (no change).
- Settings survive scene changes and restarts.
- Canvases not in the list are untouched.

## Update (v2.1)
- v1 controls removed (type / mode / strength). The "Also apply to the game world" toggle now runs the **same 9 mixer values** over the whole screen (`_CM_World`, `_CM_Row0..2`).
- When the world toggle is on, UIColorMixer skips camera-drawn canvases and world labels (the screen filter already covers them), so nothing is recoloured twice.
- Presets (enum `ColorBlindPreset`): Normal, Deuteranomaly, Protanomaly, Deuteranopia, Protanopia, Tritanomaly, Tritanopia, Achromatopsia, Blue cone monochromacy. "-anomaly" presets are about half-strength versions of the "-anopia" ones.

- **Binding is by Unity Layer** (replaces the canvas/parent lists): UIColorMixer.layers = `UI` + `ColourMixed` (layer 17). UI Images/text go on `UI`; world TextMeshPro labels go on `ColourMixed`. The layer of the object holding the Image/text counts, not its parent's.

## Open questions
1. Slider range: 0..1 per value, or −1..2 to allow the stronger presets (daltonization matrices have values outside 0..1)? Proposed: −1..2 with 0.05 steps.
2. World labels: bind by listing their parent objects (e.g. "Gallery Objects", "Escape Objects", "Signs", "Players") — OK?
