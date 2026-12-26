#!/bin/bash
# Check the in-game guide against the game data and take a screenshot of every page. Needs build/ and your own saves in tests/saves/.
#   bash tests/guide.sh [WxH]
set -euo pipefail; cd "$(dirname "$0")/.."
bash tests/make.sh guide t8 "${1:-1280x720}"
powershell -NoProfile -ExecutionPolicy Bypass -File tests/par.ps1 -N guide -Max 120
grep -v '^  ' tests/run/guide/diag/panduan.txt     # PERIKSA = checks, SALAH = failures
ls tests/run/guide/diag/*.png | wc -l
