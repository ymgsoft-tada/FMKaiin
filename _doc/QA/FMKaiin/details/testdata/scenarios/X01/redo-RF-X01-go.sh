#!/bin/sh
# go.sh <v101|v110> <シナリオ…>   X01 の run.sh と、X01 のドライバー（scen/X01/driver。読むだけ）で、担当 RF の作業フォルダーへ流す
W=<作業フォルダー>
V=$1; shift
[ $V = v101 ] && export X01_SRC=$W/src101/Ishikai/FMKaiin/FMKaiin/bin/Debug || export X01_SRC=$W/src/Ishikai/FMKaiin/FMKaiin/bin/Debug
UITEST_WORK=$W/run/RF/x01/$V QA_SCENARIOS=$W/scen/RF/x01/$V QA_DB_DIR=$W/db sh $W/scen/X01/run.sh "$@"
