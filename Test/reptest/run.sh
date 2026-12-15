#!/bin/sh
# 新しい帳票エンジンで、実際の帳票クラスを動かして PDF に保存し、出来たページを、C1 のときの出力と比べる。
#
# 画面を操作するシナリオ（Test/scenarios/R-01a.txt など）を、テスト用のビルド（build.sh）で実行する。
# 「PDF 作成」のたびに、テスト用のビルドが「描くものの一覧」を書くので、それを、残してある C1 の PDF
# （Test/baseline/C1/<束の名前>.zip）から作った一覧と、位置・文字・線の太さまで数値で比べる。
# 作った日時の文字は、数字の違いを見ない。
#
# 使い方（Git Bash）:
#   sh Test/reptest/run.sh [<束の名前> ...] [--compare-only] [--head <n>] [--tail <n>] [--tol <許す差 pt>] [--show <件数>]
#     例: sh Test/reptest/run.sh            # 残してある束すべて（R-01a・R-01b・R-01c）
#         sh Test/reptest/run.sh R-01c
#         sh Test/reptest/run.sh --compare-only --head 20 --tail 20
#   --compare-only  シナリオを実行せず、前の回に出来た一覧を比べ直す（比べ方だけを変えたとき）。
#   --head・--tail  先頭の n ページと末尾の n ページだけを比べる。付けなければ、全ページを比べる。
#                   時間がかかるのはシナリオの実行で、比べる時間は、全ページでも 1 帳票 1 秒ほどである。
#   <束の名前> は、Test/baseline/C1 の zip の名前で、同じ名前のシナリオ（Test/scenarios/<束の名前>.txt）を実行する。
#
#   結果は <作業フォルダー>/run/rep_<束の名前> に出る。
#     out/*.pdf                 新しいエンジンが保存した PDF（Microsoft Print to PDF）
#     dl/<連番>_<帳票の名前>.dl  新しいエンジンの「描くものの一覧」（PDF を保存した順）
#     compare/<PDF の名前>.txt   比べた結果
#   終了コードは、すべての帳票が合えば 0、シナリオが失敗するか、合わない帳票があれば 1。
#
# 前提:
#   先に build.sh を実行してあること。FMKaiin.exe を実行していないこと（二重に起動できないため）。
#   作業フォルダーは、build.sh と同じ（環境変数 REPTEST_WORK。既定は %TEMP%/FMKaiinRepTest）。
#   DB は Test/dummy/Data.db（架空のデータ）を使う。C1 の出力を残したときと同じ DB であること。
#   node と unzip が要る。
#
# 注意:
#   帳票に、実行した日で変わる内容（年齢など）があると、C1 の出力を残した日と違う日には、そこが合わなくなる。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="${REPTEST_WORK:-$(cygpath -u "$TEMP")/FMKaiinRepTest}"
BASELINE="$ROOT/Test/baseline/C1"
TOOLS="$ROOT/Test/c1trace"

