# Intro tutorial level + new art — brief

## Goal
Teach each character's ability alone, then teamwork, then a cascading 4-player puzzle, using the new hand-drawn art everywhere.

## Player/user experience
**Play** now loads a new scene `Tutorial_Level` (Pandemonium_Level stays as the test room). Same rules as now: rooms start dark, each player carries a light, grid movement, Arduino controls.

**Room A (120×32, both monitors)**
- **Left monitor — four corner cells**, one per character, each starting in its own corner. Each cell's exit to the **central hallway** is blocked by that character's lesson:
  - **Svetlana (Paladin):** a devil guards the exit (defeat it), then a boulder blocks it (push it into an alcove).
  - **Valefar (Rogue):** picks up a key in the cell, unlocks the locked door to leave. Optional chest.
  - **Fungle (Wizard):** fairy lesson — the key-free exit is a hidden wall (dissolve it) and an unlit torch across a pit the fairy must light; a magic button opens the last gate.
  - **Darcy (Ranger):** stands on the event square and shoots the target across a pit; the hit opens the exit gate.
- The hallway leads right to the **right monitor — collective puzzle**: the exit door needs **four seals done** (one per character, in any order): Paladin defeats a devil, Rogue unlocks a lock (the key sits across a pit: the Wizard's fairy fetches it, the Wizard passes it to the Rogue by contact), Wizard presses a magic button, Ranger hits a target. All four done → door opens → Room B (camera slide like now).

**Room B (120×32, both monitors) — cascade puzzle**, each step unlocks the next, so everyone is needed:
1. Paladin defeats the devil blocking the Rogue's corridor.
2. Rogue unlocks the gate (key found in Room B, may need passing) to the Ranger's event square.
3. Ranger shoots the target with a **visible arrow** → opens the door to the Wizard's area.
4. Wizard presses the magic button / dissolves the hidden wall → opens the exit (stairs) for all.
- A bat (flying enemy) near the fairy's route that the Ranger can shoot.

**Throughout:** pits limit where players can walk (only the fairy flies over); **pre-lit torches** mark points of interest (puzzle objects, exits, pit edges).

## Scope
- **v1 must-have:**
  - New scene `Tutorial_Level` (Room A + Room B) built with the new tiles; build order Menu → Tutorial → Pandemonium_Level.
  - **Key carrying + passing:** any player picks up a key by walking onto it (fairy can still fetch keys for the Wizard). Stepping onto a teammate's square passes the key from whoever carries it to the one who doesn't. **Only the Rogue can use a key on a lock** (the key is used up). `Lock.needsKey` option (off in the old test room so it keeps working).
  - **All-seals counter:** small script that opens a door after N events (used by the collective puzzle).
  - **Visible arrow:** the Ranger's shot travels as an Arrow sprite before hitting.
  - **Art swap everywhere (both level scenes):**
    - Walls = Brick tiles (Brick_Normal, with Vined/Cracked/etc. as variety), floor = speckled pink floor, pits = the 3×3 Pit tile set (edges around a black hole), Netherrack bones/lava/spikes as floor decoration.
    - Characters: Svetka→Paladin, Valefar→Rogue, Fungle→Wizard, Darcy→Ranger with `WalkSpriteFlipper` (Front1/Front2); HUD portraits = Neutral pictures, names Svetlana/Valefar/Fungle/Darcy.
    - Objects: Boulder, Devil_A/Devil_Dead (ground monster), Bat_Flying/Bat_Dead (flying), Door (keyhole) = Lock, Gate tile = Door opened by targets/buttons, Chest_Closed/Open, Button_Red→Button_Green, Target_Red→Target_Green, Stairs = exit, Sign, Key, Torch_Unlit/Lit, Fairy wings flipping, HiddenWall tile.
- **Out of scope:** new enemy behaviour, audio for the tutorial, dialogue/talk animations, Back/Left/Right walk art.

## Constraints
Unity 6000.5.7f1, URP 2D, grid 1 unit = 1 square, rooms 120×32 (60 per monitor), simple readable scripts, public tooltipped fields, built-in components first, existing abilities stay on the characters.

## Integration
`MainMenu.gameScene` → Tutorial_Level; `RoomManager`/`Room`/`RoomEntrance` (room slide), `PlayerMover`, `RogueAbilities` + `Lock` (key), new `KeyCarrier`, `RangerAbilities` (arrow), `ShootingTarget`/`MagicButton`/`Monster`/`Door` events, new seal counter, AutoTiles (Floor/Wall/Pit), `PlayerPanel` (portraits), `Fairy`, `Torch`, `UIColorMixer` (labels on ColourMixed layer).

## Done when
- From Play, all four players can finish their corner cells, the collective puzzle and the cascade, reaching the stairs, with no player able to skip a step (verified in Play mode with keyboard input).
- A key passes between two players when one steps onto the other; only the Rogue can open a lock with it.
- Both scenes show only the new art (no placeholder squares or icons left).

## Update 2 (user additions)
- **Dialogue:** the Paladin's speech bubble (`Players/Paladin/TextToSpeech/Speech/Text`) gets a `SpeechBubble` script: `Say(text)`, line queue, typewriter letters, auto-hide after N seconds, plays Neutral/Talk flipping while talking. A `DialogueTrigger` (lines + speaker + only-once) can be fired by any UnityEvent (monster defeated, door opened…) or by a new **trigger square** a player steps on. Reusable for the other three characters later.
- **Bonus chest (Room A, right monitor):** ordinary route = the four seals open the exit. Bonus route = a second key sits across a pit on the bat's patrol route; the fairy grabs it (timing past the bat, or the Ranger shoots the bat first), the Wizard passes it to the Rogue, the Rogue opens the **locked bonus chest** (needs a key). Both routes lead on to Room B.
- **Enemies:** Room A = one bat flying a fixed loop around the bonus chest + one imp wandering randomly. Room B = strategic enemies (devils on chokepoints only the Paladin can clear, bats over pits only the Ranger can shoot, an imp that chases the nearest player and must be lured). New grid movers: patrol route, wander, chase-in-radius.
- **Room B = combos, not one task each:** e.g. Rogue unlocks the Ranger's lane → Ranger shoots the bat guarding the dark wing → fairy lights 3 torches there (lit wing opens a torch door) → Paladin pushes a boulder onto a pressure plate that holds a gate open for the Wizard → Wizard's magic button opens a gate for 10 s, during which the Ranger shoots a target through it → fairy fetches the final key across a pit → Wizard passes it to the Rogue → Rogue unlocks the stairs. **Timed parts can always be retried** (doors never close on a player, targets/buttons reset, keys dropped in pits return to their spawn) — no softlocks.
- **Room C (after Room B's stairs):** a harder, more complex puzzle combining everything above with tighter timing and more enemies; its stairs end the tutorial and load Pandemonium_Level.
- **Hand-editable maps:** every room is painted on normal Tilemaps (Floor / Walls / Pits / Decor) in the scene, the Tile Palette gets AutoTiles for brick walls, pink floor and the 3×3 pit set plus all single tiles, and every puzzle object becomes a **prefab** in `Assets/Prefabs` so rooms can be edited or extended by hand.

## Update 3 (user)
- **Object text boxes** (labels/signs) only appear while a player's light reaches them (within that player's light radius).
- **Audio for everything that has text:** each object text box and each dialogue line can play a Wwise event when it appears (routed like other sounds). Audio is a core navigation aid for visually impaired players — every new info-giving component gets an optional Wwise event field.
- **All players hear all text audio:** label announcements and dialogue lines play on every output (all four players). `ProximityLabel.onlyRevealingPlayerHears` exists but is off by default.
- **Enemy contact confirmed:** characters that can eliminate that enemy type defeat it on contact (Paladin vs ground enemies by default, set per enemy); anyone else is sent back to the entrance of the room they last came through.

## Update 4 (user)
- **All text bold, character spacing 10** (every TMP text in all scenes and prefabs; menu `Pandemonium/Text/Make All Text Bold + Spaced` re-applies it).
- **Torches: only the fairy lights them, and they stay lit.** No pre-lit torches (replaces "pre-lit torches mark points of interest"; `Torch` forces unlit at start). Demonstrated in the Wizard's corner cell: a torch Fungle can walk up to but can't light, with signs explaining the fairy's Light command.

## Update 5 (user)
- **Bat:** flies a set grid route (EnemyMover Patrol, patrol points = child Transforms, route drawn square-by-square in the Scene view) that guards the treasure chest; attacks the fairy within `fairyAttackRange` (1 square). Only arrows defeat it; touching it sends players back.
- **Imp:** not killed by arrows (Paladin only); wanders in a small area (radius 2).
- **Room A demo:** the Ranger's event square shoots along the bat's route; killing the bat makes the chest safe to reach.

## Decisions (defaults — say if you want different)
1. **Key passing:** a player steps onto a teammate's square; whoever carries the key gives it to the one who doesn't.
2. **Enemy contact:** an enemy touching a player sends that player back to the entrance they last came through (short flash, no lives). The Paladin defeats ground enemies by stepping into them; arrows defeat bats (and imps). Bats can kill the fairy (existing 30 s cooldown).

## Art choices (Stage 3)
- Tiles: WallTile = Brick_Normal, FloorTile = Room_r1c1 (plain pink), pits = `Assets/Art/Tiles/PitRuleTile.asset` (3×3 pit set; pits must be 2+ squares thick).
- Icons import at PPU 185 (Stairs/Trapdoor 370); walk sprites (Front1/2) at PPU 1100; Neutral/Talk portraits unchanged (HUD + Paladin bubble).
- EventSquare = Swirls (marked outline = Badge_Yellow); PressurePlate = Badge_Grey → Badge_Green; room entrance = Trapdoor; scene exit = Stairs; Door/gate = Gate tile; Lock = Door icon; imp = Devil_B.
- Players stand on Front1 (Neutral is a portrait, too large for the grid). Rotate To Face off.
- Paladin's SpeechBubble is on the Paladin object; `bubble` = TextToSpeech, so portrait + bubble appear only while talking.
- Keys always flow to the Rogue on contact (`KeyCarrier.keyUserTag`), so a Rogue holding one key can still receive another.
- Editor tools: `Pandemonium/Art/Swap Art In Open Scene`, `Pandemonium/Art/Make Tutorial Prefabs From Open Scene` (prefabs in `Assets/Prefabs/Tutorial`).
- Room geometry/puzzle graphs: `rooms.md`.

## Build order + status (tick when verified)
1. [x] **Mechanics code** (3 parallel workers, exclusive files): keys by name + passing, locked lock/chest, state sprites (button/target/monster/torch), boulder reset, trigger squares + pressure plates, counters, timed doors; visible arrow, enemy movers, contact + send-back; speech bubble, dialogue triggers, proximity labels, audio through RoutedSound.
2. [x] **Compile + review** (Sonnet checker, 12 findings; fixed: per-source counter `AddOnce`, Open vs OpenFor, buttons pop up when not staying, boulders can't cover puzzle squares, triggers ignore the fairy, walking into an enemy sends back, fairy can't pass closed gates/locks, patrol points saved at start, speech bubble hides in Awake, keys passed before arrival actions).
3. [x] **Art + prefabs** (Pandemonium_Level swapped; old Lock needsKey off there): AutoTiles/RuleTile pit, palette, object prefabs with new art, characters (walk/talk flip, Rotate To Face off), HUD portraits, Pandemonium_Level swapped to new art.
4. [x] **Tutorial_Level Room A** (route check 51/51).
5. [x] **Room B** (36/36), 6. [x] **Room C** (24/24), 7. [x] menu wiring (Play → Tutorial_Level; build order Menu, Tutorial, Pandemonium_Level) + route checks + Play-mode smoke test (no errors, start dialogue, patrols, counter AddOnce, key flow to Rogue).
8. [ ] **Real 4-player playthrough with keyboard/Arduino** (user) — the "Done when" check.

Editor menus: `Pandemonium/Tutorial/Create Tutorial Level` (create-once), `Rebuild Room A|B|C (overwrites that room)`, `Check Room A|B|C Routes`, `Wire Menu And Build Settings`. Code in `Assets/Editor/Tutorial/`. Coordinates of every puzzle object: see the Room A/B/C builder files. After hand-editing a room, re-run its Check to confirm no skips — don't Rebuild it, or your edits are lost.

## Softlock rules
- Keys are matched to locks by name (empty name = any); the bonus key can't open main-route locks.
- Boulders have a reset (back to start square) so pressure-plate puzzles can't jam.
- Send-back: to the last entrance used, or the player's start square; cancels the step in progress and held input; the Wizard's fairy is recalled; keys are kept.
- Timed doors never close on an occupied square; targets/buttons can be re-triggered.
