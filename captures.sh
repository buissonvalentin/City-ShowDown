#!/bin/bash
# Lance le jeu compilé en pilotage automatique : ./captures.sh [dossier] [-catalogue]
cd "$(dirname "$0")"
D="${1:-Captures}"
rm -rf "$D"; mkdir -p "$D"
"./Build/CityShowdown.exe" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -captures "$(pwd -W)/$D" $2 -logFile "$(pwd -W)/unity-player.log" >/dev/null 2>&1 &
PID=$!
for i in $(seq 1 ${ATTENTE:-220}); do
  sleep 3
  [ -f "$D/termine.txt" ] && break
done
sleep 2
kill $PID 2>/dev/null
ls "$D"
if [ -f "$D/erreurs.txt" ]; then echo "--- ERREURS"; cut -c1-300 "$D/erreurs.txt" | head -40; fi
if [ -f "$D/bilan.txt" ]; then cat "$D/bilan.txt"; fi
exit 0
