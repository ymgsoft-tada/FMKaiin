#!/bin/sh
# cmp.sh <シナリオ>  両方の版の出力（out）と DB を比べる。X01 の cmp.sh と同じことを、担当 RF の作業フォルダーで行う（道具は scen/X01/tool。読むだけ）
W=<作業フォルダー>
T=$W/scen/X01/tool; A=$W/run/RF/x01/v101/$1; B=$W/run/RF/x01/v110/$1; X=$W/run/RF/x01/cmp/$1; mkdir -p $X; PY="$W/py/Scripts/python -W ignore -X utf8"
echo "### $1 : $(tail -1 $A/driver.log) / $(tail -1 $B/driver.log)"
for f in $A/out/*; do n=$(basename $f)
  case $n in
  *.pdf) [ -f $B/out/$n ] && $PY $T/pdfcmp.py $f $B/out/$n ${2:-6} || echo "$n 1.1.0 に無い";;
  *.xls|*.xlsx) b=${n%.*}; $T/npoi/XlDump.exe $f $X/$b.a > $X/$b.err 2>&1; $T/npoi/XlDump.exe $B/out/$b.xlsx $X/$b.b >> $X/$b.err 2>&1; $PY $T/xldiff.py $X/$b.a $X/$b.b ${2:-3};;
  *) cmp -s $f $B/out/$n && echo "$n バイトまで同じ ($(wc -c < $f))" || { echo "$n 違う"; diff $f $B/out/$n | head -${2:-6}; };;
  esac
done
