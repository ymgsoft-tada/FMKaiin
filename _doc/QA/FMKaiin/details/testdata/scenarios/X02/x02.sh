#!/bin/sh
# x02.sh <作業名> <DB> <版:シナリオ>…   同じフォルダーで版を入れ替えながら動かす(前の版からの更新)。
#   版の入れ替えは、消さずに上書きのコピーで行う(Data.db・backup・out・user.config は残る)。1 段ごとに Data.db の写しを残す。
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
if [ -z "$QA_IN_SLOT" ]; then
  QA_IN_SLOT=1 exec $W/run/X01/_driver/QaHidden.exe --limit run "${QA_LANES:-2}" "$(cygpath -w /usr/bin/sh)" "$0" "$@"
fi
NAME=$1; DB=$2; shift 2
A=$W/run/X01/x02/$NAME
if [ -e "$A" ] && [ -z "$X02_CONT" ]; then echo "もうあります: $A"; exit 2; fi
mkdir -p "$A/app" "$A/log"
if [ "$DB" != none ] && [ -z "$X02_CONT" ]; then [ -f "$W/db/$DB.db" ] && cp "$W/db/$DB.db" "$A/app/Data.db" || cp "$W/scen/X01/db/$DB.db" "$A/app/Data.db"; fi
n=${X02_CONT:-0}; cur=
for s in "$@"; do
  v=${s%%:*}; sc=${s#*:}; n=$((n+1))
  if [ "$v" != "$cur" ]; then
    [ $v = v101 ] && SRC=$W/src101 || SRC=$W/src
    robocopy "$(cygpath -w $SRC/Ishikai/FMKaiin/FMKaiin/bin/Debug)" "$(cygpath -w $A/app)" //E //IS //IT //XF Data.db Data.ldb xData.db err.log "*.pdb" "*.xml" //XD backup //NFL //NDL //NJH //NJS > /dev/null
    [ $? -ge 8 ] && { echo "コピーに失敗"; exit 1; }
    cp $W/scen/X01/driver/UiDriver.exe "$A/app/"; cur=$v
  fi
  (cd "$A/app" && $W/run/X01/_driver/QaHidden.exe "$(cygpath -w "$A/app/UiDriver.exe")" "$(cygpath -w $W/scen/X01/x02/$sc.txt)" "result-$n" 900 > "$A/log/$n-$v-$sc.log" 2>&1)
  echo "$n $v $sc rc=$? $(tail -1 "$A/log/$n-$v-$sc.log")"
  cp "$A/app/Data.db" "$A/log/$n.db"
done
