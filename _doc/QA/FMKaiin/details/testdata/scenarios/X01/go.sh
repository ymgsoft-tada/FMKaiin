#!/bin/sh
# go.sh <v101|v110> <シナリオ…>  QaHidden の枠の中で流す(run.sh が枠を取る)
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
V=$1; shift
[ $V = v101 ] && export X01_SRC=$W/src101/Ishikai/FMKaiin/FMKaiin/bin/Debug || export X01_SRC=$W/src/Ishikai/FMKaiin/FMKaiin/bin/Debug
UITEST_WORK=$W/run/X01/$V QA_SCENARIOS=$W/scen/X01/$V QA_DB_DIR=$W/db sh $W/scen/X01/run.sh "$@"
