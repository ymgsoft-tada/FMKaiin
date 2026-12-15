#!/bin/sh
# C1FlexReport の動きを測るための、計測用のビルドを作る。製品のファイルと bin/Debug は変えない。
#
# 使い方（Git Bash）:
#   sh Test/c1trace/build.sh
#
# 行うこと:
#   1. FMKaiin/bk/ReportFlex.cs（C1 の帳票の共通の処理）を写し、記録と実験の処理を足したものを作る（make-trace.js）
#   2. FMKaiin/bin/Debug を、作業フォルダーの bin へ写す（参照先の DLL が出力先に要るため）
#   3. FMKaiin.csproj を、bk/ReportFlex.cs だけ 1 の写しに差し替えてビルドし、作業フォルダーの bin へ出す
#
# 前提:
#   先に FMKaiin を Debug でビルドしてあること（bin/Debug と obj/Debug/fmkaiin.exe.licenses を使う）。
#   作業フォルダーは、既定で %TEMP%/FMKaiinC1Trace。変えるときは、環境変数 C1TRACE_WORK にリポジトリの外のフォルダーを指定する。
#   MSBuild の場所が違う場合は、環境変数 MSBUILD に MSBuild.exe のパスを指定する。
#
# 注意:
#   ライセンスのコンパイル（lc.exe）は、出力先を変えたこの形のビルドでは失敗する。
#   そのため、製品のビルドで出来たライセンスのリソースを、そのまま埋め込む。
#   製品のビルドの前に実行する updateAppVersion.exe は、走らせない（バージョンの番号を進めないため）。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="${C1TRACE_WORK:-$(cygpath -u "$TEMP")/FMKaiinC1Trace}"
SRC="$ROOT/FMKaiin/bin/Debug"
LICENSES="$ROOT/FMKaiin/obj/Debug/fmkaiin.exe.licenses"

if [ -z "$MSBUILD" ]; then
  for m in \
    "/c/Program Files/Microsoft Visual Studio/2022/Enterprise/MSBuild/Current/Bin/MSBuild.exe" \
    "/c/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/MSBuild.exe" \
    "/c/Program Files (x86)/Microsoft Visual Studio/2019/Enterprise/MSBuild/Current/Bin/MSBuild.exe"; do
    if [ -f "$m" ]; then
      MSBUILD="$m"
      break
    fi
  done
fi

if [ -z "$MSBUILD" ] || [ ! -f "$MSBUILD" ]; then
  echo "MSBuild が見つかりません（環境変数 MSBUILD に MSBuild.exe のパスを指定してください）" >&2
  exit 2
fi
if [ ! -f "$SRC/FMKaiin.exe" ] || [ ! -f "$LICENSES" ]; then
  echo "先に FMKaiin を Debug でビルドしてください（$SRC と $LICENSES を使います）" >&2
  exit 2
fi
case "$(cygpath -m "$WORK")/" in
  "$(cygpath -m "$ROOT")/"*)
    echo "作業フォルダーは、リポジトリの外を指定してください: $WORK" >&2
    exit 2
    ;;
esac

mkdir -p "$WORK/src" "$WORK/lic" "$WORK/bin" "$WORK/obj"

# 1. 計測用の ReportFlex.cs
node "$HERE/make-trace.js" "$ROOT/FMKaiin/bk/ReportFlex.cs" "$WORK/src/ReportFlex.cs" || exit 1

# ライセンスのリソース（埋め込むときの名前は、アセンブリの名前と同じにする）
cp "$LICENSES" "$WORK/lic/FMKaiin.exe.licenses" || exit 1

# ビルドに差し込む設定。ReportFlex.cs を差し替え、ライセンスのコンパイルを、上のリソースを渡すだけの処理に置き換える
cat > "$WORK/trace.targets" <<EOF
<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <ItemGroup>
    <Compile Remove="bk\ReportFlex.cs" />
    <Compile Include="$(cygpath -w "$WORK/src/ReportFlex.cs")" />
    <Compile Include="$(cygpath -w "$HERE/ReportTraceDump.cs")" />
  </ItemGroup>
  <Target Name="CompileLicxFiles">
    <ItemGroup>
      <CompiledLicenseFile Include="$(cygpath -w "$WORK/lic/FMKaiin.exe.licenses")" />
    </ItemGroup>
  </Target>
</Project>
EOF

# 2. 参照先の DLL と帳票定義を、出力先へ写す（DB とログは写さない）
robocopy "$(cygpath -w "$SRC")" "$(cygpath -w "$WORK/bin")" //E //XF Data.db Data.ldb xData.db err.log //XD backup //NFL //NDL //NJH //NJS > /dev/null
if [ $? -ge 8 ]; then
  echo "bin/Debug を写せませんでした: $WORK/bin" >&2
  exit 1
fi

# 3. ビルド
"$MSBUILD" "$(cygpath -w "$ROOT/FMKaiin/FMKaiin.csproj")" -nologo -v:q -t:Build -p:Configuration=Debug \
  -p:BuildProjectReferences=false -p:PreBuildEvent= \
  "-p:IntermediateOutputPath=$(cygpath -w "$WORK/obj")\\" \
  "-p:OutDir=$(cygpath -w "$WORK/bin")\\" \
  "-p:CustomAfterMicrosoftCommonTargets=$(cygpath -w "$WORK/trace.targets")" > "$WORK/build.log" 2>&1
RESULT=$?
if [ $RESULT -ne 0 ]; then
  iconv -c -f CP932 -t UTF-8 "$WORK/build.log" | grep -i " error " | cut -c1-300
  echo "計測用のビルドに失敗しました（終了コード $RESULT。全文は $WORK/build.log）" >&2
  exit 1
fi
echo "計測用のビルド: $WORK/bin"
