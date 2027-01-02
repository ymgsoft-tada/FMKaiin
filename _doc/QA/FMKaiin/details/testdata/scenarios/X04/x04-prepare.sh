#!/bin/sh
# X04（配る形での動き）の準備。検査する版のツリーを作業フォルダーへ写して Release でビルドし、起動に使うフォルダーと道具の写しを作る。
# 元のツリーとリポジトリには何も書かない。作業フォルダーにすでに src があれば止まる（消さない）。
#
# 使い方（Git Bash）: sh x04-prepare.sh <検査する版のツリーの根（Ishikai と _Library と _LibTools がある所）> <作業フォルダー>
#   ツリーの FMKaiin/bin/Debug/system（git にあるテンプレート）を使う。ツリーの AppExcel2.cs が検査用の置き換え（qa-open.log）済みであること
#   （make-qa-build.sh を流したツリー。置き換えていないと、Excel の出力の後に Excel が起動する）
#
# できるもの（作業フォルダーの中だけ）:
#   src/          ツリーの写し（bin・obj・Test/dummy・Test/baseline を除く）。Release の出力は src/Ishikai/FMKaiin/FMKaiin/bin/Release
#   app/          Release の出力（pdb を除く）+ system。インストーラーが入れるものと同じ組み合わせ（AppSetup.vdproj の一覧）
#   app-nosys/    Release の出力だけ（system なし）
#   X04-startup.ps1  Test/startup-test.ps1 の写し（-Src・-Tree・-DemoDb・-Work を渡す。X-cwd・X-nosys を足した）
#
# シナリオを流すのは、写しの中の検査の入口（src/Ishikai/FMKaiin/_doc/QA/FMKaiin/details/testdata/tools/run-ui.sh）。道具の写しは作らない:
#   QA_SRC=<作業フォルダー>/app（か app-nosys）  起動する出力のフォルダーを替える（入口の、もとからある環境変数）
#   X04_CWD=cwd                                  起動の前にカレント フォルダーを変える（アプリの拡張 commands/FMKaiinApp.cs が読む）
set -e
TREE="$1"
WORK="$2"
HERE="$(cd "$(dirname "$0")" && pwd)"
[ -n "$TREE" ] && [ -n "$WORK" ] || { echo "使い方: sh x04-prepare.sh <ツリーの根> <作業フォルダー>" >&2; exit 2; }
[ -f "$TREE/Ishikai/FMKaiin/FMKaiin/FMKaiin.csproj" ] || { echo "ツリーに FMKaiin.csproj がありません: $TREE" >&2; exit 2; }
[ -d "$TREE/Ishikai/FMKaiin/.git" ] && { echo "作業中のリポジトリでは実行しません: $TREE" >&2; exit 2; }
case "$(cygpath -m "$WORK")" in
  [Dd]:/client/*) echo "作業フォルダーは、リポジトリの外を指定してください: $WORK" >&2; exit 2 ;;
esac
[ -e "$WORK/src" ] && { echo "作業フォルダーに src がすでにあります（消さないので、別の作業フォルダーを指定する）: $WORK" >&2; exit 2; }
grep -q 'qa-open.log' "$TREE/Ishikai/FMKaiin/FMKaiin/UpdateExcel/AppExcel2.cs" || { echo "AppExcel2.cs が検査用に置き換わっていません（make-qa-build.sh を先に）" >&2; exit 2; }
MSB="${MSBUILD:-/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/MSBuild.exe}"

mkdir -p "$WORK/src" "$WORK/log"
# 1. 写す（robocopy は、写せたときに 1 以上を返す。8 以上が失敗）
set +e
robocopy "$(cygpath -w "$TREE")" "$(cygpath -w "$WORK/src")" //E //XD bin obj .vs "$(cygpath -w "$TREE/Ishikai/FMKaiin/Test/dummy")" "$(cygpath -w "$TREE/Ishikai/FMKaiin/Test/baseline")" //NFL //NDL //NJH //NJS > /dev/null
[ $? -ge 8 ] && { echo "ツリーを写せませんでした" >&2; exit 1; }
robocopy "$(cygpath -w "$TREE/_LibTools/bin")" "$(cygpath -w "$WORK/src/_LibTools/bin")" //E //NFL //NDL //NJH //NJS > /dev/null
[ $? -ge 8 ] && { echo "_LibTools/bin を写せませんでした" >&2; exit 1; }
robocopy "$(cygpath -w "$TREE/Ishikai/FMKaiin/FMKaiin/bin/Debug/system")" "$(cygpath -w "$WORK/src/Ishikai/FMKaiin/FMKaiin/bin/Debug/system")" //E //NFL //NDL //NJH //NJS > /dev/null
[ $? -ge 8 ] && { echo "system を写せませんでした" >&2; exit 1; }
set -e

# 2. Release でビルドする（共通ライブラリも。ビルドの前の処理が、写しの AssemblyInfo.cs の版を書き換える）
P="$WORK/src/Ishikai/FMKaiin"
(cd "$P" && "$MSB" "$(cygpath -m FMKaiin/FMKaiin.csproj)" -t:Build -p:Configuration=Release -p:Platform=AnyCPU "-p:SolutionDir=$(pwd -W)/" -v:m -nologo) > "$WORK/log/build-release.log" 2>&1
[ -f "$P/FMKaiin/bin/Release/FMKaiin.exe" ] || { echo "ビルドに失敗しました（$WORK/log/build-release.log）" >&2; exit 1; }

# 3. 起動に使うフォルダー
set +e
robocopy "$(cygpath -w "$P/FMKaiin/bin/Release")" "$(cygpath -w "$WORK/app")" //E //XF "*.pdb" //NFL //NDL //NJH //NJS > /dev/null
robocopy "$(cygpath -w "$P/FMKaiin/bin/Release")" "$(cygpath -w "$WORK/app-nosys")" //E //XF "*.pdb" //NFL //NDL //NJH //NJS > /dev/null
robocopy "$(cygpath -w "$P/FMKaiin/bin/Debug/system")" "$(cygpath -w "$WORK/app/system")" //E //NFL //NDL //NJH //NJS > /dev/null
set -e

# 4. 道具の写し（startup-test.ps1 だけ）
node "$(cygpath -m "$HERE/x04-tools.js")" "$(cygpath -m "$P")" "$(cygpath -m "$WORK")"
echo "できました: $WORK（流し方は README.md）"
