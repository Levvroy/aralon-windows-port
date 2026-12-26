# Testing

The tests run inside the real game. `tests/make.sh` copies a build, adds a diagnostic DLL, and loads your save. Put your own `.bin` save files in `tests/saves/` first.

| Command | What it checks |
|---|---|
| `bash tests/sweep.sh` | loads all 84 zones in 5 parallel processes and lists exceptions |
| `bash tests/guide.sh` | checks every skill text and level plan in the guide against the game data, and saves a screenshot of each page |
| `.venv/Scripts/python tests/war.py 30 3` | automated fights at level 30, threat level 3: five classes against the original rules |
| `.venv/Scripts/python tests/balance/sim.py asli,v3c 200` | loot simulation, original against rebalanced |

## Results

| Area | Result | Date |
|---|---|---|
| Zones | 84 of 84 load. `NullReferenceException` only in `ZoneInfo`, `LootableChest`, and `SpawnPoint`, when the tool jumps into an interior without using its door | 2026-12-26 |
| Doors | 245 used, no exceptions, no dead ends | 2026-12-26 |
| Main menu | text fits at five resolution and HUD size combinations | 2026-12-26 |
| Guide | 568 checks passed; 60 screenshots each at 1280x720 and 1024x768; opened, clicked and closed with real mouse input at 1280x720, 1280x800 and 1920x1200 | 2026-12-26 |
| Network | no connections in 60 seconds of zone changes | 2026-12-26 |
| Items | 499 items upgraded from tier 0 to 4, stats return exactly after unequipping | 2026-12-26 |
| Saves | process killed during a save, recovered on the next start | 2026-12-25 |
| Stability | 30 minutes, 498 zone changes, 650 MB peak | 2026-12-25, earlier build |
| Speed | 2880x1800, Intel Arc 140T, no VSync: 203 to 218 FPS with lighting, 383 without | 2026-12-25, earlier build |

## Balance

Strength against the original game at the same threat level, from automated fights. Each number comes from only 3 to 9 fights, so treat it as rough.

| | Warrior | Rogue | Mage | Ranger | Paladin |
|---|---|---|---|---|---|
| Level 30, threat 3 | 0.66 | 0.69 | 0.90 | 0.90 | 0.90 |
| Level 50, threat 5 | 1.17 | 0.81 | 0.81 | 0.65 | 0.75 |

1.00 means the fight is as hard as in the original. Lower is harder.

The spread between runs is large. A later level 30, threat 3 run with one fight per path gave 0.51 for the ranger and 2.38 for the warrior. Use these numbers to find outliers, not to compare classes.

## Not tested

- the main quest from start to finish
- long sessions by human players
- a physical controller (a virtual Xbox 360 controller was used)
- buying from the Karma shop after usage reporting was removed
- power loss during a save, and a full disk
