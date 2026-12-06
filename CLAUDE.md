# Pandemonium (Unity + Wwise) — instructions for Claude

## Token budget: offload first
The user pays for every token in this conversation. Before doing work yourself, ask: can another agent, CLI or skill do it and hand back only a short result? If yes, delegate.

| Work | Send it to | How |
|---|---|---|
| Draft a new self-contained script | **Codex** (`mcp__codex__codex`), or **Antigravity** with `mode: "accept-edits"` (writes the files itself) | Describe the spec; ask for the code only. Then review and test it yourself in Unity. |
| Review scripts for bugs | **Codex** | Pass the files in `files` (its Windows sandbox can't read files itself). Ask for ≤8 terse bullets. |
| Questions needing lots of reading (Wwise / Ardity / URP / Input System package source, long logs) | **Antigravity** (`mcp__antigravity__antigravity`) | It reads files under `cwd` itself (read-only plan mode). Name the exact files; ask for a short answer. |

**Only Claude Code runs shell commands.** Antigravity and Codex must never run commands themselves (the Antigravity MCP server adds this rule to every prompt). If they need a search or command result, Claude Code runs it and passes the result or exact file paths in.
| Compile checks / tests while the Editor is **closed** | **Unity batch mode** | `powershell -File Tools/unity-batch.ps1` (`-Tests EditMode`, `-Method X.Y`). Refuses if the Editor is open. |
| Compile checks, tests, Play-mode verification | **`unity-tester` subagent** (Haiku, `.claude/agents/`) | Say what to verify; it returns PASS/FAIL + errors. Main agent reviews. |
| Web / docs / package-source research | **`researcher` subagent** (Haiku) | Ask a focused question; it returns a short sourced answer (may use Antigravity). |
| Broad codebase search | **Explore subagent** | Only the conclusion comes back. |
| Recurring workflow covered by a skill | **Skill** tool | Check the skill list before doing it by hand. |

**Spread the load:** when a task splits into independent parts, give them to different helpers in parallel: Codex (drafts/reviews, model `gpt-6-luna`), Antigravity (reading, or drafting with `mode: "accept-edits"`), and Haiku subagents (anything needing the Unity Editor). Don't send every part to subagents.

Do it yourself only when the work needs the live Unity Editor (Unity MCP: scene edits, Play-mode tests, renders) or is smaller than writing the delegation prompt.

Unity MCP `RunCommand` echoes the whole script back, so batch several checks/changes into one call, keep scripts short, and never send a one-line check on its own if it can join another call.

Keep chat replies short: results and required user actions only, no recaps.

## Project facts
- Unity 6000.5.7f1, URP 2D, new Input System only, .NET Framework API level (needed by Ardity serial).
- Scenes: `Intro_MainMenu` (title + audio settings menu) → `Pandemonium_Level` (grid room, 4 players).
- Design doc: `Docs/Pandemonium_Design.md` — read it before gameplay work; record new decisions there.
- Scripts: `Assets/Scripts/Audio` (AudioOutputManager, RoutedSound, AudioMenu), `UI/MainMenu`, `Player` (PlayerMover, KeyboardPlayerInput = keyboard + Arduino), `Lighting/GameLight`.
- User wants: simple readable scripts, built-in Unity components before custom scripts, all tunables public in the Inspector, comments explaining why.

## Wwise audio routing (don't break)
- 4 outputs: Primary/Secondary/Tertiary/**Quadernary** (spelling intentional) = ShareSets `System`, `System_Secondary`, ...
- Every Sound: dry path muted to `Dry (Muted)`; routed by game-defined aux sends `{Arena|Players}_{Output}_Send`. Emitters list all four outputs with per-output enable + level.
- After any Wwise routing change, verify `OverrideOutput`, `UseGameAuxSends`, `OverrideGameAuxSends` = True via WAAPI. Details: `WWise_WwiseProject/Tools/README.md`.

## Arduino (Ardity)
- One Arduino per player, each its own COM port → one `SerialController` per player GameObject, Message Listener = that player.
- Messages: `Up/Down/Left/Right`, optional `UpRelease` etc., Wizard tilt switch `0`/`1`.

## Version control
- Unity Version Control for small steps + Git/GitHub (`TDinoRock/WWise`) for big pushes. `.git` is in `ignore.conf`. Commit/push only when asked.
- `_PrototypeBackup/` holds the old arena prototype (outside Assets).
