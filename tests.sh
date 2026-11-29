#!/bin/bash
# Lance les tests EditMode dans Unity (éditeur fermé) et résume le résultat.
# Unity reste parfois bloqué à la fermeture : on attend le fichier de résultats puis on arrête ce processus-là.
cd "$(dirname "$0")"
U="/c/Program Files/Unity/Hub/Editor/6000.6.11f1/Editor/Unity.exe"
rm -f TestResults.xml unity-tests.log
"$U" -batchmode -nographics -projectPath "$(pwd -W)\ProjectBuibuiAndRoques_Unity" -runTests -testPlatform EditMode -testResults "$(pwd -W)\TestResults.xml" -logFile "$(pwd -W)\unity-tests.log" >/dev/null 2>&1 &
PID=$!
for i in $(seq 1 110); do
  sleep 4
  [ -f TestResults.xml ] && break
  kill -0 $PID 2>/dev/null || break
done
sleep 6
kill $PID 2>/dev/null
grep -E "error CS" unity-tests.log | sort -u | cut -c1-240 | head -30
python - <<'PY'
import xml.etree.ElementTree as ET, os
if not os.path.exists('TestResults.xml'):
    print('pas de TestResults.xml'); raise SystemExit
r=ET.parse('TestResults.xml').getroot()
print('total',r.get('total'),'passed',r.get('passed'),'failed',r.get('failed'),'skipped',r.get('skipped'))
for tc in r.iter('test-case'):
    if tc.get('result')!='Passed':
        msg=tc.find('./failure/message')
        print('ECHEC',tc.get('fullname'))
        print('   ',(msg.text or '').strip().replace('\n',' | ')[:400] if msg is not None else '')
PY
