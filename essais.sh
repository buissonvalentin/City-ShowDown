#!/bin/bash
# Parties d'essai automatiques : ./essais.sh [dossier] [premier] [dernier] [vitesse] [-mode sprint|austerite|marathon|bacasable] [-mois N]
# Chaque partie contre-la-montre est jouée en accéléré par un joueur automatique, dans son propre lancement du jeu ;
# un rapport essai-NN.txt et quelques captures sont écrits dans le dossier.
cd "$(dirname "$0")"
D="${1:-Essais}"
PREMIER="${2:-1}"
DERNIER="${3:-20}"
VITESSE="${4:-20}"
mkdir -p "$D"
for n in $(seq $PREMIER $DERNIER); do
  NN=$(printf "%02d" $n)
  rm -f "$D/essai-$NN-termine.txt"
  "./Build/CityShowdown.exe" -screen-width 1600 -screen-height 900 -screen-fullscreen 0 -essai $n -rapport "$(pwd -W)/$D" -vitesse $VITESSE $5 $6 $7 $8 -logFile "$(pwd -W)/unity-essai.log" >/dev/null 2>&1 &
  PID=$!
  for i in $(seq 1 ${ATTENTE:-140}); do
    sleep 3
    [ -f "$D/essai-$NN-termine.txt" ] && break
    kill -0 $PID 2>/dev/null || break
  done
  sleep 2
  kill $PID 2>/dev/null
  if [ -f "$D/essai-$NN.txt" ]; then head -3 "$D/essai-$NN.txt" | tail -2; grep -A40 "^ANOMALIES" "$D/essai-$NN.txt" | sed -n '1,/^$/p' | cut -c1-230; else echo "essai $n : pas de rapport"; tail -5 unity-essai.log | cut -c1-200; fi
  sleep 4
done
