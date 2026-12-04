#!/bin/bash
# Duel d'essai à deux instances sur cette machine : ./duel.sh [dossier] [vitesse] [sprint]
# L'hôte (essai 1) ouvre un salon, l'invité (essai 2) le rejoint par 127.0.0.1 ; chacun est joué par le joueur
# automatique (l'invité sans ferme, pour faire vivre la bourse) et écrit son rapport essai-01.txt / essai-02.txt, avec un bloc DUEL.
cd "$(dirname "$0")"
D="${1:-EssaisDuel}"
VITESSE="${2:-20}"
SPRINT=""
[ "$3" = "sprint" ] && SPRINT="-duel-sprint"
mkdir -p "$D"
rm -f "$D/essai-01-termine.txt" "$D/essai-02-termine.txt" "$D/essai-01.txt" "$D/essai-02.txt"
"./Build/CityShowdown.exe" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -essai 1 -rapport "$(pwd -W)/$D" -vitesse $VITESSE -duel hote -duel-joueurs 2 $SPRINT -logFile "$(pwd -W)/unity-duel-hote.log" >/dev/null 2>&1 &
PID1=$!
sleep 4
"./Build/CityShowdown.exe" -screen-width 1280 -screen-height 720 -screen-fullscreen 0 -essai 2 -rapport "$(pwd -W)/$D" -vitesse $VITESSE -duel rejoint -duel-sans-ferme $SPRINT -logFile "$(pwd -W)/unity-duel-invite.log" >/dev/null 2>&1 &
PID2=$!
for i in $(seq 1 200); do
  sleep 3
  [ -f "$D/essai-01-termine.txt" ] && [ -f "$D/essai-02-termine.txt" ] && break
  kill -0 $PID1 2>/dev/null || kill -0 $PID2 2>/dev/null || break
done
sleep 2
kill $PID1 2>/dev/null
kill $PID2 2>/dev/null
for n in 01 02; do
  echo "== essai-$n"
  if [ -f "$D/essai-$n.txt" ]; then
    head -4 "$D/essai-$n.txt" | tail -1 | cut -c1-200
    sed -n '/^DUEL/,/^PHASE 3/p' "$D/essai-$n.txt" | cut -c1-260
    grep "^ANOMALIES\|ERREURS DU JEU" -A6 "$D/essai-$n.txt" | cut -c1-260
  else echo "pas de rapport"; fi
done
