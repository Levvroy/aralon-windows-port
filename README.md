![Aralon for Windows](docs/images/banner.jpg)

# Aralon for Windows

[![License: MIT](https://img.shields.io/badge/license-MIT-blue)](LICENSE)
![Unity 4.0.1f2](https://img.shields.io/badge/Unity-4.0.1f2-lightgrey)
![Windows](https://img.shields.io/badge/platform-Windows-lightgrey)

An unofficial native Windows port of the Android game *Aralon: Sword and Shadow HD* 4.53. It runs without an emulator, and adds PC controls, safer saves, and some new gameplay systems. The port was made from the compiled game, without its source code.

You need your own copy of the game. There are no game files in this repository and no builds to download.

![A mage and a warrior fighting](docs/images/combat.gif)

## Features

- Keyboard and mouse controls with rebindable keys, and XInput controller support
- Resolutions up to 2880x1800, borderless mode, adjustable HUD size, view distance, and field of view
- Crash-safe saves with five rotating backups, quick save, and quick load
- Optional screen-space lighting through ReShade
- Magic items, elite enemies, 15 class paths, mastery, a workshop, hunting contracts, and threat levels
- An in-game guide to the five classes, their skills, and the combat formulas
- A minimap built from the game's own maps
- A quest navigator: enemy positions, the route across areas, and what is needed on the way, for every quest that can be started
- English and Indonesian. The full Indonesian text is a translation of the game script, so this repository only carries a short sample

The gameplay additions change the balance of the original. Loot variety and elites can be turned off, and the threat level starts at 0.

Two bugs in the original are fixed as well: palace doors that led to missing scenes and locked the player out, and an input freeze after pressing Escape in a dialog. The original usage reporting is removed.

## Screenshots

The original phone HUD, still available as an option, and the PC HUD:

![Phone HUD and PC HUD](docs/images/hud-comparison.jpg)

The in-game guide:

![In-game guide](docs/images/guide.gif)

| Adventurer's Book | PC settings |
|---|---|
| ![Adventurer's Book](docs/images/adventurers-book.jpg) | ![PC settings](docs/images/pc-settings.jpg) |

## Building

You need Windows, Git Bash, Python 3, ffmpeg, Unity 4.0.1f2, and your own APK and OBB. Follow [docs/BUILDING.md](docs/BUILDING.md) to set these up, then run:

```bash
bash build.sh
```

## How it works

The game code is .NET bytecode and the assets are Unity files, so neither has to be translated from ARM. Only the engine around them is replaced.

```mermaid
flowchart LR
  A[APK + OBB] --> C[Assets]
  A --> D[Game assemblies]
  C -->|convert| G[Windows build]
  D -->|patch| G
  S[src/] -->|compile| G
  F[Empty Unity player] --> G
```

The build switches 2,794 asset files to the Windows target and converts 714 textures and 26 audio files. It then patches the game's bytecode to call the code in `src/`. Each patch checks the code it is about to replace, and the build stops if it does not match. Seven mobile-only types missing from the Windows engine are replaced by a small shim.

More in [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Notes from development

**Saves.** The game overwrote two files in place, so a crash between them broke the save. [`PortSaveCore.cs`](src/PortSaveCore.cs) writes both as one journaled pair. I tested it by killing the process in the middle of a save.

**Loot balance.** A [simulation](tests/balance) using the game's own formulas showed that my first loot system made players 2.0 to 4.2 times stronger than in the original. After rebalancing it was 1.13 to 1.34 times, up to level 40. The simulation ignored active skills, though. Automated fights in the real game put mages at 0.4 times their original strength, so I lowered the threat levels and gave mages a bonus.

**Resolution.** The interface only knew a fixed list of phone screens. It now lays itself out at a virtual size it understands, while the world renders at full resolution.

**Wrong skill descriptions.** The original text for Fury swaps its Strength and defense numbers, and Judgement 2 claims 0 damage. The in-game guide shows the real values.

## Testing

All 84 zones load, and 245 doors were used without an exception or a dead end. A 30-minute run with 498 zone changes on an earlier build did not crash. At 2880x1800 on an Intel Arc 140T, the village runs at 203 to 218 FPS with lighting on.

The main quest has not been played from start to finish, and no physical controller has been tested. Methods and full results are in [docs/TESTING.md](docs/TESTING.md).

## Repository layout

```
src/      C# code added to the game
tools/    asset converter, bytecode patchers, exe resource editors
patches/  byte patches, with the reason for each one
game/     files shipped next to the exe
tests/    in-game test driver, zone sweep, balance simulation
docs/     architecture, build steps, test results
```

Code comments and tool output are mostly in Indonesian.

## Credits

Aralon is made by Crescent Moon Games, who are not involved in this project. Its code, art, music, and name belong to their owners.

I set the goals, chose the features, and made the design decisions.

The code in this repository is under the [MIT License](LICENSE). See [NOTICE.md](NOTICE.md) for what that does not cover.
