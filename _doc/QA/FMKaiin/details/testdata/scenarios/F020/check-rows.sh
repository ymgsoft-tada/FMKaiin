#!/bin/sh
# F020 の引落データを、会費設定から計算した行と 1 行ずつ比べる（部品は QaJet.cs と hiki.py）。
# 使い方: sh check-rows.sh <検査する版のツリー> <UITEST_WORK> <操作の前の DB> <シナリオの作業フォルダー> <作った月 2027/01,…> [会員コード,…]
#   例: sh check-rows.sh $TREE $WORK $QA_DB_DIR/qa-demo.db $WORK/F020-rows-demo 2027/01,2027/02,2027/03,2026/12,2025/04,2020/01,2030/12
#   F020-rows-boundary の月: 2026/12,2027/01,2026/11,2026/10,2027/04,2026/09,1990/01
#     （会員 5001 の 1 行だけ、QA-002 のために NG になる。直れば全部 ok）
#   F020-rows-load の月: 2026/12,2027/01,2026/11　　F020-remake: 2026/09 と、会員 10001,10004
# 先に tools/run-ui.sh でシナリオを流しておく（QaHidden.exe がその中にできる）。C# コンパイラーは環境変数 CSC、Python は QA_PYTHON。
HERE="$(cd "$(dirname "$0")" && pwd)"
TREE="$1"; WORK="$2"; H="$WORK/_driver/QaHidden.exe"; J="$WORK/_driver/QaJet.exe"
PW="$(grep AppDBPassword "$TREE/FMKaiin/AppConst.cs" | sed 's/.*"\(.*\)".*/\1/')"
[ -f "$J" ] || "$CSC" -nologo -nowarn:8012 -platform:x86 -target:exe "-out:$(cygpath -w "$J")" -r:System.Data.dll "$(cygpath -w "$HERE/QaJet.cs")"
mkdir -p "$WORK/_rows/before" "$WORK/_rows/after"
cp "$3" "$WORK/_rows/before.db"
for t in t_hikiotoshi t_kaiin t_kaiin_kaihi t_kaiin_chosei t_kaihi; do
  "$H" "$J" dump "$WORK/_rows/before.db" "$PW" "$WORK/_rows/before/$t.tsv" "SELECT * FROM $t ORDER BY ID_Auto"
  "$H" "$J" dump "$4/Data.db" "$PW" "$WORK/_rows/after/$t.tsv" "SELECT * FROM $t ORDER BY ID_Auto"
done
PYTHONIOENCODING=utf-8 "${QA_PYTHON:-python}" "$(cygpath -w "$HERE/hiki.py")" "$(cygpath -w "$WORK/_rows/before")" "$(cygpath -w "$WORK/_rows/after")" "$5" $6
