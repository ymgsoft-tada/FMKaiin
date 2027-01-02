#!/bin/sh
# QA 用のビルドを作る。製品のコードとの違いは 1 か所だけで、Excel 出力の後にファイルを開く処理（AppExcel2.OpenFile。1.0.1 までは AppExcel.OpenFile）を、
# 作業フォルダーの qa-open.log への記録に置き換える（検査のたびに Excel が画面に出て、同じ名前のブックでダイアログが残るのを防ぐ）。
# 開く処理そのものの検査は、置き換えないビルドで行う。
#
# 使い方（Git Bash）: sh make-qa-build.sh <検査する版を取り出したツリー>
#   ツリーで先に製品の Debug をビルドしておくこと。置き換える前の出力は bin/Debug-product に残し、bin/Debug を QA 用にする。
#   置き換えるファイルは、ツリーにあるほうを選ぶ（前の版との比べで、1.0.1 のツリーにも使うため。tools/qa-versions.js）。
set -e
T="$1"
[ -f "$T/FMKaiin/bin/Debug/FMKaiin.exe" ] || { echo "先に Debug でビルドしてください: $T" >&2; exit 2; }
if [ -d "$T/.git" ]; then echo "作業中のリポジトリでは実行しません: $T" >&2; exit 2; fi
MSB="${MSBUILD:-/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/MSBuild.exe}"
# Excel を開く処理のあるファイル。今は UpdateExcel/AppExcel2.cs、1.0.1 までは AppExcel.cs
F="$T/FMKaiin/UpdateExcel/AppExcel2.cs"
[ -f "$F" ] || F="$T/FMKaiin/AppExcel.cs"
[ -f "$F" ] || { echo "Excel を開く処理のファイルが見つかりません: $T" >&2; exit 2; }
[ -d "$T/FMKaiin/bin/Debug-product" ] || cp -r "$T/FMKaiin/bin/Debug" "$T/FMKaiin/bin/Debug-product"
node -e '
const fs = require("fs"), f = process.argv[1];
const from = "System.Diagnostics.Process.Start(path);";
const to = "File.AppendAllText(\"qa-open.log\", path + \"\\r\\n\");";
const s = fs.readFileSync(f, "utf8");
if (s.includes(to)) process.exit(0);
if (s.split(from).length !== 2) { console.error("置き換える行が見つかりません"); process.exit(1); }
fs.writeFileSync(f, s.replace(from, () => to));
' "$(cygpath -m "$F")"
"$MSB" "$(cygpath -m "$T/FMKaiin/FMKaiin.csproj")" -t:Build -p:Configuration=Debug -p:Platform=AnyCPU -p:BuildProjectReferences=false "-p:SolutionDir=$(cygpath -m "$(cd "$T" && pwd)")/" -v:m -nologo
