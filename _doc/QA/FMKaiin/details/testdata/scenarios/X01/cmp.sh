#!/bin/sh
# cmp.sh <シナリオ>  両方の版の出力(out)と DB を比べる
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
T=$W/scen/X01/tool; A=$W/run/X01/v101/$1; B=$W/run/X01/v110/$1; X=$W/scen/X01/cmp/$1; mkdir -p $X; PY="$W/py/Scripts/python -W ignore -X utf8"
echo "### $1 : $(tail -1 $A/driver.log) / $(tail -1 $B/driver.log)"
for f in $A/out/*; do n=$(basename $f)
  case $n in
  *.pdf) [ -f $B/out/$n ] && $PY $T/pdfcmp.py $f $B/out/$n ${2:-6} || echo "$n 1.1.0 に無い";;
  *.xls|*.xlsx) b=${n%.*}; $T/npoi/XlDump.exe $f $X/$b.a > $X/$b.err 2>&1; $T/npoi/XlDump.exe $B/out/$b.xlsx $X/$b.b >> $X/$b.err 2>&1; $PY $T/xldiff.py $X/$b.a $X/$b.b ${2:-3};;
  *) cmp -s $f $B/out/$n && echo "$n バイトまで同じ ($(wc -c < $f))" || { echo "$n 違う"; diff $f $B/out/$n | head -${2:-6}; };;
  esac
done
$T/DbDump.exe "$(cygpath -w $A/Data.db)" $X/db.a.tsv "$QA_DB_PW"; $T/DbDump.exe "$(cygpath -w $B/Data.db)" $X/db.b.tsv "$QA_DB_PW"; $PY $T/dbdiff.py $X/db.a.tsv $X/db.b.tsv | grep -v '^同じ '
