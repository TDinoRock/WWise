# Pandemonium — Design Foundation

Living document. Decisions are agreed with the user; **Open** items are not yet decided.

## Core
- 4-player **co-op**, friendly fire **off**.
- A **series of puzzle rooms**; each room needs all four characters to solve before the group continues.
- Fixed, hand-built rooms. Everything is **real time** on a grid.

## Characters
Abilities happen **automatically when the character steps into the square** (no button), except the Wizard's fairy.
**Abilities live on the characters** (`PaladinAbilities`, `RogueAbilities`, `WizardAbilities`, `RangerAbilities`): the character checks what is on the square and acts on it. Objects are passive (they only block or offer actions like Open/Unlock/Defeat); e.g. the Paladin decides to push, the boulder only checks whether the square it would move into is free.
**Event squares are generic:** a character arriving on one does its own special action (Ranger: fires its arrow; Paladin/Rogue/Wizard: not decided yet).

| Character | Type | Abilities (on entering the square) |
|---|---|---|
| Paladin | melee | Defeats **ground monsters**; **shoves boulders** one square onward |
| Rogue | melee | **Unlocks locks**; **opens treasure chests** |
| Wizard | ranged | **Activates magic buttons/puzzles**; walks through and dissolves **hidden walls** (only the Wizard can); sends the **fairy** (tilt) |
| Ranger | ranged | On an **event square**, **shoots** in the facing direction: hits **targets** and **flying enemies** at range (walls and solid objects stop the shot) |

## Goal of each room
- **Escape room:** solve the puzzles to open the way out; the room is done when all four players stand on the **exit**.
- **Treasure is optional**: chests give gold as an extra incentive; a room can always be finished without them.

### Wizard & fairy
- The Wizard's controller has a **tilt switch** instead of a fairy button. **Shaking/tilting** it toggles fairy mode.
- **Fairy mode on:** a fairy appears on the Wizard's square. The Wizard's four direction buttons stop moving the Wizard and become **fairy command buttons**:
  - **Up = Search**: the fairy wanders anywhere in the room, including over void/pit squares. It carries **its own light**, revealing the dark as it goes.
  - **Right = Light torch**: the fairy goes to a torch it can see and lights it (hovering over an unlit torch for several seconds lights it).
  - **Down = Mark event squares**: the fairy marks event squares it finds with a **glowing outline that stays for the rest of the room**. An **event square** is any square where something special happens when any character, or a specific one, steps on it.
  - **Left = Pick up**: the fairy flies to small items it can see (tag `FairyPickup`, e.g. keys), picks them up, and hands them to the Wizard when it returns. If the fairy is killed it drops what it carries.
- While the fairy is out the **Wizard stands completely still** and cannot move.
- **Fairy mode off (shake again):** the fairy **pathfinds back** to the Wizard and deactivates; the Wizard can move again **once the fairy arrives**.
- The fairy moves at the **same speed as the players**.
- Fairy flies **over gaps/pits**; **flying enemies** can kill it.
- **Fairy killed:** the Wizard can move again **immediately**; **30 s cooldown** before the fairy can be summoned again.
- The Wizard stays in the world and **can be attacked** while the fairy is out.
- (Replaces the earlier idea of steering the fairy directly with the direction buttons.)

## Tiles
- **Walkable** floor, **Wall** (blocks movement and light), **Pit/Chasm** (blocks walking; the fairy can fly over).
- Objects on tiles so far: boulders, torches, enemies, doors, small pickups (keys).
- **Small pickups** (tag `FairyPickup`, e.g. keys): only the fairy picks them up. **Collectables** (tag `Collectable`, e.g. a bag of gold, later): only players pick them up.
- **Solid** obstacles block movement **and** light (walls). **Transparent** obstacles block movement but let light through.

## Enemies
- **Ground enemies**: defeated by the **Paladin** (stepping into their square).
- **Flying enemies**: defeated by the **Ranger** (arrows). They also threaten the fairy.
- Enemies **patrol**; they **chase** anything within a small circular sight radius.
- What happens when an enemy reaches a player: **open**.

## Rooms
- **Size:** 120 x 32 squares at 32 x 32 px; 60 squares per monitor (camera orthographic size 16.875 on 1920x1080).
- **Room 1 (test + escape):** left monitor = **test gallery**, one lane per character showing its abilities; right monitor = **escape room**, four gates in a row (monster -> Paladin, lock -> Rogue, hidden wall -> Wizard, door opened by a target across a pit -> Ranger), then the exit. Chests are optional side rewards.
- Each room starts **completely dark**; only character lights and lit torches reveal it. The whole room is on screen.
- Solving the puzzle **opens a door** to the next room. A room may have **1, 2 or 4 doors**; they **all open together**, and each leads to a **different room** (branching paths).

## Tags & layers (confirmed; best practice: keep categories separate)
- Abilities are on the character scripts (not tag checks on objects); tags still identify things (e.g. only `Fairy` lights a `Torch`).
- Tags: `Paladin`, `Ranger`, `Rogue`, `Wizard`, `Fairy`, `GroundEnemy`, `FlyingEnemy`, `Boulder`, `Torch`, `Door`, `FairyPickup`, `Collectable`.
- Layers: `Floor`, `SolidObstacle` (blocks light), `TransparentObstacle`, `Pit`, `Players`, `Fairy`, `GroundEnemies`, `FlyingEnemies`, `Projectiles`.
- Unity allows one tag and one layer per object.

## Grid rules
- Pressing a direction always **turns the character to face it**, even if the move is blocked (wall, pit, ...).
- **Holding** a direction keeps walking.
- **All characters move at the same speed.**
- **Players can stack** on the same square.
- Obstacles and players never share a square: a boulder **cannot be pushed** into a square a character occupies.

## Vision
- One shared screen: **one Unity window stretched across both monitors**.
- Walls block light, so you can't see around corners.
- Darkness is **visual only**; game logic ignores it.
- Explored areas **do not** stay revealed; they return to dark.
- Torches, once lit, **stay lit**.

## Audio
- Four separate outputs (Primary/Secondary/Tertiary/Quadernary) already working, set in the main menu.
- Open: what each player hears privately vs. on shared speakers.

## Input
- Each player has **their own Arduino controller**: North, East, South, West + Action. Wizard's controller adds a tilt switch (toggles fairy mode).
- Keyboard fallback for development (layouts TBD).
- Ardity (serial) package is imported and compiling.

## Open questions
1. Ranger arrow: travel speed/range, what stops it (walls, boulders), does it fly over pits, can it hit switches/torches, cooldown?
2. Enemy contact with a player: consequence?
3. Torches: what does lighting one do besides light (open doors, part of a puzzle)? How many seconds to light?
4. Per-player audio: which sounds are private vs. shared?
5. Arduino message format and how each controller is identified (one COM port per player).
