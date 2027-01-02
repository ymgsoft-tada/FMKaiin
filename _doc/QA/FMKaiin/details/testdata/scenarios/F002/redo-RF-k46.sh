# 使い方: QA_ROOT=<ツリー> QA_DB_DIR=<DB のフォルダー> UITEST_WORK=<作業フォルダー> sh redo-RF-k46.sh <回数> [見る秒数]
# K-46 の道具。ひな形（検査する版の bin/Debug の写し + 検査用の DB + K-46 のドライバー）を作って、RfK46.exe を見えないデスクトップで流す。
# 流している間は、この PC のほかの検査を止める（ドライバーが製品と同じ名前の二重起動の鍵を持つ）。ほかの検査が流れていない時に流す
#
# 環境変数（名前と意味は、検査の入口 tools/run-ui.sh と同じ）:
#   QA_ROOT      検査する版のツリー（Ishikai/FMKaiin）。その中の検査の入口（_doc/QA/FMKaiin/details/testdata/tools/run-ui.sh）と、設定・拡張で、ドライバーを作る
#   QA_SRC       流すビルドのフォルダー。書かなければ $QA_ROOT/FMKaiin/bin/Debug（1.0.1 で流すときは、そのビルドを書く。ドライバーは QA_ROOT のもの）
#   QA_DB_DIR    検査用の DB（qa-demo.db）のあるフォルダー
#   UITEST_WORK  作業フォルダー（リポジトリの外）。下の k46 に、ひな形・流した記録・道具を作る
#   K46_BUILD_ONLY=1  ひな形とドライバーを作るだけで、流さない（コンパイルの確かめ）
#   RF_EXIT_DELAY=<ミリ秒>  古いプロセスの終わりを遅らせる（ドライバーへそのまま渡る。アプリの拡張 commands/FMKaiinApp.cs が読む）
#
# ドライバーは、ふつうの検査と同じもの（入口の QA_TOOLS_ONLY=1 で作る）。K-46 のための違いは、RfK46.exe が付ける環境変数 QA_REAL_MUTEX=1 で決まる:
#   ドライバーの本体が、二重起動の鍵を分けず、印 #exit-ok の待ちに入らない。アプリの拡張が、鍵を放さない（製品と同じく、終わるまで持つ）。
# 前は、古いドライバーの写しに redo-RF-k46-driver.patch を当てていた（環境変数の名前は RF_REAL_MUTEX だった）
set -e
ME="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cygpath -u "${QA_ROOT:?QA_ROOT に検査する版のツリーを書いてください}")"
SRC="$(cygpath -u "${QA_SRC:-$ROOT/FMKaiin/bin/Debug}")"
DB="$(cygpath -u "${QA_DB_DIR:?QA_DB_DIR に検査用の DB のフォルダーを書いてください}")/qa-demo.db"
BASE="$(cygpath -u "${UITEST_WORK:?UITEST_WORK に作業フォルダーを書いてください}")/k46"
N="${1:?回数}"; WATCH="${2:-60}"
ENTRY="$ROOT/_doc/QA/FMKaiin/details/testdata/tools"
[ -f "$SRC/FMKaiin.exe" ] || { echo "流すビルドが見つかりません（QA_SRC）: $SRC"; exit 2; }
[ -f "$ENTRY/run-ui.sh" ] || { echo "ツリーに、検査の入口（run-ui.sh）がありません: $ENTRY"; exit 2; }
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
# K-46 のドライバー: ふつうの検査のドライバーを、入口に作らせる（シナリオは流さない）。QaHidden.exe も、そこにできる
QA_TOOLS_ONLY=1 UITEST_WORK="$BASE/drv" sh "$ENTRY/run-ui.sh" || { echo "ドライバーを作れませんでした"; exit 1; }
cp "$BASE/drv/_driver/UiDriver.exe" "$TPL/UiDriver.exe"
# ドライバーが読む、アプリの設定（環境変数 QA_…）。RfK46.exe が起こすドライバーへ、そのまま渡る
CONF="$(node "$(cygpath -w "$ENTRY/qa-common.js")" path winforms/qa-config.js)" || exit 2
VARS="$(node "$CONF" "$(cygpath -w "$ENTRY/../qa.config.json")")" || exit 2
eval "$VARS"
[ -f "$BASE/bin/RfK46.exe" ] || "$CSC" -nologo -platform:x86 -target:exe "-out:$(cygpath -w "$BASE/bin/RfK46.exe")" "$(cygpath -w "$ME/redo-RF-k46-RfK46.cs")" 2>&1 | iconv -f CP932 -t UTF-8
for f in "$TPL/UiDriver.exe" "$BASE/bin/RfK46.exe" "$BASE/drv/_driver/QaHidden.exe"; do
  [ -f "$f" ] || { echo "コンパイルに失敗しました: $f"; exit 1; }
done
echo "ひな形 $TPL"
[ "${K46_BUILD_ONLY:-0}" = "1" ] && exit 0
"$BASE/drv/_driver/QaHidden.exe" --limit run "${QA_LANES:-2}" "$(cygpath -w "$BASE/bin/RfK46.exe")" "$(cygpath -w "$TPL")" "$(cygpath -w "$RUNS")" "$(cygpath -w "$ME/redo-RF-F002-restart.txt")" "$N" "$WATCH"
