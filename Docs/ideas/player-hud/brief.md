# Player HUD on both monitors — brief

## Goal
Each player gets a small info panel on the monitor where their character currently is, so they can see their own status without hunting for it.

## Player/user experience
- One panel per character: **name + icon**, **controller status** (Arduino connected / disconnected / keyboard), and **ability info**:
  - Wizard: fairy state (put away / out / returning / cooldown seconds) and keys carried.
  - Ranger: last shot result.
  - Paladin, Rogue: last action (e.g. "Pushed boulder", "Opened chest").
- Panels sit in the **bottom corners**. Each panel always uses the same corner and stack position; when two or more characters are on the same monitor they stack, so all four fit.
- A panel **moves to the other monitor** when its character crosses the seam between the two monitors.

## Scope
- **v1 must-have:** 4 panels, two Screen Space Overlay canvases (Target Display 1 and 2), panels switch canvas when their character crosses the seam, TextMeshPro text, values update live.
- **Out of scope:** health bars, inventories beyond keys, animations/fades, main menu changes (menu stays on monitor 1).

## Constraints
- Unity 6000.5.7f1, URP 2D, uGUI + TextMeshPro. Simple, beginner-readable code; all settings public with tooltips; built-in components first.
- Must work with `DualMonitorCamera` (left half = Display 1, right half = Display 2).

## Integration
- Reads from: `KeyboardPlayerInput` (arduinoConnected, useKeyboard), `PaladinAbilities` / `RogueAbilities` / `WizardAbilities` / `RangerAbilities` (lastAction), `WizardFairy` (fairyOut, fairyReturning, cooldownRemaining), `Fairy`/`Pickup` (keys carried by the Wizard), `DualMonitorCamera` / Camera.main (where the seam is).
- Icons from `Assets/Art/Icons/`.

## Done when
- All four panels show the right name/icon/status/ability text in Play mode.
- Moving a character across the seam moves its panel to the other monitor within a frame; no panels overlap.
- Wizard panel shows fairy cooldown counting down after the fairy is killed.

## Open questions
- Panel order/corner per character (proposed: Paladin bottom-left, Rogue above it; Ranger bottom-right, Wizard above it) — adjustable in the Inspector.
