#!/bin/bash
# Résumé compact du rapport d'équilibrage
f=/c/Dev/City-ShowDown/ProjectBuibuiAndRoques_Unity/Logs/equilibrage-rapport.txt
grep -E "^=====|^--- |SCORE|population|argent |bonheur|défis :" "$f" | sed -e 's/  (aisés.*logements/ logements/' | head -${1:-80}
