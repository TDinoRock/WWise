# Colour-blindness filters — brief

## Goal
Make the game playable for colour-blind players (Fortnite-style correction) and give the team a simulation mode to check art and UI.

## Player/user experience
- In the **main menu**, next to Audio: a **Colour blind mode** section with a **type** dropdown (Off, Deuteranopia, Protanopia, Tritanopia, Achromatopsia), a **mode** choice (Correct / Simulate) and a **strength slider 0–10**.
- The choice is **remembered between sessions** (PlayerPrefs) and applies in every scene.
- **One setting for the whole screen** (both monitors).
- **Correct** (daltonization): shifts colours a colour-blind player can't tell apart into ones they can. **Simulate**: shows how the game looks with that type (for designers/testing).
- Achromatopsia: Simulate = greyscale; Correct = not meaningful (greyscale can't be corrected by colour shifts), so it falls back to boosting contrast or is simulate-only (decide during build).

## Scope
- **v1 must-have:** full-screen filter on both monitor cameras; 4 types; Correct + Simulate; 0–10 strength; menu controls; saved setting.
- **Out of scope:** per-monitor settings, per-element UI recolouring/palette swaps, symbols/patterns (the game already distinguishes objects by icon shape and labels).

## Constraints
- Unity 6000.5.7f1, URP 2D Renderer. Use built-in **Fullscreen Shader Graph** + **Full Screen Pass Renderer Feature** — **confirmed supported**: the 2D Renderer (Render Graph path, `Renderer2DRendergraph.cs:163, 205`) runs renderer features, including passes after post-processing; `Renderer2D.asset` already has an (empty) Renderer Features list.
- Colour maths: **Machado et al. (2009)** simulation matrices at severity 1.0 (linear RGB), daltonization = add the simulation error shifted into visible channels (error matrix [[0,0,0],[0.7,1,0],[0.7,0,1]]); achromatopsia = luminance (0.2126, 0.7152, 0.0722). Strength 0–10 lerps from original to the full effect.
- Simple, readable code; all settings public with tooltips.

## Integration
- `Assets/Settings/Renderer2D.asset` (renderer feature), new Shader Graph + material, a small settings script, `MainMenu` / audio menu UI (new section), `Intro_MainMenu` and `Pandemonium_Level` (both use the same renderer, so the filter applies everywhere).

## Done when
- Each type visibly changes the picture in both Simulate and Correct, and strength 0 = no change, 10 = full effect.
- The setting chosen in the menu is still active in the level and after restarting the game.
- Both monitors show the same filter; no visible seam.

## Open questions
- Achromatopsia in Correct mode: simulate-only, or a contrast boost?
- Menu layout: its own panel (like Audio) reached from the title screen?
