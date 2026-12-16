#!/bin/sh
# 新しい帳票エンジン（comset の Print フォルダー）の出力を、C1 の出力と比べる。
#
# C1 に渡された値の記録（dump.txt）と、そのとき C1 が保存した PDF を使う。
# 記録の値を新しいエンジンに流し込んでページを作らせ（RepReplay）、描くものの位置を、C1 の PDF と数値で比べる。
# C1 も FMKaiin.exe も実行しない。画面は出ない。
#
# 使い方（Git Bash）:
#   sh Test/c1trace/replay.sh --baseline [<束の名前> ...] [--png <ページ>] [--pdf] [--biz] [--tol <許す差 pt>] [--show <件数>]
#     リポジトリに残してある記録（Test/baseline/C1/<束の名前>.zip）で比べる。名前を省くと、すべての束で比べる。
#     例: sh Test/c1trace/replay.sh --baseline
#         sh Test/c1trace/replay.sh --baseline R-01b --png 1
#   sh Test/c1trace/replay.sh <名前> [--png <ページ>] [--pdf] [--biz] [--tol <許す差 pt>] [--show <件数>]
#     作業フォルダーに残っている値の記録（<作業フォルダー>/run/<名前>/dump.txt）で比べる。<名前> は、記録を取ったときに run.sh に渡した名前。
#     値の記録は、計測用のビルド（2026-12-16 に削除した build.sh で作ったもの）で FMK_DUMP=1 を付けたときだけ取れたので、今は新しく取れない。
#     例: sh Test/c1trace/replay.sh T1d --png 1
#
#   結果は <作業フォルダー>/run/<名前>/replay に書く（--baseline のときの名前は baseline_<束の名前>）。
#     engine/<帳票の名前>.dl      新しいエンジンの「描くものの一覧」（--png を付けると、そのページの画像も）
#     c1/<帳票の名前>.dl          C1 の PDF から作った一覧
#     <帳票の名前>.compare.txt    比べた結果
#   --pdf を付けると、新しいエンジンに PDF も保存させて（製品と同じ RepPrinter.SavePdf）、その PDF も C1 の PDF と比べる。
#     engine/<帳票の名前>.pdf          新しいエンジンが保存した PDF
#     pdf/<帳票の名前>.dl              その PDF から作った一覧
#     <帳票の名前>.pdf.compare.txt     比べた結果
#     PDF には、作り方の違いで、合わないものが出る（太字の見出し、破線、切り取り。README.md の「新しいエンジンの PDF を比べる」）。
#     そのため、PDF の結果は表示するだけで、終了コードには入れない。
#   --biz を付けると、新しいエンジンに、製品と同じフォントの置き換え（BIZ UD のフォント。RepFontSubstitution.UseBizUd）をさせる。
#     C1 の出力は定義のとおりのフォントなので、置き換えると、縦の位置が最大 0.32 pt 動き、MS UI Gothic の項目は横の位置も動く。
#     置き換えた後の配置を確かめるときは、許す差を広げて使う。例: sh Test/c1trace/replay.sh --baseline --biz --tol 0.4
#     （会員別引落明細表だけは、MS UI Gothic の項目があるので、合わない）
#   PDF は、out/<帳票の名前>.pdf を使う。名前の合わない帳票と PDF が同じ数だけあるときは、出力した順で対応させる
#   （順は pdf-order.txt。無ければ、PDF の保存の時刻）。
#   終了コードは、すべての帳票が合えば 0、合わない帳票・作れない帳票があれば 1。
#
# 前提:
#   作業フォルダーは、run.sh と同じ（環境変数 C1TRACE_WORK。既定は %TEMP%/FMKaiinC1Trace）。
#   帳票の定義は、FMKaiin/bin/Debug/system/report を読む。別の場所を使うときは、環境変数 REP_DEFS に指定する。
#   記録にある定義ファイルの名前は、記録を取った時点の .flxr である。同じ名前の .rep があれば、.rep を読む（RepReplay.cs）。
#   comset のソースは、このリポジトリの 2 つ上の _Library/_All/comset/comset/Print。別の場所は、環境変数 COMSET_PRINT に指定する。
#   PDF を書く SkiaSharp の DLL は、同じく _Library/DLL/SkiaSharp。別の場所は、環境変数 COMSET_SKIA に指定する。
#   C# コンパイラーの場所が違う場合は、環境変数 CSC に csc.exe のパスを指定する。node と unzip が要る。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="${C1TRACE_WORK:-$(cygpath -u "$TEMP")/FMKaiinC1Trace}"
DEFS="${REP_DEFS:-$ROOT/FMKaiin/bin/Debug/system/report}"
PRINT="${COMSET_PRINT:-$ROOT/../../_Library/_All/comset/comset/Print}"
SKIA="${COMSET_SKIA:-$ROOT/../../_Library/DLL/SkiaSharp}"
BASELINE="$ROOT/Test/baseline/C1"

