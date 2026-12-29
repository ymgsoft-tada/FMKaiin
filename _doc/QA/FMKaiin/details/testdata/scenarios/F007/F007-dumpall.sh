#!/bin/sh
# dumpall.sh <DB> <出力フォルダー> : 全部の表を QaJet で書き出す（パスワードはツリーから読む。ファイルには書かない）
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
H=$W/run/G12/tools/QaHidden.exe; J=$W/run/G12/tools/QaJet.exe
PW="$(grep AppDBPassword $W/src/Ishikai/FMKaiin/FMKaiin/AppConst.cs | sed 's/.*"\(.*\)".*/\1/')"
mkdir -p "$2"; cp "$1" "$2/_src.db"
for t in t_kaiin t_kaiin_kaihi t_kaiin_shinryoka t_kaiin_gakkai t_kaiin_ido t_kaiin_chosei t_hikiotoshi t_mamis_log t_mamis_log_detail t_basic t_iryokikan t_iryokikan_shinryoka t_kaihi t_tantosha t_shinryoka t_gakkai t_ishikai t_bank_code t_bank t_shisetsugyomu t_kaisetsushutai; do
  "$H" "$J" dump "$(cygpath -w $2/_src.db)" "$PW" "$(cygpath -w $2/$t.tsv)" "SELECT * FROM $t ORDER BY ID_Auto" || echo "dump失敗 $t"
done
