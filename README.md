# FpsDemo (Unity FPS Project)

FpsDemo is a Unity FPS project based on the Unity FPS Microgame, extended with a full round replay workflow that can be triggered from end-of-round menus.

## Table of Contents
- [Overview](#overview)
- [Tech Stack and Requirements](#tech-stack-and-requirements)
- [Quick Start](#quick-start)
- [Scene Flow](#scene-flow)
- [Controls](#controls)
- [Core Systems](#core-systems)
- [Replay System](#replay-system)
- [Project Structure](#project-structure)
- [Development and Build](#development-and-build)
- [Known Limits](#known-limits)
- [Credits and Notices](#credits-and-notices)

## Overview

This project includes core FPS gameplay systems:
- First-person movement, jump, crouch, sprint, aim, and shooting
- Weapon switching, ammo, and reload logic
- AI enemies (mobile and turret types)
- Objective-based win/lose game flow
- HUD and in-game UI
- Round-end replay button in both win and lose scenes

Primary goals:
- Keep the project easy to iterate as a gameplay sandbox
- Provide practical replay functionality without adding heavy file-based video systems

## Tech Stack and Requirements

- Unity Editor: `2022.3.62f3`
- Render pipeline: URP (`com.unity.render-pipelines.universal`)
- Major packages:
  - `com.unity.ai.navigation`
  - `com.unity.textmeshpro`
  - `com.unity.timeline`
  - `com.unity.probuilder`

Recommended environment:
- Windows 10/11
- Unity Hub
- Visual Studio or Rider (optional)
- Git

## Quick Start

1. Clone the repository:

```bash
git clone https://github.com/kovve/FpsDemo.git
cd FpsDemo
```

2. Open the root folder in Unity Hub (`Assets`, `Packages`, and `ProjectSettings` must be present).
3. Use Unity `2022.3.62f3`.
4. Let Unity finish the initial import and package restore.
5. Press Play.

## Scene Flow

Build scenes in `ProjectSettings/EditorBuildSettings.asset`:
- `Assets/FPS/Scenes/IntroMenu.unity`
- `Assets/FPS/Scenes/WinScene.unity`
- `Assets/FPS/Scenes/LoseScene.unity`
- `Assets/FPS/Scenes/MainScene.unity`

Typical flow:
1. `IntroMenu` -> start game
2. Enter `MainScene` combat
3. Reach objectives (win) or die (lose)
4. Go to `WinScene` or `LoseScene`
5. Click `Replay` to replay the previous combat round

## Controls

Default keyboard and mouse mappings (from `ProjectSettings/InputManager.asset`):
- Move: `W/A/S/D`
- Look: mouse movement
- Fire: left mouse
- Aim: right mouse
- Jump: `Space`
- Sprint: `Left Shift`
- Crouch: `C`
- Reload: `R`
- Switch weapon: mouse wheel or `Q/E`
- Direct weapon select: `1` to `9`
- Pause menu: `Tab` (also `P` is mapped)
- Cancel/back: `Esc`

Gamepad input is also configured (move/look axes, trigger fire/aim, jump, switch weapon, pause).

## Core Systems

- `GameFlowManager`
  - Handles win/lose transitions and end-scene loading.
- `PlayerCharacterController` and `PlayerInputHandler`
  - Handles player movement and input processing.
- `WeaponController` and `ProjectileStandard`
  - Handles weapon firing, ammo state, and projectile behavior.
- `EnemyController` with `EnemyMobile` and `EnemyTurret`
  - Handles enemy perception, movement, aiming, and attacks.
- `ObjectiveManager`
  - Tracks objective completion and completion events.
- UI scripts under `Assets/FPS/Scripts/UI`
  - Handles HUD, menu navigation, and user feedback.

## Replay System

### User-facing behavior

- `Replay` buttons are available in both win and lose menus.
- Clicking replay loads the original combat scene and starts playback.
- Playback returns automatically to the original result scene.
- `Esc` exits playback early and returns to result scene.

### Main replay scripts

- `Assets/FPS/Scripts/UI/Replay/RoundReplaySession.cs`
  - Stores replay mode and last replay payload in memory.
- `Assets/FPS/Scripts/UI/Replay/RoundReplayRecorder.cs`
  - Records actor samples and gameplay events during normal play.
  - Finalizes and stores replay data on win/lose events.
- `Assets/FPS/Scripts/UI/Replay/RoundReplayPlayer.cs`
  - Disables live combat systems in playback mode.
  - Reconstructs actor states and event timing from recorded data.
- `Assets/FPS/Scripts/UI/Replay/ReplayLastRoundButton.cs`
  - Enables/disables replay button and triggers playback scene loading.

### Data and timing model

- Time-based replay (timestamp-driven), not frame-number replay.
- Actor state sampling includes:
  - Position, rotation, camera pitch
  - Health and active weapon state
  - Camera and weapon presentation values
  - Animator-related values used by replay logic
- Event streams include:
  - Fire events
  - Projectile spawn and impact events
  - Loot/pickup drop events
- During playback:
  - Actor transforms are interpolated between samples
  - Events are triggered by replay time
  - Projectiles and VFX are reconstructed as visual playback objects

### Scope

- Only the most recent completed round is stored.
- Data is memory-only for the current process.
- Restarting the game clears replay data.

## Project Structure

```text
Assets/FPS/
  Animation/   enemy and weapon animations
  Art/         models, materials, textures, UI assets
  Audio/       audio assets
  Prefabs/     gameplay and manager prefabs
  Scenes/      Unity scenes
  Scripts/
    AI/        enemy AI, detection, navigation
    Game/      shared gameplay infrastructure and events
    Gameplay/  player, weapon, projectile, pickups
    UI/        HUD and menu systems
      Replay/  replay-specific logic
```

Assembly definitions:
- `Assets/FPS/Scripts/AI/fps.AI.asmdef`
- `Assets/FPS/Scripts/Game/fps.Game.asmdef`
- `Assets/FPS/Scripts/Gameplay/fps.Gameplay.asmdef`
- `Assets/FPS/Scripts/UI/fps.UI.asmdef`

## Development and Build

For quick script compile checks (outside Unity play mode):

```bash
dotnet build fps.Game.csproj
dotnet build fps.UI.csproj
```

Notes:
- These checks are useful for C# compile validation.
- Unity dependency/version warnings can appear in `dotnet build` output and are not always functional regressions.

Recommended manual verification after gameplay changes:
1. Complete one round (win and lose paths).
2. Use `Replay` from result scenes.
3. Validate actor motion, firing, impacts, drops, and return flow.

## Known Limits

- Replay stores one round only.
- Replay data is not persisted to disk.
- Replay is gameplay reconstruction, not a lossless frame capture.
- Complex animation-driven actors (for example HoverBot) should receive focused regression testing after replay-related changes.

## Credits and Notices

- This project is built on top of Unity FPS Microgame assets and architecture.
- Third-party notice file:
  - `Assets/FPS/Third-PartyNotice.txt`

