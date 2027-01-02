#!/bin/sh
# dumpall.sh <DB> <出力フォルダー> : 全部の表を QaJet で書き出す（パスワードはツリーから読む。ファイルには書かない）
# 環境変数: QA_ROOT（検査する版のツリー Ishikai/FMKaiin。AppConst.cs のパスワードを読む）、QA_JET（QaJet.exe。F020/QaJet.cs を csc でビルドしたもの）、
#   QA_HIDDEN（QaHidden.exe。書かなければ <UITEST_WORK>/_driver/QaHidden.exe。tools/run-ui.sh が作るもの）
H="${QA_HIDDEN:-${UITEST_WORK:?UITEST_WORK か QA_HIDDEN を書いてください}/_driver/QaHidden.exe}"
J="${QA_JET:?QA_JET に QaJet.exe の場所を書いてください}"
PW="$(grep AppDBPassword "${QA_ROOT:?QA_ROOT に検査する版のツリーを書いてください}/FMKaiin/AppConst.cs" | sed 's/.*"\(.*\)".*/\1/')"
[ -n "$PW" ] || { echo "パスワードを AppConst.cs から読めません"; exit 2; }
mkdir -p "$2"; cp "$1" "$2/_src.db"
for t in t_kaiin t_kaiin_kaihi t_kaiin_shinryoka t_kaiin_gakkai t_kaiin_ido t_kaiin_chosei t_hikiotoshi t_mamis_log t_mamis_log_detail t_basic t_iryokikan t_iryokikan_shinryoka t_kaihi t_tantosha t_shinryoka t_gakkai t_ishikai t_bank_code t_bank t_shisetsugyomu t_kaisetsushutai; do
  "$H" "$J" dump "$(cygpath -w "$2/_src.db")" "$PW" "$(cygpath -w "$2/$t.tsv")" "SELECT * FROM $t ORDER BY ID_Auto" || echo "dump失敗 $t"
done
