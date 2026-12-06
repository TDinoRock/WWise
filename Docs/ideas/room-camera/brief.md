# Room-to-room camera — brief

## Goal
The camera shows one puzzle room at a time and slides smoothly to the next room when the party moves on, instead of continuously chasing the group (which caused flicker against the dungeon walls).

## Player/user experience
- Each room fills both monitors (120 x 32 squares).
- Inside a room the camera **follows and zooms on the group** (Cinemachine Target Group framing), but never shows past that room's walls.
- When **one player goes through an entrance into another room, the other three follow automatically**, each through the entrance of that next room **closest to them** (a room may connect to the next room by 1, 2 or 4 entrances).
- The camera then **slides smoothly** (~1 s) to the new room.

## Scope
- **v1 must-have:** room areas defined in the scene; camera confined to the current room; smooth slide between rooms; other players brought into the new room through their nearest entrance; works with the two-monitor camera.
- **Out of scope:** fade/cut transitions, minimap, room streaming/loading, saving which rooms were visited.

## Constraints
- Unity 6000.5.7f1, URP 2D, Cinemachine 3.1.7 (keep Cinemachine).
- Simple, beginner-readable scripts, all settings public in the Inspector, built-in components first (Cinemachine cameras/blends, Confiner 2D, PolygonCollider2D).
- Two-monitor camera (`DualMonitorCamera`) must keep working.

## Integration
- `DualMonitorCamera`, CinemachineCamera + Target Group + Group Framing + Confiner 2D (confiner already fixed).
- `PlayerMover` (SnapTo / movement), `Door`, `RoomExit` (currently: room done when all 4 stand on the exit), `WizardFairy` (fairy must follow too or be recalled).
- Room layout / tilemaps.

## Done when
- Moving one player through an entrance moves the other three into the new room at their nearest entrance, and the camera slides to that room in about 1 s.
- Inside a room the camera follows/zooms on the group and never shows outside that room.
- No flicker in a room; tested in Play mode with all four players.

## Decisions (answered)
1. Other players **appear instantly** at the nearest entrance of the new room.
2. The first player is **not** frozen.
3. Entrances are a **designated room-entrance square** (separate from doors), so rooms can have closed and hidden doors inside them.
4. **Replaces** the old "all 4 on the exit" rule: one player through an entrance moves everyone. An entrance can also load the next scene (final exit).
5. If the fairy is out it is **recalled instantly** and the Wizard gets control back. While inactive the fairy **stays on the Wizard's position**, so it doesn't pull the Cinemachine Target Group.

## Design (v1)
- `Room`: one per room, with its own CinemachineCamera (follows the Target Group, Group Framing, Confiner 2D = this room's PolygonCollider2D). Only the current room's camera has high priority; the Cinemachine Brain's blend makes the ~1 s slide.
- `RoomEntrance`: a square inside a room. A character arriving on it while that room isn't current tells `RoomManager`.
- `RoomManager`: switches the current room, snaps the other players to their nearest entrance of the new room, recalls the fairy, raises the room camera's priority.
