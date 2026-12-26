#!/bin/bash
# make.sh <name> <mode> <WxH> : copy the build to tests/run/<name> (hard links) with the diagnostic DLL added. Files the game writes to are real copies.
set -euo pipefail; cd "$(dirname "$0")/.."; D=tests/run/${1:?name}; B=${SRC:-build}
[ -d tests/saves ] || { echo "STOP: put your own save files (*.bin) in tests/saves/" >&2; exit 1; }
rm -rf "tests/run/${1:?name}"; mkdir -p tests/run obj; cp -rl "$B" "$D"
# saves and settings must never stay linked to the build you play
rm -rf "$D/Aralon_Data/Documents" "$D/SaveBackup" "$D/Lang"; mkdir -p "$D/Aralon_Data/Documents"; cp -r "$B/Lang" "$D/Lang"; rm -f "$D/Aralon.ini" "$D/ReShade.log" "$D/Aralon_Data/output_log.txt"
"${CSC:-/c/Windows/Microsoft.NET/Framework/v3.5/csc.exe}" -nologo -nowarn:0162,0219 -target:library -out:obj\\PortDiag.dll -r:shell\\Shell_Data\\Managed\\UnityEngine.dll -r:$B\\Aralon_Data\\Managed\\Assembly-CSharp-firstpass.dll -r:$B\\Aralon_Data\\Managed\\PortWin.dll tests\\PortDiag.cs tests\\T1.cs tests\\T2.cs tests\\T3.cs tests\\T4.cs tests\\T5.cs tests\\T6.cs tests\\T8.cs tests\\T10.cs tests\\T11.cs tests\\T12.cs
M=$D/Aralon_Data/Managed; cp obj/PortDiag.dll "$M/"
powershell -NoProfile -ExecutionPolicy Bypass -File tests/inject.ps1 "$(cygpath -w "$PWD/$B/Aralon_Data/Managed/Assembly-CSharp-firstpass.dll")" "$(cygpath -w "$PWD/obj/PortDiag.dll")" "$(cygpath -w "$PWD/obj/firstpass.diag.dll")" >/dev/null
cp --remove-destination obj/firstpass.diag.dll "$M/Assembly-CSharp-firstpass.dll"
for f in ReShade.ini AralonVisual.ini reshade-shaders/Shaders/AralonLight.fx; do [ ! -f "$B/$f" ] || cp --remove-destination "$B/$f" "$D/$f"; done
mkdir -p "$D/diag"; cp --remove-destination tests/saves/*.bin "$D/Aralon_Data/Documents/"; echo "$2" > "$D/diag/mode.txt"
printf '[Settings]\nWidth=%s\nHeight=%s\nFullscreen=0\nVSync=0\nVolume=0\n' ${3%x*} ${3#*x} > "$D/Aralon.ini"
