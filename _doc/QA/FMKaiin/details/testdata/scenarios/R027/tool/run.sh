#!/bin/sh
# 動作検証のシナリオ（Test/scenarios/<ID>.txt）を、検証用の作業フォルダーで実行する。
#
# 使い方（Git Bash）:
#   sh Test/run-ui.sh A-01            指定したシナリオを実行する（複数指定できる）
#   sh Test/run-ui.sh                 すべてのシナリオを実行する
#
# 行うこと（シナリオごと）:
#   1. FMKaiin/bin/Debug を、作業フォルダー <作業フォルダー>/<ID> へ複製する（Data.db・backup・ログは除く）
#   2. 検証用の Data.db を用意する。シナリオの先頭の「#db」の行で選ぶ
#        #db demo   テンプレート DB（system/Data.mdb）に、架空データを入れる（既定。_doc/manual/tools/make-demo-db.ps1）
#                   2026-12-16 の時点で、このスクリプトは flexrep のブランチに無い（リモートの dev のブランチにある）。
#                   無いと架空データを入れられないので、demo のシナリオは実行できない
#        #db copy   開発用の Data.db をコピーする（件数の多い帳票・改ページ・処理時間の確認用。実データが入っている）
#        #db dummy  開発用の Data.db の個人の情報を、架空の値に置き換えた DB を使う（Test/dummy/Data.db。無ければ Test/make-dummy-db.ps1 で作る）
#                   件数・金額は開発用の DB と同じで、氏名・住所などが架空。帳票の出力を残すとき（R のシナリオ）に使う
#      制限時間は 180 秒。長いシナリオは、先頭に「#timeout 秒」の行を書く
#   3. Test/UiDriver/UiDriver.cs をコンパイルして、作業フォルダーで実行する
#   結果は <作業フォルダー>/<ID>/result（result.log と画像）。
#
# 前提:
#   先に FMKaiin を Debug でビルドしてあること。FMKaiin.exe を実行していないこと（二重起動できないため、1 本ずつ順に実行する）。
#   作業フォルダーは、既定で %TEMP%/FMKaiinUiTest。変えるときは、環境変数 UITEST_WORK にリポジトリの外のフォルダーを指定する。
#   「#db dummy」の DB は、既定で Test/dummy/Data.db。別のファイルを使うときは、環境変数 UITEST_DUMMY_DB に指定する。
#   C# コンパイラーの場所が違う場合は、環境変数 CSC に csc.exe のパスを指定する。
#
# 注意:
#   開発用の Data.db と bin/Debug には書き込まない。
#   「#db copy」の作業フォルダーと結果には、実データが入る。リポジトリへ持ち込まないこと。検証が済んだら消すこと。

# G11 の写し: 検査するツリーの根を G11_SRC_ROOT で渡す（Test/qa-run-ui.sh と同じ使い方。足した命令は TOOL の QaCommands.cs・G4Commands.cs）
HERE="${G11_SRC_ROOT:?G11_SRC_ROOT に検査するツリー（FMKaiin の根）を指定してください}/Test"
TOOL="$(cd "$(dirname "$0")" && pwd)"
ROOT="$HERE/.."
SRC="$ROOT/FMKaiin/bin/Debug"
SCENARIOS="${QA_SCENARIOS:-$HERE/scenarios}"
DEMO="$ROOT/_doc/manual/tools/make-demo-db.ps1"
DUMMY_MAKE="$HERE/make-dummy-db.ps1"
DUMMY_DB="${UITEST_DUMMY_DB:-$HERE/dummy/Data.db}"
PS32="/c/Windows/SysWOW64/WindowsPowerShell/v1.0/powershell.exe"
WORKROOT="${UITEST_WORK:-$(cygpath -u "$TEMP")/FMKaiinUiTest}"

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

if [ ! -f "$SRC/FMKaiin.exe" ]; then
  echo "FMKaiin.exe が見つかりません: $SRC（先に Debug でビルドしてください）" >&2
  exit 2
