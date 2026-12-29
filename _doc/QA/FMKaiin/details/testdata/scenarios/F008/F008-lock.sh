#!/bin/sh
# lock.sh <シナリオ名> <鍵の SQL> : G12 のシナリオの作業フォルダーの DB に、合図（result/lockon.png）で鍵をかけ、lockoff.png で外す
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
H=$W/run/G12/tools/QaHidden.exe; J=$W/run/G12/tools/QaJet.exe; R=$W/run/G12/$1
PW="$(grep AppDBPassword $W/src/Ishikai/FMKaiin/FMKaiin/AppConst.cs | sed 's/.*"\(.*\)".*/\1/')"
"$H" "$J" lock "$(cygpath -w $R/Data.db)" "$PW" "$(cygpath -w $R/result/lockon.png)" "$(cygpath -w $R/result/lockoff.png)" "$2" 300
