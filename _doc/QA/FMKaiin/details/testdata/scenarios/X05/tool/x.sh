# X05 の道具（sh で . して読み込む）。流し方は README.md
# 先に入れる環境変数（どれも必須）
#   X05_T   検査する版の FMKaiin のフォルダー（Test/qa-run-ui-x05.sh を X05-run-ui.patch で作ってあるもの）
#   X05_S   このフォルダー（シナリオと tool がある所）の写し
#   X05_X   作業の根。枝番 L ごとに <X05_X>/<L> が作業フォルダーになる
#   X05_DB  写しの DB（qa-demo.db・qa-load.db）のフォルダー
#   X05_PY  python.exe（共通の指示の仮想環境のもの）
#   X05_JET QaJet.exe（scenarios/F020/QaJet.cs を csc でビルドしたもの）
#   X05_QC  kill-* の命令を足した QaCommands.cs（tools/proposed/QaCommands.cs に X05-kill.patch を当てたもの）
T=${X05_T:?X05_T}; S=${X05_S:?X05_S}; X=${X05_X:?X05_X}; DBD=${X05_DB:?X05_DB}; PY=${X05_PY:?X05_PY}; J=${X05_JET:?X05_JET}; QC=${X05_QC:?X05_QC}
PW=$(grep AppDBPassword $T/FMKaiin/AppConst.cs | sed 's/.*"\(.*\)".*/\1/')
PS32='C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe'
PYQ=$(cygpath -w "$PY")
H(){ if [ -f $X/${L:?L}/_driver/QaHidden.exe ]; then echo $X/$L/_driver/QaHidden.exe; else echo $X/L1/_driver/QaHidden.exe; fi; }
# run <シナリオ...>（QA_REUSE=<作業フォルダーの名前> で、前のシナリオの作業フォルダーをそのまま使う）
run1(){ (cd $T && UITEST_WORK=$X/${L:?L} QA_SCENARIOS=$S QA_DB_DIR=$DBD QA_PYTHON="$PYQ" QA_COMMANDS=$QC sh Test/qa-run-ui-x05.sh "$@"); }
run(){ run1 "$@"; }
# dump <DB> <出力.tsv>
dump(){ [ -n "$1" ] && [ -n "$2" ] || { echo dump: 引数; return 2; }; mkdir -p $X/out; "$(H)" "$PS32" -NoProfile -NonInteractive -ExecutionPolicy Bypass -File "$(cygpath -w $S/tool/dumpall.ps1)" -Db "$(cygpath -w $1)" -Out "$(cygpath -w $2)" -Password "$PW" -Tmp "$(cygpath -w $X/out/tmp-$L.db)"; }
base(){ [ -f $X/out/base-$1.tsv ] || dump $DBD/$1.db $X/out/base-$1.tsv; }
# cmpdb <もとのDB名> <シナリオ> [-lu]   もとの写しと、シナリオの後の DB を比べる
cmpdb(){ base $1; dump $X/$L/$2/Data.db $X/out/$L-$2.tsv && PYTHONIOENCODING=utf-8 $PY -I $S/tool/diffall.py $X/out/base-$1.tsv $X/out/$L-$2.tsv $3; }
# lockrun <シナリオ> <鍵の SQL> [最長の秒]   シナリオの capture lockon で鍵をかけ、capture lockoff で外す
lockrun(){ D=$X/$L/$1; touch $X/stamp-$L; ( n=0; until [ -f $D/driver.log ] && [ $D/driver.log -nt $X/stamp-$L ]; do n=$((n+1)); [ $n -gt 18000 ] && exit 1; sleep 0.2; done; "$(H)" $J lock "$(cygpath -w $D/Data.db)" "$PW" "$(cygpath -w $D/result/lockon.png)" "$(cygpath -w $D/result/lockoff.png)" "$2" ${3:-300} > $X/$L-$1-lock.log 2>&1 ) & LP=$!; run $1; if [ -f $D/driver.log ] && [ $D/driver.log -nt $X/stamp-$L ]; then mkdir -p $D/result; [ -f $D/result/lockon.png ] || touch $D/result/lockon.png; [ -f $D/result/lockoff.png ] || touch $D/result/lockoff.png; else kill $LP; fi; wait $LP; cat $X/$L-$1-lock.log; }
# 起動で止まった（150 秒たっても命令が 1 つも進まない）ドライバーを止める。止めるのは、自分の作業フォルダーの UiDriver.exe だけ
wd(){ sleep ${2:-150}; n=$(grep -c "" $1/result/timing.log 2>/dev/null); if [ -f $1/driver.log ] && [ "${n:-0}" -le 1 ]; then p=$(cygpath -w $1); powershell.exe -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='UiDriver.exe'\" | Where-Object { \$_.CommandLine -like '*$p\\UiDriver.exe*' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force; \$_.ProcessId }" >> $X/wd.log 2>&1; echo "$(date +%T) 起動で止まったので止めた: $1" >> $X/wd.log; fi; }
# srun <シナリオ> [鍵の SQL]   起動で止まったら、やり直す（3 回まで）。鍵の SQL があれば lockrun
srun(){ for i in 1 2 3; do touch $X/stamp-$L-wd; ( until [ -f $X/$L/$1/driver.log ] && [ $X/$L/$1/driver.log -nt $X/stamp-$L-wd ]; do sleep 1; done; wd $X/$L/$1 ) & WP=$!; if [ -n "$2" ]; then lockrun $1 "$2" 400; else run $1; fi; kill $WP 2>/dev/null; n=$(grep -c "" $X/$L/$1/result/timing.log 2>/dev/null); [ "${n:-0}" -gt 1 ] && return 0; echo "$1: 起動で止まった。やり直す ($i)"; done; }
# keep <シナリオ> <回> [もとのDB名]   結果を keep へ写す（driver.log・画像・DB の差）
keep(){ mkdir -p $X/keep; cp $X/$L/$1/driver.log $X/keep/$1-$2-driver.log; for p in $X/$L/$1/result/*.png; do [ -f "$p" ] && case "$p" in *lock*) ;; *) cp "$p" $X/keep/$1-$2-$(basename $p);; esac; done; [ -n "$3" ] && cmpdb $3 $1 > $X/keep/$1-$2-dbdiff.txt 2>&1; true; }
# hdump <DB> <出力>   引落データの表だけを書き出す（負荷用の DB は全表だと重いため）
hdump(){ mkdir -p $X/out; cp $1 $X/out/tmp-h-$L.db; "$(H)" $J dump "$(cygpath -w $X/out/tmp-h-$L.db)" "$PW" "$(cygpath -w $2)" "SELECT * FROM t_hikiotoshi ORDER BY ID_Auto"; }