fi
if [ -z "$CSC" ] || [ ! -f "$CSC" ]; then
  echo "C# コンパイラーが見つかりません（環境変数 CSC に csc.exe のパスを指定してください）" >&2
  exit 2
fi
if tasklist //FI "IMAGENAME eq FMKaiin.exe" | grep -qi "FMKaiin.exe"; then
  echo "FMKaiin.exe を実行中です。終了してからやり直してください。" >&2
  exit 2
fi
case "$(cygpath -m "$WORKROOT")" in
  "$(cygpath -m "$ROOT/")"*|"")
    echo "作業フォルダーは、リポジトリの外を指定してください: $WORKROOT" >&2
    exit 2
    ;;
esac

IDS="$*"
if [ -z "$IDS" ]; then
  IDS="$(cd "$SCENARIOS" && ls *.txt 2>/dev/null | sed 's/\.txt$//')"
fi

mkdir -p "$WORKROOT/_driver"

# 見えないデスクトップで動かす道具
if [ -z "$QA_IN_SLOT" ]; then
rm -f "$WORKROOT/_driver/QaHidden.exe"
"$CSC" -nologo -langversion:7.3 -target:exe "-out:$(cygpath -w "$WORKROOT/_driver/QaHidden.exe")" "$(cygpath -w "$HERE/UiDriver/QaHidden.cs")" 2>&1 | iconv -f CP932 -t UTF-8
if [ ! -f "$WORKROOT/_driver/QaHidden.exe" ]; then
  echo "QaHidden.cs のコンパイルに失敗しました。" >&2
  exit 1
fi
# 枠を 1 つ取って、この後の全部（複製・コンパイル・実行・検査）を、抑えた優先度で動かす
QA_IN_SLOT=1 exec "$WORKROOT/_driver/QaHidden.exe" --limit run "${QA_LANES:-2}" "$(cygpath -w /usr/bin/sh)" "$0" "$@"
fi

# ドライバーのコンパイル（FMKaiin.exe が 32 ビットなので、x86 にする）
rm -f "$WORKROOT/_driver/UiDriver.exe"
"$CSC" -nologo -langversion:7.3 -nowarn:8012 -platform:x86 -target:exe "-out:$(cygpath -w "$WORKROOT/_driver/UiDriver.exe")" \
  -r:System.dll -r:System.Core.dll -r:System.Data.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
  "$(cygpath -w "$HERE/UiDriver/QaUiDriver.cs")" "$(cygpath -w "$TOOL/QaCommands.cs")" "$(cygpath -w "$TOOL/G4Commands.cs")" 2>&1 | iconv -f CP932 -t UTF-8
if [ ! -f "$WORKROOT/_driver/UiDriver.exe" ]; then
  echo "UiDriver.cs のコンパイルに失敗しました。" >&2
  exit 1
fi

