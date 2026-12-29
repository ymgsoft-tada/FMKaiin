# 使い方: sh k46.sh <回数> [見る秒数] [ひな形の元: 110 か 101]
# K-46 の道具。ひな形（検査する版の bin/Debug の写し + 検査用の DB + k46 の写しのドライバー）を作って、RfK46.exe を見えないデスクトップで流す
set -e
W=<作業フォルダー>
ME=$W/scen/RF/k46
BASE=$W/run/RF/k46
N="${1:?回数}"; WATCH="${2:-60}"; VER="${3:-110}"
case "$VER" in 110) SRC=$W/src/Ishikai/FMKaiin/FMKaiin/bin/Debug ;; 101) SRC=$W/src101/Ishikai/FMKaiin/FMKaiin/bin/Debug ;; *) echo "版は 110 か 101"; exit 2 ;; esac
TREE=$W/src/Ishikai/FMKaiin/Test/UiDriver
CSC="/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe"
[ -f "$CSC" ] || CSC="/c/Program Files/Microsoft Visual Studio/2022/Enterprise/MSBuild/Current/Bin/Roslyn/csc.exe"
STAMP=$(date +%H%M%S)
TPL="$BASE/tpl-$VER-$STAMP"; RUNS="$BASE/runs-$VER-$STAMP"
case "$TPL" in "$W"/run/RF/*) ;; *) echo "作業フォルダーが外です"; exit 2 ;; esac
mkdir -p "$TPL" "$RUNS" "$BASE/bin"
robocopy "$(cygpath -w "$SRC")" "$(cygpath -w "$TPL")" //E //XF Data.db Data.ldb xData.db err.log "*.pdb" "*.xml" //XD backup //NFL //NDL //NJH //NJS > /dev/null || [ $? -lt 8 ]
cp "$W/db/qa-demo.db" "$TPL/Data.db"
"$CSC" -nologo -langversion:7.3 -nowarn:8012 -platform:x86 -target:exe "-out:$(cygpath -w "$TPL/UiDriver.exe")" \
  -r:System.dll -r:System.Core.dll -r:System.Data.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll \
  "$(cygpath -w "$ME/QaUiDriver.cs")" "$(cygpath -w "$TREE/QaCommands.cs")" | iconv -f CP932 -t UTF-8
"$CSC" -nologo -platform:x86 -target:exe "-out:$(cygpath -w "$BASE/bin/RfK46.exe")" "$(cygpath -w "$ME/RfK46.cs")" | iconv -f CP932 -t UTF-8
"$CSC" -nologo -langversion:7.3 -target:exe "-out:$(cygpath -w "$BASE/bin/QaHidden.exe")" "$(cygpath -w "$TREE/QaHidden.cs")" | iconv -f CP932 -t UTF-8
echo "ひな形 $TPL"
"$BASE/bin/QaHidden.exe" --limit run "${QA_LANES:-2}" "$(cygpath -w "$BASE/bin/RfK46.exe")" "$(cygpath -w "$TPL")" "$(cygpath -w "$RUNS")" "$(cygpath -w "$ME/redo-RF-F002-restart.txt")" "$N" "$WATCH"
