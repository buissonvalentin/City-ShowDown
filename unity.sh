#!/bin/bash
# Lance une méthode d'éditeur en ligne de commande : ./unity.sh Classe.Methode [fichier-attendu]
# GRAPHIQUE=1 garde la carte graphique (pour les outils qui photographient des modèles).
# Unity reste parfois bloqué à la fermeture : on attend la fin (ou le fichier attendu) puis on arrête ce processus-là.
cd "$(dirname "$0")"
U="/c/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Unity.exe"
LOG="unity-$(echo "$1" | tr '.' '-').log"
rm -f "$LOG"
[ -n "$2" ] && rm -f "$2"
"$U" -batchmode ${GRAPHIQUE:+-force-d3d11} $([ -z "$GRAPHIQUE" ] && echo -nographics) -quit -projectPath "$(pwd -W)\ProjectBuibuiAndRoques_Unity" -executeMethod "$1" -logFile "$(pwd -W)\\$LOG" >/dev/null 2>&1 &
PID=$!
for i in $(seq 1 ${3:-150}); do
  sleep 4
  kill -0 $PID 2>/dev/null || break
  if [ -n "$2" ] && [ -f "$2" ]; then sleep 8; break; fi
  if grep -q "Batchmode quit successfully invoked" "$LOG" 2>/dev/null; then sleep 5; break; fi
done
kill $PID 2>/dev/null
grep -E "error CS|Exception|Compilation :|Inventaire|préparée|Décor" "$LOG" | sort -u | cut -c1-260 | head -30
