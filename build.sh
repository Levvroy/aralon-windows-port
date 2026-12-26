#!/bin/bash
# Build the port from your own copy of the game. See docs/BUILDING.md.
#   input/  your .apk and .obb        shell/  empty Unity 4.0.1f2 Windows player
# Output: build/Aralon.exe. Set OUT=name to build into another folder.
set -euo pipefail; cd "$(dirname "$0")"
PY=.venv/Scripts/python; [ -x $PY ] || PY=$PY.exe; PORT="$PY tools/apkport/apkport.py"
CSC="${CSC:-/c/Windows/Microsoft.NET/Framework/v3.5/csc.exe}"; OUT=${OUT:-build}
PS="powershell -NoProfile -ExecutionPolicy Bypass -File"; OWN="Assembly- P31RestKit PortShim PortWin"
stop(){ echo "STOP: $*" >&2; exit 1; }
[ -f $PY ] || [ -f $PY.exe ] || stop "no .venv, see docs/BUILDING.md"
[ -d shell/Shell_Data ] || stop "shell/Shell_Data not found, see docs/BUILDING.md"
[ ! -e "$OUT" ] || stop "$OUT already exists. Move it away first (it may hold your saves)."

if [ ! -d data ] || [ ! -d managed ]; then
  APK=$(ls input/*.apk) || stop "no .apk in input/"; OBB=$(ls input/*.obb) || stop "no .obb in input/"
  [ -d managed ] || { $PY - "$APK" <<'P'
import sys,zipfile,os
z=zipfile.ZipFile(sys.argv[1]); p='assets/bin/Data/Managed/'; n=[x for x in z.namelist() if x.startswith(p) and x.endswith('.dll')]
os.makedirs('managed.tmp',exist_ok=True)
for x in n: open('managed.tmp/'+os.path.basename(x),'wb').write(z.read(x))
os.rename('managed.tmp','managed'); print(len(n),'managed assemblies extracted')
P
  }
  [ -d data ] || $PORT data --apk "$APK" --obb "$OBB" --out data
fi

mkdir -p obj patched; cp managed/*.dll patched/
$PORT patch --dll managed/Assembly-CSharp-firstpass.dll --spec patches/aralon-4.53-win.json --out obj/firstpass.il.dll
"$CSC" -nologo -target:library -out:patched\\PortShim.dll src\\PortShim.cs src\\PortInfo.cs
$PS tools/retarget.ps1 -In obj\\firstpass.il.dll -Out obj\\Assembly-CSharp-firstpass.dll
SRC=""; for n in Win Pad Plus SaveCore Loot Lang Hud Skin Build Hunt Forge Book Codex CodexData Map MapData Nav Info; do SRC="$SRC src\\Port$n.cs"; done
"$CSC" -nologo -target:library -out:patched\\PortWin.dll -r:shell\\Shell_Data\\Managed\\UnityEngine.dll -r:obj\\Assembly-CSharp-firstpass.dll -r:patched\\PortShim.dll $SRC
$PS tools/inject_win.ps1 obj\\Assembly-CSharp-firstpass.dll patched\\PortWin.dll patched\\Assembly-CSharp-firstpass.dll
$PORT refs --game patched --managed shell/Shell_Data/Managed --own $OWN

$PORT assemble --shell shell --data data --game patched --name Aralon --out "$OUT" --own $OWN
$PY tools/hide_dialog.py "$OUT/Aralon_Data/mainData"
$PY tools/dpi_manifest.py "$OUT/Aralon.exe"
$PY tools/icon.py "$OUT/Aralon.exe"
$PY tools/exe_info.py "$OUT/Aralon.exe"
mkdir -p "$OUT/Lang"; cp game/lang/id.txt "$OUT/Lang/"
if [ -f game/lang/Bitter.ttf ]; then $PY tools/lang_tex.py; cp -r obj/tex "$OUT/Lang/"; else echo "NOTE: game/lang/Bitter.ttf not found, text inside pictures stays in English"; fi
cp game/README.txt game/CREDITS.txt "$OUT/"
if [ -f game/visual/d3d9.dll ]; then cp -r game/visual/. "$OUT/"; cp game/LICENSE-ReShade.txt "$OUT/"; else echo "NOTE: game/visual/d3d9.dll not found, building without the visual effects"; fi
$PORT check --out "$OUT"
echo "Done: $OUT/Aralon.exe"
