# 使い方: QA_ROOT=<ツリー> QA_DB_DIR=<DB のフォルダー> UITEST_WORK=<作業フォルダー> sh redo-RF-k46.sh <回数> [見る秒数]
# K-46 の道具。ひな形（検査する版の bin/Debug の写し + 検査用の DB + K-46 のドライバー）を作って、RfK46.exe を見えないデスクトップで流す。
# 流している間は、この PC のほかの検査を止める（ドライバーが製品と同じ名前の二重起動の鍵を持つ）。ほかの検査が流れていない時に流す
#
# 環境変数（名前と意味は qa-run-ui.sh と同じ）:
#   QA_ROOT      検査する版のツリー（Ishikai/FMKaiin）。make-qa-runner.js と add-qa-commands.js を流して、Test/UiDriver/QaUiDriver.cs ができているもの
#   QA_SRC       流すビルドのフォルダー。書かなければ $QA_ROOT/FMKaiin/bin/Debug（1.0.1 で流すときは、そのビルドを書く。ドライバーは QA_ROOT のもの）
#   QA_DB_DIR    検査用の DB（qa-demo.db）のあるフォルダー
#   UITEST_WORK  作業フォルダー（リポジトリの外）。下の k46 に、ひな形・流した記録・道具を作る
#   K46_BUILD_ONLY=1  ひな形とドライバーを作るだけで、流さない（コンパイルの確かめ）
#   RF_EXIT_DELAY=<ミリ秒>  古いプロセスの終わりを遅らせる（ドライバーへそのまま渡る）
#
# ドライバーは、QA_ROOT の QaUiDriver.cs に、横の redo-RF-k46-driver.patch を当てた写しを、qa-run-ui.sh と同じ組み合わせ
# （Test/UiDriver の *Commands.cs と参照）でコンパイルする。パッチが当たらなければ止まる（ツリーの QaUiDriver.cs は書き換えない）
set -e
ME="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cygpath -u "${QA_ROOT:?QA_ROOT に検査する版のツリーを書いてください}")"
SRC="$(cygpath -u "${QA_SRC:-$ROOT/FMKaiin/bin/Debug}")"
DB="$(cygpath -u "${QA_DB_DIR:?QA_DB_DIR に検査用の DB のフォルダーを書いてください}")/qa-demo.db"
BASE="$(cygpath -u "${UITEST_WORK:?UITEST_WORK に作業フォルダーを書いてください}")/k46"
N="${1:?回数}"; WATCH="${2:-60}"
TREE=$ROOT/Test/UiDriver
[ -f "$SRC/FMKaiin.exe" ] || { echo "流すビルドが見つかりません（QA_SRC）: $SRC"; exit 2; }
[ -f "$TREE/QaUiDriver.cs" ] || { echo "QaUiDriver.cs がありません。ツリーに make-qa-runner.js と add-qa-commands.js を流してください: $TREE"; exit 2; }
[ -f "$DB" ] || { echo "検査用の DB がありません: $DB"; exit 2; }
# 作業フォルダーは、リポジトリの外に置く
REPO="$(git -C "$ME" rev-parse --show-toplevel 2> /dev/null || true)"
case "$BASE" in "$REPO"/*) [ -n "$REPO" ] && { echo "作業フォルダーがリポジトリの中です: $BASE"; exit 2; } ;; esac
CSC="/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe"
[ -f "$CSC" ] || CSC="/c/Program Files/Microsoft Visual Studio/2022/Enterprise/MSBuild/Current/Bin/Roslyn/csc.exe"
STAMP=$(date +%H%M%S)
TAG="d${RF_EXIT_DELAY:-0}"
TPL="$BASE/tpl-$TAG-$STAMP"; RUNS="$BASE/runs-$TAG-$STAMP"
mkdir -p "$TPL" "$RUNS" "$BASE/bin"
robocopy "$(cygpath -w "$SRC")" "$(cygpath -w "$TPL")" //E //XF Data.db Data.ldb xData.db err.log "*.pdb" "*.xml" //XD backup //NFL //NDL //NJH //NJS > /dev/null || [ $? -lt 8 ]
cp "$DB" "$TPL/Data.db"
# K-46 のドライバー: 写しにパッチを当てる
patch --dry-run -s -o /dev/null "$TREE/QaUiDriver.cs" "$ME/redo-RF-k46-driver.patch" > /dev/null || { echo "パッチが QaUiDriver.cs に当たりません。ドライバーが変わったので、パッチを作り直してください"; exit 1; }
patch -s -o "$TPL/QaUiDriver.cs" "$TREE/QaUiDriver.cs" "$ME/redo-RF-k46-driver.patch"
CMDS=""
for f in "$TREE"/*Commands.cs; do CMDS="$CMDS $(cygpath -w "$f")"; done
# $CMDS は、空白を含まないパスを並べたものとして分ける（ツリーの場所に空白があると、コンパイルに失敗して止まる）
"$CSC" -nologo -langversion:7.3 -nowarn:8012 -platform:x86 -target:exe "-out:$(cygpath -w "$TPL/UiDriver.exe")" \
  -r:System.dll -r:System.Core.dll -r:System.Data.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
  "$(cygpath -w "$TPL/QaUiDriver.cs")" $CMDS \
  "-lib:$(cygpath -w "${WINDIR:-/c/Windows}/Microsoft.NET/Framework/v4.0.30319/WPF")" -r:Microsoft.VisualBasic.dll -r:UIAutomationClient.dll -r:UIAutomationTypes.dll -r:WindowsBase.dll 2>&1 | iconv -f CP932 -t UTF-8
[ -f "$BASE/bin/RfK46.exe" ] || "$CSC" -nologo -platform:x86 -target:exe "-out:$(cygpath -w "$BASE/bin/RfK46.exe")" "$(cygpath -w "$ME/redo-RF-k46-RfK46.cs")" 2>&1 | iconv -f CP932 -t UTF-8
[ -f "$BASE/bin/QaHidden.exe" ] || "$CSC" -nologo -langversion:7.3 -target:exe "-out:$(cygpath -w "$BASE/bin/QaHidden.exe")" "$(cygpath -w "$TREE/QaHidden.cs")" 2>&1 | iconv -f CP932 -t UTF-8
for f in "$TPL/UiDriver.exe" "$BASE/bin/RfK46.exe" "$BASE/bin/QaHidden.exe"; do
  [ -f "$f" ] || { echo "コンパイルに失敗しました: $f"; exit 1; }
done
echo "ひな形 $TPL"
[ "${K46_BUILD_ONLY:-0}" = "1" ] && exit 0
"$BASE/bin/QaHidden.exe" --limit run "${QA_LANES:-2}" "$(cygpath -w "$BASE/bin/RfK46.exe")" "$(cygpath -w "$TPL")" "$(cygpath -w "$RUNS")" "$(cygpath -w "$ME/redo-RF-F002-restart.txt")" "$N" "$WATCH"
