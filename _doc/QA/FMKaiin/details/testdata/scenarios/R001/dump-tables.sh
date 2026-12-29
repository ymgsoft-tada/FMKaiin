#!/bin/sh
# R001〜R005 の check（kaiin_rep.py）が読む、DB の表を書き出す。シナリオを流す前に 1 回だけ行う。
# 使い方: sh dump-tables.sh <検査する版のツリー> <UITEST_WORK> <DB のフォルダー（qa-<組>.db がある所）> <組 demo|boundary|load>…
#   書き出す先は <UITEST_WORK>/_tables/<組>/<表>.tsv。読むのは DB の写しで、元の DB には触らない
#   QaHidden.exe は、<UITEST_WORK> で一度シナリオを流すとできる。C# コンパイラーは環境変数 CSC
#   部品の QaJet.cs は ../F020 にある
HERE="$(cd "$(dirname "$0")" && pwd)"
TREE="$1"; WORK="$2"; DBDIR="$3"; shift 3
H="$WORK/_driver/QaHidden.exe"; J="$WORK/_tables/QaJet.exe"
PW="$(grep AppDBPassword "$TREE/FMKaiin/AppConst.cs" | sed 's/.*"\(.*\)".*/\1/')"
mkdir -p "$WORK/_tables"
[ -f "$J" ] || "$CSC" -nologo -nowarn:8012 -platform:x86 -target:exe "-out:$(cygpath -w "$J")" -r:System.Data.dll "$(cygpath -w "$HERE/../F020/QaJet.cs")"
for s in "$@"; do
  mkdir -p "$WORK/_tables/$s"
  cp "$DBDIR/qa-$s.db" "$WORK/_tables/$s/copy.db"
  for t in t_kaiin t_kaiin_kaihi t_kaihi t_kaiin_ido t_kaiin_shinryoka t_shinryoka t_kaiin_gakkai t_gakkai t_ishikai t_iryokikan t_iryokikan_shinryoka t_shisetsugyomu t_kumicd t_kaisetsushutai t_tantosha t_bank_code t_basic; do
    "$H" "$(cygpath -w "$J")" dump "$(cygpath -w "$WORK/_tables/$s/copy.db")" "$PW" "$(cygpath -w "$WORK/_tables/$s/$t.tsv")" "SELECT * FROM $t ORDER BY ID_Auto" || echo "書き出せません: $s $t" >&2
  done
done
