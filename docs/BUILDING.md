# Building

Everything you add in these steps is ignored by Git.

## You need

- Windows with Git Bash and .NET Framework 3.5 (for its `csc.exe`)
- Python 3 and ffmpeg on `PATH`
- Unity **4.0.1f2** with your own licence; the free version is enough
- Your own copy of Aralon HD **4.53**

| File | SHA-256 |
|---|---|
| APK | `9e0667773c8c89ed62bf9fb6502f9ddca5f06bdc8676275a99cf175d0c2138b7` |
| OBB | `6ab01107d531c92f8441757d8f41eb9f6513381b8811ba5ba3e9b53a3dc5b622` |

Other versions stop at the patch step, because the assembly hash will not match.

## Steps

1. **Add the game.** Put the `.apk` and `.obb` in `input/`.

2. **Install the Python packages.**

   ```bash
   python -m venv .venv
   .venv/Scripts/python -m pip install -r requirements.txt
   ```

3. **Build the empty Windows player.** Create a new project in Unity 4.0.1f2 and copy `tools/shell-project/Assets/` into it.
   - Unity Pro: choose **Port > Build Shell**.
   - Unity Free: the menu item applies the settings and saves `Assets/Shell.unity`, then reports that scripted builds need Pro. Choose **File > Build Settings**, add `Assets/Shell.unity`, select **Windows x86**, and build as `Shell.exe`.

   Copy `Shell.exe` and `Shell_Data` into `shell/`. Run `Shell.exe` once and check that `Shell_Data/output_log.txt` contains `PortShell OK 4.0.1f2`.

4. **Add the lighting (optional).** Download `ReShade_Setup_6.9.1.exe` from [reshade.me](https://reshade.me). You do not need to run it.

   ```bash
   .venv/Scripts/python tools/reshade.py path/to/ReShade_Setup_6.9.1.exe
   ```

5. **Translate the text inside pictures (optional).** Put `Bitter.ttf` (variable font, OFL, from Google Fonts) in `game/lang/`. The build then redraws tab icons, combat words, and map names in Indonesian from your own game files.

6. **Build.**

   ```bash
   bash build.sh
   ```

The first run also converts the assets. The result is `build/Aralon.exe`.

`build.sh` never overwrites an existing `build/`, because your saves are in `build/Aralon_Data/Documents`. Use `OUT=build2 bash build.sh` to build next to it.

## If something is installed elsewhere

| Variable | Default |
|---|---|
| `CECIL` | `C:\Program Files (x86)\Unity\Editor\Data\Managed\Mono.Cecil.dll` |
| `CSC` | `/c/Windows/Microsoft.NET/Framework/v3.5/csc.exe` |

The exe is not signed. Windows may warn about it.
