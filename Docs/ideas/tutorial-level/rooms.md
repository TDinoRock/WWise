# Tutorial_Level — room design (puzzle graphs)

Companion to `brief.md`. Geometry is free as long as every rule below holds. 1 unit = 1 square.

## Global layout
| Room | Cells (x) | Notes |
|---|---|---|
| A | 0..119 | left half 0..59 = left monitor (four corner cells + hallway), right half 60..119 = collective puzzle |
| B | 120..239 | cascade, spans both monitors |
| C | 240..359 | harder finale |
All rooms y 0..31 with a 1-thick outer brick wall. Rooms touch: A's right wall x=119, B's left wall x=120, etc.

**Room-to-room passage pattern** (RoomManager only moves the *other* players, so the entrance cell must be physically inside the new room):
- Exit gate in the old room's last floor column → 1-wide opening through the shared wall → `RoomEntrance` (Trapdoor art, `room` = new room) on the first floor cell inside the new room.
- Also put a `RoomEntrance` (room = old room) on the old room's side of the opening so players can walk back.
- B→C uses the `Stairs` prefab instead of Trapdoor for the entrance inside Room C. C's final Stairs: `loadSceneName = "Pandemonium_Level"`.

**Rules for every room**
- Pits are at least 2×2 (the pit RuleTile draws correct edges only on 2+ thick pits). Paint Floor under pits too.
- Every gate/lock/hidden wall/boulder/devil that guards a step sits in a 1-wide chokepoint, so it can't be walked around.
- Pre-lit torches (`Torch_Lit`) next to every puzzle object, exit and pit edge. Unlit torches (`Torch`) only where the fairy must light them.
- A `Sign` with a short hint label (ProximityLabel, shown only in a player's light) beside each puzzle, e.g. "Svetlana: step into the devil".
- Event squares used by the Ranger: set `isMarked = true` at build time unless the step is meant to need the fairy's Mark command. The Ranger shoots along the direction it **arrived from** — place the approach so arriving faces the target.
- Targets that feed a counter must not reset (`resetAfterSeconds = 0`), or one target could count twice.
- Timed gates use `Door.OpenFor(seconds)`; doors never close on an occupied square; buttons/targets can be re-triggered → no softlocks.
- Roaming enemies (`Imp`, `PatrolBat`) have `blocksMovement = false`. Patrol points are child Transforms of the enemy, placed on floor/pit cells.
- Keys: `Key` prefab, `itemName` = key name; locks/chests match by `keyName`. Keys dropped in pits return to spawn. Meeting the Rogue hands over every key.

## Room A
**Start squares:** Paladin top-left cell, Rogue bottom-left cell, Wizard top-right cell of the left half (fairy with the Wizard), Ranger bottom-right cell of the left half. Each corner cell ~20×11.

**Corner lessons** (each cell's only exit leads into a central hallway that runs to x=60):
1. **Paladin (TL):** exit corridor holds a `Devil` (step into it to defeat), then a `Boulder` at a corridor bend with a 1-square dead-end alcove straight ahead: pushing it into the alcove opens the bend.
2. **Rogue (BL):** a `Key` (itemName "Cell") lies in the cell; the exit is a `Lock` (keyName "Cell"). Optional `Chest` (no key) with gold in a corner.
3. **Wizard (TR of left half):** exit = `HiddenWall` (Wizard steps into it) → small chamber with a 2+ wide pit; an unlit `Torch` across the pit; fairy lights it → `Torch.onLit` → opens `Gate` 1 → `MagicButton` behind it → `onActivated` → opens exit `Gate` 2.
4. **Ranger (BR of left half):** `EventSquare` facing a `Target` across a 2+ wide pit; `onHit` → opens exit `Gate`.

**Collective puzzle (right half):** a hub with four seal alcoves and the exit `Gate` (to Room B) on the right wall. `PuzzleCounter` (required 4) → `onComplete` → exit Gate `Open`.
- Paladin seal: `Devil` in a dead-end alcove → `onDefeated` → counter `Add`.
- Wizard seal: `MagicButton` (stays active) → `onActivated` → `Add`.
- Ranger seal: `EventSquare` + `Target` across a pit → `onHit` → `Add`.
- Rogue seal: `Lock` (keyName "Seal") → `onUnlocked` → `Add`. Its `Key` "Seal" sits on a floor island inside a pit (fairy fetches it with Left = pick up; it goes to the Wizard; Wizard meets the Rogue to pass it).
**Bonus:** a second pit island with `Key` "Bonus"; a `PatrolBat` flies a fixed loop (4+ patrol points) around that island and the bonus `Chest` (`needsKey = true`, keyName "Bonus", goldInside 50). The fairy must time its grab past the bat, or the Ranger shoots the bat from an `EventSquare` whose line crosses the loop. Rogue opens the chest. Bonus is optional; never blocks the exit.
**Imp:** one `Imp` (Wander, radius 3) in the middle of the hub.

## Room B (cascade — every step unlocks the next; everyone is needed)
Entry: Trapdoor entrance at the left wall. A `Key` "B" lies in the entry hall (anyone picks it up and passes it to the Rogue).
1. **Paladin** defeats a `Devil` blocking the corridor to the Rogue's gate.
2. **Rogue** unlocks `Lock` "B" → opens the Ranger's lane.
3. **Ranger** lane: `EventSquare` aimed across a pit at a stationary `Bat` (flying monster, no mover) that guards the dark wing (bats kill the fairy). Arrow defeats it.
4. **Fairy** lights 3 unlit `Torch`es across pits in the dark wing → `PuzzleCounter`(3) → opens the torch `Gate`.
5. **Paladin** pushes a `Boulder` onto a `PressurePlate` (countsBoulders) → `onPressed` Gate W `Open`, `onReleased` Gate W `Close`. Add a `TriggerSquare` (resetBoulder = that boulder) near the boulder's start so a jammed boulder can be reset.
6. **Wizard** passes Gate W, presses `MagicButton` (`staysActive = false`, active ~10 s) → Gate T `OpenFor(10)`. During those 10 s the **Ranger** shoots a `Target` through Gate T from an `EventSquare` → `onHit` → opens the pit gate.
7. **Fairy** fetches `Key` "Stairs" from a pit island → Wizard → passes to **Rogue** → Rogue unlocks `Lock` "Stairs" in front of the exit → walk through to the Stairs entrance of Room C.
**Enemies:** `Devil`s on 2 chokepoints (only the Paladin clears them), 1–2 stationary `Bat`s over pits (only the Ranger clears them), one `Imp` in Chase mode (chaseRadius 4) roaming the boulder zone that must be lured away or defeated.

## Room C (harder; combines everything, tighter timing, more enemies)
1. **Twin plates:** two `PressurePlate`s + two `Boulder`s in the entry hall. `PuzzleCounter`(2): plate `onPressed` → `Add`, `onReleased` → `Remove`; `onComplete` → Gate C1 `Open`, `onUncomplete` → `Close`. A reset `TriggerSquare` per boulder.
2. **Dark gauntlet:** corridor between pits with two `PatrolBat`s crossing the corridor line. The Ranger shoots them from `EventSquare`s (timing). The fairy lights 2 unlit `Torch`es → `PuzzleCounter`(2) → Gate C2 `Open`.
3. **Timed relay:** `Key` "C" on a pit island (fairy fetch — only safe after the bats are gone) → Wizard → Rogue. Wizard's `MagicButton` (not staying) → Gate C3 `OpenFor(6)`; the Rogue must get through and unlock `Lock` "C" → opens the final hall.
4. **Final hall:** one `Imp` (Chase), two `Devil`s on chokepoints. A `Target` hidden behind a `HiddenWall`: Wizard reveals it, Ranger shoots it from an `EventSquare` → Gate C4 `Open` → final `Stairs` (`loadSceneName = "Pandemonium_Level"`).

## Paladin dialogue (DialogueTrigger → Paladin's SpeechBubble)
Voice events left empty (to-do for the user). Fire from `triggerOnStart` or a `TriggerSquare` (`onlyOnce`) / object event:
- Start of Room A: "Svetlana: We're split up! Everyone, clear your own cell and meet in the hall."
- Hub entry: "Four seals hold that door. One for each of us."
- First key picked up (KeyCarrier.onKeyPickedUp on any player is fine, or a TriggerSquare on the key's square): "A key! Only Valefar can use it — walk into Valefar to hand it over."
- Bonus chest seen (TriggerSquare near it): "That chest is locked tight... maybe Fungle's fairy can reach the other key."
- Room B entry: "Nothing here opens alone. Watch how each lock feeds the next."
- Room C entry: "Last stretch. Stay together and keep your timing sharp."

## No-skip checks (edit-mode)
Grid flood fill from each player's start: blocked = wall tiles, pit tiles, and every blocking GridObject that is still closed (gate not open, lock locked, hidden wall not revealed, boulder, monster not defeated). For each step, check with the previous steps solved: the next zone is NOT reachable before the step and IS reachable after it. Also check the final stairs of each room are unreachable at the start.
