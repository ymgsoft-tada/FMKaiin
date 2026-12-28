#!/bin/sh
# シナリオを 1 本実行する。今は、Test/reptest/run.sh が、テスト用のビルド（Test/reptest/build.sh で作ったもの）で
# シナリオを実行するのに使う（作業フォルダーを C1TRACE_WORK で渡す）。
# 以前は、計測用のビルド（2026-12-16 に削除した build.sh で作ったもの）で、C1 のイベントの記録（trace.log）を取るのに使った。
# 計測用のビルドはもう作れないので、trace.log と下の FMK_EXP・FMK_MARGIN・FMK_DUMP は、今は働かない。
#
# 使い方（Git Bash）:
#   sh Test/c1trace/run.sh <シナリオのファイル> <名前>
#     例: sh Test/c1trace/run.sh Test/c1trace/scenarios/T1.txt T1
#         sh Test/c1trace/run.sh Test/scenarios/R-01b.txt all_R-01b
#   結果は <作業フォルダー>/run/<名前>（trace.log、driver.log、result、pdf-order.txt、シナリオが保存した out）。
#   pdf-order.txt は、シナリオが PDF を保存する順（1 行に 1 つ、ファイル名だけ）。replay.sh と pack-baseline.sh が使う。
#
# 実験と余白は、環境変数で指定する（README.md）:
#   FMK_EXP     1 ページ目の指定した行で、項目の値を書き換える
#   FMK_MARGIN  余白の設定（横,縦。0 ～ 100）を、レジストリを書き換えずに当てる
#   FMK_DUMP=1  一括の描画（PDF の保存）で帳票に渡された値を、dump.txt に記録する
#
# 前提:
#   作業フォルダーの bin に、実行するビルドがあること。FMKaiin.exe を実行していないこと。
#   DB は Test/dummy/Data.db（架空のデータ）を使う。別のファイルを使うときは、環境変数 UITEST_DUMMY_DB に指定する。
#   作業フォルダーは、環境変数 C1TRACE_WORK（既定は %TEMP%/FMKaiinC1Trace）。Test/reptest/run.sh は、自分の作業フォルダーを渡す。
#   C# コンパイラーの場所が違う場合は、環境変数 CSC に csc.exe のパスを指定する。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="${C1TRACE_WORK:-$(cygpath -u "$TEMP")/FMKaiinC1Trace}"
DUMMY_DB="${UITEST_DUMMY_DB:-$ROOT/Test/dummy/Data.db}"
SCN="$1"
NAME="$2"

if [ -z "$SCN" ] || [ -z "$NAME" ] || [ ! -f "$SCN" ]; then
  echo "使い方: sh Test/c1trace/run.sh <シナリオのファイル> <名前>" >&2
  exit 2
fi
# シナリオは、実行するフォルダーへ移る前に、絶対パスにしておく
SCN="$(cd "$(dirname "$SCN")" && pwd)/$(basename "$SCN")"
case "$NAME" in
  */*|*\\*|.*)
    echo "名前に、フォルダーの区切りと先頭の「.」は使えません: $NAME" >&2
    exit 2
    ;;
esac
case "$(cygpath -m "$WORK")/" in
  "$(cygpath -m "$ROOT")/"*)
    echo "作業フォルダーは、リポジトリの外を指定してください: $WORK" >&2
    exit 2
    ;;
esac
if [ ! -f "$WORK/bin/FMKaiin.exe" ]; then
  echo "実行するビルドがありません: $WORK/bin（計測用のビルドは作れなくなりました。帳票のシナリオは sh Test/reptest/run.sh で実行してください）" >&2
  exit 2
fi
if [ ! -f "$DUMMY_DB" ]; then
  echo "DB がありません: $DUMMY_DB（Test/make-dummy-db.ps1 で作ります）" >&2
  exit 2
fi
if tasklist //FI "IMAGENAME eq FMKaiin.exe" | grep -qi "FMKaiin.exe"; then
  echo "FMKaiin.exe を実行中です。終了してからやり直してください。" >&2
  exit 2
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

# ドライバーのコンパイル（Test/run-ui.sh と同じ。FMKaiin.exe が 32 ビットなので、x86 にする）
mkdir -p "$WORK/_driver"
if [ ! -f "$WORK/_driver/UiDriver.exe" ] || [ "$ROOT/Test/UiDriver/UiDriver.cs" -nt "$WORK/_driver/UiDriver.exe" ]; then
  "$CSC" -nologo -langversion:7.3 -nowarn:8012 -platform:x86 -target:exe "-out:$(cygpath -w "$WORK/_driver/UiDriver.exe")" \
    -r:System.dll -r:System.Core.dll -r:System.Data.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
    "$(cygpath -w "$ROOT/Test/UiDriver/UiDriver.cs")" 2>&1 | iconv -f CP932 -t UTF-8
  if [ ! -f "$WORK/_driver/UiDriver.exe" ]; then
    echo "UiDriver.cs のコンパイルに失敗しました。" >&2
    exit 1
  fi
fi

# 実行するフォルダー。前の回の結果は、作業フォルダーの中の、このスクリプトが作ったものだけを消す
RUN="$WORK/run/$NAME"
if [ -d "$RUN" ]; then
  rm -rf "$RUN"
fi
mkdir -p "$RUN"
robocopy "$(cygpath -w "$WORK/bin")" "$(cygpath -w "$RUN")" //E //XF "*.pdb" "*.xml" //NFL //NDL //NJH //NJS > /dev/null
cp "$DUMMY_DB" "$RUN/Data.db"
cp "$WORK/_driver/UiDriver.exe" "$RUN/"

# シナリオが PDF を保存する順（「filedialog out\X.pdf」の行の順）。
# 帳票の名前と PDF の名前が合わない帳票（宛名ラベル）を、この順で対応させる
tr -d '\r' < "$SCN" | sed -n 's/^filedialog[ \t]*out[\\/]\(.*\.pdf\)[ \t]*$/\1/p' > "$RUN/pdf-order.txt"

FMK_TRACE="$(cygpath -w "$RUN/trace.log")"
export FMK_TRACE
# 値の記録は、FMK_DUMP=1 のときだけ取る（行の多い帳票では、大きなファイルになる）
if [ "$FMK_DUMP" = "1" ]; then
  FMK_DUMP="$(cygpath -w "$RUN/dump.txt")"
  export FMK_DUMP
else
  unset FMK_DUMP
fi
LIMIT="$(grep -m 1 '^#timeout ' "$SCN" | tr -d '\r' | awk '{print $2}')"
(cd "$RUN" && ./UiDriver.exe "$(cygpath -w "$SCN")" result "${LIMIT:-180}" > driver.log 2>&1)
RESULT=$?

if [ $RESULT -eq 0 ]; then
  # 記録（trace.log）は、計測用のビルドだけが書いた（Test/reptest のビルドでは、出来ない）
  if [ -f "$RUN/trace.log" ]; then
    echo "$NAME: 合格（記録 $(wc -l < "$RUN/trace.log") 行）: $RUN"
  else
    echo "$NAME: 合格: $RUN"
  fi
else
  echo "$NAME: 失敗（終了コード $RESULT）: $RUN/driver.log"
  grep -A 12 '^NG ' "$RUN/driver.log" | cut -c1-300
fi
exit $RESULT
