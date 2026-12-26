# Architecture

```
APK + OBB ──► apkport data ──► data/ (Windows assets) ───────────────┐
    │                                                                │
    └──► managed/ ──► byte patches ──► retarget ──► inject ──► patched/ ──► build/
                                          ▲           ▲               ▲
                                     PortShim.dll  PortWin.dll   shell/ (empty Unity player)
```

## Asset conversion: `tools/apkport/`

Reads and writes Unity serialized files (version 9, no type tree) directly. It changes the target platform from 13 (Android) to 5 (Windows), and converts ETC1, PVRTC and RGBA4444 textures and MP3 audio. Each file has to survive a read-write round trip before it is written.

## Bytecode changes

| Step | Tool | What it does |
|---|---|---|
| 1 | `apkport patch` | 11 same-length byte patches from `patches/`. Checks the assembly hash and the old bytes first. Turns on the mouse and keyboard path the original developers left disabled. |
| 2 | `tools/retarget.ps1` | Points 7 missing `UnityEngine` types (`AndroidJavaClass`, `iPhoneKeyboard` and others) at `PortShim.dll`. Android features report "not available" instead of pretending to work. |
| 3 | `tools/inject_win.ps1` | Adds calls from game methods into `PortWin.dll`. Counts every match and stops if the number is unexpected. |

The added code lives in its own assembly. The game's assembly only gets short calls into it.

## Added code: `src/`

| File | Responsibility |
|---|---|
| `PortWin.cs` | startup, settings file, key bindings, mouse look, settings panel, virtual resolution |
| `PortPad.cs` | XInput controllers, borderless window |
| `PortPlus.cs` | view distance, field of view, FPS limit, Unstick, broken doors |
| `PortSaveCore.cs` | crash-safe saves |
| `PortSkin.cs` | draws all added interface from the game's own texture atlas and fonts |
| `PortHud.cs` | key prompts, slot labels, tooltips, loot feed |
| `PortLoot.cs` | magic items, elites, hunting streaks |
| `PortBuild.cs` | class paths, mastery, legendary powers, bestiary |
| `PortForge.cs` | workshop |
| `PortHunt.cs` | threat levels, contracts, returning enemies, companions |
| `PortBook.cs` | the Adventurer's Book panel |
| `PortCodex.cs` | the in-game guide: pages, skill numbers from the game data, level plan rules |
| `PortCodexData.cs` | guide text in English and Indonesian |
| `PortLang.cs` | translation from a text file: game data, `ui/` texts, `fmt/` patterns, pictures in `Lang/tex` |
| `PortMap.cs` | minimap, marker in the world, and quest directions on the map screen |
| `PortNav.cs`, `PortMapData.cs` | quest navigator: finds the next step and the route; the data file lists doors, NPCs, and chests per area |
| `PortShim.cs` | replacements for missing mobile types |
| `PortInfo.cs` | author name and link |

## Design decisions

**Virtual resolution.** The interface was written for a fixed list of phone screens. Calls to the screen size, mouse position, and camera projection go through `PortView`, which reports a height of 800 divided by the HUD scale. The interface lays itself out in that space while the camera renders at the real resolution.

**Save format is unchanged.** A magic item is stored only as an ID, `<original>~<tier><seed>`, and its stats are recalculated from the seed on load. Path and mastery bonuses are calculated when a stat is read and never written to the save. A build without magic items cannot load those item IDs.

**Saves are a pair.** Each slot has a world file and a player file that must match. The order is: write both temporary files and read them back, write a journal, replace both files, delete the journal. If the process dies before the journal exists, the old save is intact. If it dies after, the next start finishes the replacement.

**Lighting only during gameplay.** The game writes a marker colour into the top-left pixels while the player is in the world. The shader reads it, so menus, dialogs, and loading screens stay untouched.
