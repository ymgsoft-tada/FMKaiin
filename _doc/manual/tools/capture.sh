#!/bin/sh
# マニュアル用の画面キャプチャを撮り直す。
#
# 使い方（Git Bash）:
#   sh _doc/manual/tools/capture.sh <作業フォルダー>
#
# 行うこと:
#   1. FMKaiin/bin/Debug を作業フォルダーへ複製する（Data.db・backup・ログは除く）
#   2. テンプレート DB（system/Data.mdb）を作業フォルダーの Data.db にして、架空データを入れる（make-demo-db.ps1）
#      続けて、権限が「一般」の担当者を 1 人足す（make-demo-db.ps1 -AddIppan。担当者マスターの画面例と、手順 4 に使う）
#      会員データの画面例に使うデータも足す（make-demo-db.ps1 -AddManual）。MAMISデータ取込に使う架空の CSV を、作業フォルダーに置く
#   3. ManualCapture.cs をコンパイルして、作業フォルダーで実行する。PNG は _doc/manual/img に保存される
#   4. もう一度実行して、一般の担当者でログインしたメインメニューを撮る
#
# 前提:
#   先に FMKaiin を Debug でビルドしてあること。FMKaiin.exe を実行していないこと（二重起動できないため）。
#   作業フォルダーは、リポジトリの外（一時フォルダーなど）を指定する。中身は作り直す。
#   C# コンパイラーの場所が違う場合は、環境変数 CSC に csc.exe のパスを指定する。
#
# 開発用の Data.db と bin/Debug には書き込まない。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$HERE/../../.."
SRC="$ROOT/FMKaiin/bin/Debug"
IMG="$HERE/../img"
CSC="${CSC:-/c/Program Files (x86)/Microsoft Visual Studio/2019/Enterprise/MSBuild/Current/Bin/Roslyn/csc.exe}"
PS32="/c/Windows/SysWOW64/WindowsPowerShell/v1.0/powershell.exe"

if [ -z "$1" ]; then
  echo "使い方: sh capture.sh <作業フォルダー>" >&2
  exit 2
fi
WORK="$1"

if [ ! -f "$SRC/FMKaiin.exe" ]; then
  echo "FMKaiin.exe が見つかりません: $SRC（先に Debug でビルドしてください）" >&2
  exit 2
fi
if [ ! -f "$CSC" ]; then
  echo "C# コンパイラーが見つかりません: $CSC（環境変数 CSC に csc.exe のパスを指定してください）" >&2
  exit 2
fi
if tasklist //FI "IMAGENAME eq FMKaiin.exe" | grep -qi "FMKaiin.exe"; then
  echo "FMKaiin.exe を実行中です。終了してからやり直してください。" >&2
  exit 2
fi

mkdir -p "$WORK" "$IMG"

# 1. 複製（robocopy は、コピーできたときに 1 以上を返す。8 以上が失敗）
robocopy "$(cygpath -w "$SRC")" "$(cygpath -w "$WORK")" //E //XF Data.db xData.db err.log "*.pdb" "*.xml" //XD backup //NFL //NDL //NJH //NJS > /dev/null
if [ $? -ge 8 ]; then
  echo "作業フォルダーへの複製に失敗しました: $WORK" >&2
  exit 1
fi

# 2. 架空データ
rm -f "$WORK/Data.db" "$WORK/Data.ldb"
cp "$WORK/system/Data.mdb" "$WORK/Data.db"
"$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$HERE/make-demo-db.ps1")" -DbPath "$(cygpath -w "$WORK/Data.db")" 2>&1 | iconv -f CP932 -t UTF-8
if [ "${PIPESTATUS:-0}" != "0" ]; then
  echo "架空データの投入に失敗しました。" >&2
  exit 1
fi
"$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$HERE/make-demo-db.ps1")" -DbPath "$(cygpath -w "$WORK/Data.db")" -AddIppan 2>&1 | iconv -f CP932 -t UTF-8
if [ "${PIPESTATUS:-0}" != "0" ]; then
  echo "一般の担当者の追加に失敗しました。" >&2
  exit 1
fi
"$PS32" -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$HERE/make-demo-db.ps1")" -DbPath "$(cygpath -w "$WORK/Data.db")" -AddManual 2>&1 | iconv -f CP932 -t UTF-8
if [ "${PIPESTATUS:-0}" != "0" ]; then
  echo "会員データの画面例のデータの追加に失敗しました。" >&2
  exit 1
fi

# MAMISデータ取込の画面例に使う、架空の申請情報 CSV（動作検証の D-15 用のファイルをもとにする。メールアドレスの「.d15」だけを取る）
sed -b 's/\.d15@/@/g' "$ROOT/Test/data/mamis/d15.csv" > "$WORK/申請情報.csv"

# 3. コンパイルと実行（FMKaiin.exe が 32 ビットなので、x86 にする）
"$CSC" -nologo -langversion:7.3 -platform:x86 -target:exe "-out:$(cygpath -w "$WORK/ManualCapture.exe")" \
  -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Data.dll -r:System.Xml.dll \
  "$(cygpath -w "$HERE/ManualCapture.cs")" 2>&1 | iconv -f CP932 -t UTF-8
if [ ! -f "$WORK/ManualCapture.exe" ]; then
  echo "ManualCapture.cs のコンパイルに失敗しました。" >&2
  exit 1
fi

cd "$WORK" || exit 1
./ManualCapture.exe "$(cygpath -w "$IMG")" > capture.log 2>&1
RESULT=$?
iconv -f CP932 -t UTF-8 capture.log
if [ $RESULT -ne 0 ]; then
  exit $RESULT
fi

# 一般の担当者でログインしたメインメニュー
./ManualCapture.exe "$(cygpath -w "$IMG")" ippan > capture-ippan.log 2>&1
RESULT=$?
iconv -f CP932 -t UTF-8 capture-ippan.log
exit $RESULT
