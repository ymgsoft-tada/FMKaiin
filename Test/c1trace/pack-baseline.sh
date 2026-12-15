#!/bin/sh
# C1 での出力（PDF）と、そのとき C1 に渡された値の記録を、1 つの zip にまとめて、Test/baseline/C1 に残す。
# C1 を外した後に、新しい帳票エンジンの出力を比べる元にする（比べるのは replay.sh --baseline）。
#
# 使い方（Git Bash）:
#   sh Test/c1trace/pack-baseline.sh <名前> <束の名前>
#     例: FMK_DUMP=1 sh Test/c1trace/run.sh Test/scenarios/R-01b.txt all_R-01b
#         sh Test/c1trace/pack-baseline.sh all_R-01b R-01b
#   <名前> は、run.sh に渡した名前（FMK_DUMP=1 を付けて実行したもの）。
#
# 行うこと:
#   1. Test/baseline/C1/<束の名前>.zip を作る（同じ名前の zip があれば、作り直す）。Git に入れるのは、この zip。
#      中身は、dump.txt（値の記録）、pdf-order.txt（PDF を保存した順）、out/*.pdf（C1 が保存した PDF）。
#   2. PDF を、Test/baseline/C1 にも写す（同じ名前の PDF があれば、置き換える）。
#      こちらは、開いて見るためのもので、Git には入れない（.gitignore に書いてある）。
#
# 前提:
#   作業フォルダーは、build.sh・run.sh と同じ（環境変数 C1TRACE_WORK。既定は %TEMP%/FMKaiinC1Trace）。
#   zip は、Windows の tar.exe で作る。別の場所にある場合は、環境変数 WINTAR に指定する。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="${C1TRACE_WORK:-$(cygpath -u "$TEMP")/FMKaiinC1Trace}"
BASELINE="$ROOT/Test/baseline/C1"
WINTAR="${WINTAR:-/c/Windows/System32/tar.exe}"
NAME="$1"
PACK="$2"

if [ -z "$NAME" ] || [ -z "$PACK" ]; then
  echo "使い方: sh Test/c1trace/pack-baseline.sh <名前> <束の名前>" >&2
  exit 2
fi
case "$NAME$PACK" in
  */*|*\\*|.*)
    echo "名前に、フォルダーの区切りと先頭の「.」は使えません: $NAME $PACK" >&2
    exit 2
    ;;
esac
RUN="$WORK/run/$NAME"
if [ ! -f "$RUN/dump.txt" ]; then
  echo "値の記録がありません: $RUN/dump.txt（FMK_DUMP=1 を付けて run.sh を実行してください）" >&2
  exit 2
fi
if [ ! -f "$RUN/pdf-order.txt" ] || [ ! -s "$RUN/pdf-order.txt" ]; then
  echo "PDF を保存した順がありません: $RUN/pdf-order.txt（run.sh が書きます。シナリオが PDF を保存していないと、空になります）" >&2
  exit 2
fi
# 順に書いてある PDF が、すべてあること
MISSING=0
for p in $(tr -d '\r' < "$RUN/pdf-order.txt"); do
  if [ ! -f "$RUN/out/$p" ]; then
    echo "PDF がありません: $RUN/out/$p" >&2
    MISSING=1
  fi
done
if [ $MISSING -ne 0 ]; then
  exit 2
fi
if [ ! -f "$WINTAR" ]; then
  echo "tar.exe が見つかりません: $WINTAR（環境変数 WINTAR に指定してください）" >&2
  exit 2
fi
if [ ! -d "$BASELINE" ]; then
  echo "置く先のフォルダーがありません: $BASELINE" >&2
  exit 2
fi

# zip は、作業フォルダーに作ってから、置き換える（途中で失敗しても、前の zip が残るように）
TMP="$WORK/_pack"
mkdir -p "$TMP"
ZIP="$TMP/$PACK.zip"
if [ -f "$ZIP" ]; then
  rm -f "$ZIP"
fi
if ! (cd "$RUN" && "$WINTAR" -a -c -f "$(cygpath -w "$ZIP")" dump.txt pdf-order.txt out); then
  echo "zip を作れませんでした。" >&2
  exit 1
fi
mv -f "$ZIP" "$BASELINE/$PACK.zip"

COUNT=0
for p in $(tr -d '\r' < "$RUN/pdf-order.txt"); do
  cp -p "$RUN/out/$p" "$BASELINE/$p"
  COUNT=$((COUNT + 1))
done
echo "$PACK: $BASELINE/$PACK.zip（$(wc -c < "$BASELINE/$PACK.zip") バイト）、PDF $COUNT 本"