NAMES=""
COMPARE_ONLY=0
COMPARE_OPT="--mask-created"
while [ $# -gt 0 ]; do
  case "$1" in
    --compare-only) COMPARE_ONLY=1; shift ;;
    --tol|--show|--head|--tail) COMPARE_OPT="$COMPARE_OPT $1 $2"; shift 2 ;;
    --*) echo "分からない指定です: $1" >&2; exit 2 ;;
    */*|*\\*|.*)
      echo "名前に、フォルダーの区切りと先頭の「.」は使えません: $1" >&2
      exit 2
      ;;
    *) NAMES="$NAMES $1"; shift ;;
  esac
done
if [ -z "$NAMES" ]; then
  for z in "$BASELINE"/*.zip; do
    [ -f "$z" ] && NAMES="$NAMES $(basename "$z" .zip)"
  done
fi
if [ -z "$NAMES" ]; then
  echo "残してある C1 の出力がありません: $BASELINE/*.zip" >&2
  exit 2
fi
for n in $NAMES; do
  if [ ! -f "$BASELINE/$n.zip" ] || [ ! -f "$ROOT/Test/scenarios/$n.txt" ]; then
    echo "束かシナリオがありません: $BASELINE/$n.zip、$ROOT/Test/scenarios/$n.txt" >&2
    exit 2
  fi
done
if [ $COMPARE_ONLY -eq 0 ] && [ ! -f "$WORK/bin/FMKaiin.exe" ]; then
  echo "テスト用のビルドがありません: $WORK/bin（先に sh Test/reptest/build.sh を実行してください）" >&2
  exit 2
fi

FAILED=0
for n in $NAMES; do
  RUN="$WORK/run/rep_$n"

  # 1. シナリオを実行する（実行の仕組みは、Test/c1trace/run.sh を使う。作業フォルダーだけ、こちらのものにする）
  if [ $COMPARE_ONLY -eq 1 ]; then
    if [ ! -f "$RUN/pdf-order.txt" ]; then
      echo "$n: 前の回の結果がありません（--compare-only を外して実行してください）: $RUN" >&2
      FAILED=1
      continue
    fi
  elif ! C1TRACE_WORK="$WORK" FMK_DL_DIR="$(cygpath -w "$RUN/dl")" sh "$TOOLS/run.sh" "$ROOT/Test/scenarios/$n.txt" "rep_$n"; then
    FAILED=1
    continue
  fi

  # 2. 残してある C1 の出力を、作業フォルダーへ取り出す（前の回に取り出したものは、消してから）
  BASE="$WORK/baseline/$n"
  if [ -d "$BASE" ]; then
    rm -rf "$BASE"
  fi
  mkdir -p "$BASE/c1" "$RUN/compare"
  if ! unzip -q -o "$BASELINE/$n.zip" 'out/*.pdf' -d "$BASE"; then
    echo "$n: C1 の出力を取り出せませんでした（$BASELINE/$n.zip）" >&2
    FAILED=1
    continue
  fi

  # 3. PDF を保存した順に、新しいエンジンの一覧と、C1 の PDF を対応させて比べる
  ls "$RUN/dl"/*.dl 2>/dev/null > "$RUN/dl-list.txt"
  COUNT_PDF="$(grep -c . "$RUN/pdf-order.txt")"
  COUNT_DL="$(grep -c . "$RUN/dl-list.txt")"
  if [ "$COUNT_PDF" -ne "$COUNT_DL" ]; then
    echo "$n: 保存した PDF の数（$COUNT_PDF）と、新しいエンジンの一覧の数（$COUNT_DL）が違います: $RUN/dl" >&2
    FAILED=1
    continue
  fi
  RUN_FAILED=0
  I=0
  for p in $(tr -d '\r' < "$RUN/pdf-order.txt"); do
    I=$((I + 1))
    DL="$(sed -n "${I}p" "$RUN/dl-list.txt")"
    REP="$(basename "$p" .pdf)"
    if [ ! -f "$BASE/out/$p" ]; then
      echo "$REP: C1 の PDF がありません（$BASELINE/$n.zip の out/$p）"
      RUN_FAILED=1
      continue
    fi
    node "$(cygpath -w "$TOOLS/pdf-drawlist.js")" "$(cygpath -w "$BASE/out/$p")" --out "$(cygpath -w "$BASE/c1/$REP.dl")"
    if node "$(cygpath -w "$TOOLS/drawlist-compare.js")" "$(cygpath -w "$BASE/c1/$REP.dl")" "$(cygpath -w "$DL")" $COMPARE_OPT > "$RUN/compare/$REP.txt" 2>&1; then
      echo "$REP: 合った（$(sed -n 1p "$RUN/compare/$REP.txt")）"
    else
      echo "$REP: 合わない（$(grep -m 1 '^結果' "$RUN/compare/$REP.txt")）: $RUN/compare/$REP.txt"
      RUN_FAILED=1
    fi
  done
  if [ $RUN_FAILED -eq 0 ]; then
    echo "$n: すべて合った"
  else
    FAILED=1
  fi
done
exit $FAILED