FAILED=0
for id in $IDS; do
  case "$id" in
    *[!A-Za-z0-9_-]*)
      echo "$id: シナリオの名前に使えない文字があります"
      FAILED=1
      continue
      ;;
  esac
  if [ ! -f "$SCENARIOS/$id.txt" ]; then
    echo "$id: シナリオがありません（$SCENARIOS/$id.txt）"
    FAILED=1
    continue
  fi

  WORK="$WORKROOT/$id"
  rm -rf "$WORK"
  mkdir -p "$WORK"

  # 1. 複製（robocopy は、コピーできたときに 1 以上を返す。8 以上が失敗）
  robocopy "$(cygpath -w "$SRC")" "$(cygpath -w "$WORK")" //E //XF Data.db Data.ldb xData.db err.log "*.pdb" "*.xml" //XD backup //NFL //NDL //NJH //NJS > /dev/null
  if [ $? -ge 8 ]; then
    echo "$id: 作業フォルダーへの複製に失敗しました（$WORK）"
    FAILED=1
    continue
  fi

  # 2. 検証用の DB
  DB="$(grep -m 1 '^#db ' "$SCENARIOS/$id.txt" | tr -d '\r' | awk '{print $2}')"
  case "${DB:-demo}" in
    demo)
      cp "$WORK/system/Data.mdb" "$WORK/Data.db"
      "$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$DEMO")" -DbPath "$(cygpath -w "$WORK/Data.db")" > "$WORK/db.log" 2>&1
      if [ $? -ne 0 ]; then
        echo "$id: 架空データの投入に失敗しました"
        iconv -f CP932 -t UTF-8 "$WORK/db.log"
        FAILED=1
        continue
      fi
      ;;
    copy)
      echo "$id: QA では #db copy（開発用の実データ）を使いません"
      FAILED=1
      continue
      ;;
    dummy)
      if [ ! -f "$DUMMY_DB" ]; then
        mkdir -p "$(dirname "$DUMMY_DB")"
        "$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$DUMMY_MAKE")" -Source "$(cygpath -w "$SRC/Data.db")" -Out "$(cygpath -w "$DUMMY_DB")" > "$WORK/db.log" 2>&1
        if [ $? -ne 0 ]; then
          echo "$id: ダミーの DB を作れませんでした"
          iconv -f CP932 -t UTF-8 "$WORK/db.log"
          FAILED=1
          continue
        fi
      fi
      cp "$DUMMY_DB" "$WORK/Data.db"
      ;;
    *)
      if [ -n "$QA_DB_DIR" ] && [ -f "$QA_DB_DIR/$DB.db" ]; then
        cp "$QA_DB_DIR/$DB.db" "$WORK/Data.db"
      else
      echo "$id: #db の指定が誤っています（demo・dummy・QA_DB_DIR のファイル名）: $DB"
      FAILED=1
      continue
      fi
      ;;
  esac

  # 検証用のファイル（Test/data。取込元の CSV など）を、作業フォルダーの data へ複製する。シナリオからは data\mamis\… の形で指定する
  if [ -d "$HERE/data" ]; then
    cp -r "$HERE/data" "$WORK/data"
  fi

  # 3. 実行
  cp "$WORKROOT/_driver/UiDriver.exe" "$WORK/"
  LIMIT="$(grep -m 1 '^#timeout ' "$SCENARIOS/$id.txt" | tr -d '\r' | awk '{print $2}')"
  (cd "$WORK" && "$WORKROOT/_driver/QaHidden.exe" "$(cygpath -w "$WORK/UiDriver.exe")" "$(cygpath -w "$SCENARIOS/$id.txt")" result "${LIMIT:-180}" > driver.log 2>&1)
  RESULT=$?

  # 4. 出力ファイルの検査（Test/scenarios/<ID>.check.py があれば、画面の操作が通った後に実行する。引数は作業フォルダー）
  if [ $RESULT -eq 0 ] && [ -f "$SCENARIOS/$id.check.py" ]; then
    PYTHONIOENCODING=utf-8 "$WORKROOT/_driver/QaHidden.exe" --limit excel 1 "${QA_PYTHON:-python}" "$(cygpath -w "$SCENARIOS/$id.check.py")" "$(cygpath -w "$WORK")" > "$WORK/check.log" 2>&1
    if [ $? -ne 0 ]; then
      echo "$id: 出力ファイルの検査で失敗（$(cygpath -w "$WORK/check.log")）"
      grep -v '^ok ' "$WORK/check.log"
      FAILED=1
      continue
    fi
  fi

  if [ $RESULT -eq 0 ]; then
    echo "$id: 合格（$(grep -c '^ok ' "$WORK/driver.log") 行$([ -f "$WORK/check.log" ] && echo "、検査 $(grep -c '^ok ' "$WORK/check.log") 件")）"
  else
    echo "$id: 失敗（終了コード $RESULT。$(cygpath -w "$WORK/result")）"
    grep -A 30 '^NG ' "$WORK/driver.log"
    FAILED=1
  fi
done


if [ $FAILED -ne 0 ]; then
  echo "失敗があります"
fi
exit $FAILED
