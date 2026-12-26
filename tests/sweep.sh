#!/bin/bash
# Load all 84 zones in parallel game processes and report exceptions. Needs build/ and your own saves in tests/saves/.
#   bash tests/sweep.sh [processes=5]
set -euo pipefail; cd "$(dirname "$0")/.."; J=${1:-5}; N=""
for ((i=0;i<J;i++)); do bash tests/make.sh sweep$i "loop 9 1 1.6" 1280x720; awk -v j=$J -v i=$i 'NR%j==i' tests/zones84.txt > tests/run/sweep$i/diag/zones.txt; N="$N,sweep$i"; done
powershell -NoProfile -ExecutionPolicy Bypass -File tests/par.ps1 -N "${N#,}" -Max 300
echo "zones OK: $(cat tests/run/sweep*/diag/sweep.txt | grep -cP '\tOK\t') / 84"
echo "exceptions by origin:"; cat tests/run/sweep*/diag/exc.txt 2>/dev/null | cut -f3 | sed 's/ |.*//' | sort | uniq -c || true