USAGE="使い方: sh Test/c1trace/replay.sh --baseline [<束の名前> ...] | <名前>  [--png <ページ>] [--pdf] [--biz] [--tol <許す差>] [--show <件数>]"
USE_BASELINE=0
NAMES=""
REPLAY_OPT=""
COMPARE_OPT=""
WITH_PDF=0
while [ $# -gt 0 ]; do
  case "$1" in
    --baseline) USE_BASELINE=1; shift ;;
    --png) REPLAY_OPT="$REPLAY_OPT --png $2"; shift 2 ;;
    --pdf) REPLAY_OPT="$REPLAY_OPT --pdf"; WITH_PDF=1; shift ;;
    --biz) REPLAY_OPT="$REPLAY_OPT --biz"; shift ;;
    --tol|--show) COMPARE_OPT="$COMPARE_OPT $1 $2"; shift 2 ;;
    --*) echo "分からない指定です: $1" >&2; exit 2 ;;
    */*|*\\*|.*)
      echo "名前に、フォルダーの区切りと先頭の「.」は使えません: $1" >&2
      exit 2
      ;;
    *) NAMES="$NAMES $1"; shift ;;
  esac
done

case "$(cygpath -m "$WORK")/" in
  "$(cygpath -m "$ROOT")/"*)
    echo "作業フォルダーは、リポジトリの外を指定してください: $WORK" >&2
    exit 2
    ;;
esac
if [ ! -d "$DEFS" ]; then
  echo "帳票の定義のフォルダーがありません: $DEFS" >&2
  exit 2
fi
if [ ! -d "$PRINT" ]; then
  echo "comset の Print フォルダーがありません: $PRINT" >&2
  exit 2
fi
if [ ! -f "$SKIA/SkiaSharp.dll" ]; then
  echo "SkiaSharp の DLL がありません: $SKIA" >&2
  exit 2
fi

if [ $USE_BASELINE -eq 1 ]; then
  if [ -z "$NAMES" ]; then
    for z in "$BASELINE"/*.zip; do
      [ -f "$z" ] && NAMES="$NAMES $(basename "$z" .zip)"
    done
  fi
  if [ -z "$NAMES" ]; then
    echo "残してある記録がありません: $BASELINE/*.zip" >&2
    exit 2
  fi
  for n in $NAMES; do
    if [ ! -f "$BASELINE/$n.zip" ]; then
      echo "残してある記録がありません: $BASELINE/$n.zip" >&2
      exit 2
    fi
  done
elif [ -z "$NAMES" ]; then
  echo "$USAGE" >&2
  exit 2
else
  for n in $NAMES; do
    if [ ! -f "$WORK/run/$n/dump.txt" ]; then
      echo "値の記録がありません: $WORK/run/$n/dump.txt（値の記録は計測用のビルドでしか取れず、今は新しく取れません。残してある記録で比べるときは --baseline を使ってください）" >&2
      exit 2
    fi
  done
fi

if [ -z "$CSC" ]; then
  for c in \
    "/c/Program Files/Microsoft Visual Studio/2022/Enterprise/MSBuild/Current/Bin/Roslyn/csc.exe" \
    "/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe" \
    "/c/Program Files (x86)/Microsoft Visual Studio/2019/Enterprise/MSBuild/Current/Bin/Roslyn/csc.exe"; do
    if [ -f "$c" ]; then
      CSC="$c"
      break
    fi
  done
fi
if [ -z "$CSC" ] || [ ! -f "$CSC" ]; then
  echo "C# コンパイラーが見つかりません（環境変数 CSC に csc.exe のパスを指定してください）" >&2
  exit 2
fi

# エンジンのソースと一緒にコンパイルする（毎回。エンジンを直したら、すぐ確かめられるように）
mkdir -p "$WORK/_replay"
SRC=""
for f in "$PRINT"/*.cs; do
  # RepReportInfo.cs は、comset のほかの部分（DBView）を使うので、ここでは一緒にコンパイルしない（配置の確認には要らない）
  case "$(basename "$f")" in
    RepReportInfo.cs) continue ;;
  esac
  SRC="$SRC $(cygpath -w "$f")"
done
if ! "$CSC" -nologo -langversion:7.3 -target:exe "-out:$(cygpath -w "$WORK/_replay/RepReplay.exe")" \
    -r:System.dll -r:System.Core.dll -r:System.Xml.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
    "-r:$(cygpath -w "$SKIA/SkiaSharp.dll")" "-r:$(cygpath -w "$SKIA/System.Memory.dll")" \
    $SRC "$(cygpath -w "$HERE/RepReplay.cs")" > "$WORK/_replay/build.log" 2>&1; then
  iconv -c -f CP932 -t UTF-8 "$WORK/_replay/build.log" | head -30
  echo "RepReplay のコンパイルに失敗しました。" >&2
  exit 1
fi
# PDF を書くときに読む DLL を、実行ファイルの隣に置く（製品の出力先と同じ形。ネイティブの DLL は、x86・x64・arm64 のフォルダー）
cp -u "$SKIA"/*.dll "$WORK/_replay/" || exit 1
for a in x86 x64 arm64; do
  mkdir -p "$WORK/_replay/$a"
  cp -u "$SKIA/$a/libSkiaSharp.dll" "$WORK/_replay/$a/" || exit 1
done

# 1 回分（値の記録 dump.txt と、PDF の out フォルダーがあるフォルダー）を比べる。合わないものがあれば、FAILED を 1 にする
compare_run() {
  RUN="$1"
  LABEL="$2"

  # 前の回の結果は、作業フォルダーの中の、このスクリプトが作ったものだけを消す
  OUT="$RUN/replay"
  if [ -d "$OUT" ]; then
    rm -rf "$OUT"
  fi
  mkdir -p "$OUT/engine" "$OUT/c1" "$OUT/pdf"

  RUN_FAILED=0
  "$WORK/_replay/RepReplay.exe" "$(cygpath -w "$DEFS")" "$(cygpath -w "$RUN/dump.txt")" "$(cygpath -w "$OUT/engine")" $REPLAY_OPT > "$OUT/replay.log" 2>&1 || RUN_FAILED=1
  grep "作れない" "$OUT/replay.log"

  # 帳票と PDF の対応。名前が同じ PDF があれば、それを使う。
  # 名前が合わない帳票と PDF が同じ数だけ残ったら、出力した順で対応させる
  # （宛名ラベルは、帳票の名前が 3 つとも同じで、PDF の名前とは合わない）。
  # PDF の順は、pdf-order.txt（run.sh が、シナリオの保存の順を書いたもの）。無ければ、保存の時刻の順
  REST_PDF="$OUT/rest-pdf.txt"
  REST_REP="$OUT/rest-rep.txt"
  : > "$REST_PDF"
  : > "$REST_REP"
  sed -n "s/^\\([^:]*\\): [0-9][0-9]* .*/\\1/p" "$OUT/replay.log" | while read -r REP; do
    [ -f "$RUN/out/$REP.pdf" ] || echo "$REP" >> "$REST_REP"
  done
  if [ -f "$RUN/pdf-order.txt" ]; then
    tr -d '\r' < "$RUN/pdf-order.txt" | while read -r p; do
      [ -n "$p" ] && echo "$RUN/out/$p"
    done
  else
    ls -tr "$RUN/out"/*.pdf 2>/dev/null
  fi | while read -r p; do
    [ -f "$OUT/engine/$(basename "$p" .pdf).dl" ] || echo "$p" >> "$REST_PDF"
  done
  BY_ORDER=0
  if [ -s "$REST_REP" ] && [ "$(wc -l < "$REST_REP")" -eq "$(wc -l < "$REST_PDF")" ]; then
    BY_ORDER=1
  fi

  for dl in "$OUT/engine"/*.dl; do
    [ -f "$dl" ] || continue
    REP="$(basename "$dl" .dl)"
    PDF="$RUN/out/$REP.pdf"
    if [ ! -f "$PDF" ] && [ $BY_ORDER -eq 1 ]; then
      N="$(grep -n -x -F "$REP" "$REST_REP" | cut -d: -f1)"
      PDF="$(sed -n "${N}p" "$REST_PDF")"
      echo "$REP: PDF は、出力した順で対応させた（$(basename "$PDF")）"
    fi
    if [ ! -f "$PDF" ]; then
      echo "$REP: C1 の PDF がありません（$RUN/out/$REP.pdf）"
      RUN_FAILED=1
      continue
    fi
    node "$(cygpath -w "$HERE/pdf-drawlist.js")" "$(cygpath -w "$PDF")" --out "$(cygpath -w "$OUT/c1/$REP.dl")"
    if node "$(cygpath -w "$HERE/drawlist-compare.js")" "$(cygpath -w "$OUT/c1/$REP.dl")" "$(cygpath -w "$dl")" $COMPARE_OPT > "$OUT/$REP.compare.txt" 2>&1; then
      echo "$REP: 合った（$(sed -n 1p "$OUT/$REP.compare.txt")）"
    else
      echo "$REP: 合わない（$(grep -m 1 '^結果' "$OUT/$REP.compare.txt")）: $OUT/$REP.compare.txt"
      RUN_FAILED=1
    fi

    # 新しいエンジンが保存した PDF も、C1 の PDF と比べる（--pdf のとき。結果は表示するだけ）
    if [ $WITH_PDF -eq 1 ]; then
      if [ ! -f "$OUT/engine/$REP.pdf" ]; then
        echo "$REP: PDF が保存されていません（$OUT/replay.log）"
        RUN_FAILED=1
      else
        node "$(cygpath -w "$HERE/pdf-drawlist.js")" "$(cygpath -w "$OUT/engine/$REP.pdf")" --out "$(cygpath -w "$OUT/pdf/$REP.dl")"
        node "$(cygpath -w "$HERE/drawlist-compare.js")" "$(cygpath -w "$OUT/c1/$REP.dl")" "$(cygpath -w "$OUT/pdf/$REP.dl")" $COMPARE_OPT > "$OUT/$REP.pdf.compare.txt" 2>&1
        echo "$REP: PDF（$(stat -c %s "$OUT/engine/$REP.pdf") バイト）: $(sed -n 1p "$OUT/$REP.pdf.compare.txt" | sed 's/   許す差.*//')、$(grep -m 1 '^結果' "$OUT/$REP.pdf.compare.txt")"
      fi
    fi
  done

  if [ $RUN_FAILED -eq 0 ]; then
    echo "$LABEL: すべて合った"
  else
    FAILED=1
  fi
}

FAILED=0
for n in $NAMES; do
  if [ $USE_BASELINE -eq 1 ]; then
    # 残してある記録を、作業フォルダーへ取り出す（前の回に取り出したものは、消してから）
    RUN_DIR="$WORK/run/baseline_$n"
    if [ -d "$RUN_DIR" ]; then
      rm -rf "$RUN_DIR"
    fi
    mkdir -p "$RUN_DIR"
    if ! unzip -q -o "$BASELINE/$n.zip" -d "$RUN_DIR"; then
      echo "$n: 記録を取り出せませんでした（$BASELINE/$n.zip）" >&2
      FAILED=1
      continue
    fi
    if [ ! -f "$RUN_DIR/dump.txt" ]; then
      echo "$n: 記録の中に dump.txt がありません（$BASELINE/$n.zip）" >&2
      FAILED=1
      continue
    fi
    compare_run "$RUN_DIR" "$n"
  else
    compare_run "$WORK/run/$n" "$n"
  fi
done
exit $FAILED
