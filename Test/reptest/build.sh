#!/bin/sh
# 新しい帳票エンジンで、実際の帳票クラスを動かして確かめるための、テスト用のビルドを作る。製品のファイルと bin/Debug は変えない。
#
# 使い方（Git Bash）:
#   sh Test/reptest/build.sh
#
# 行うこと:
#   1. FMKaiin/UpdateForm/FormReportPreview2.cs を写し、「PDF 作成」のときに描くものの一覧も書く処理を足す（make-hook.js）
#      FMKaiin/Program.cs も写し、帳票のフォントを BIZ UD に置き換える設定を外す（make-program.js。C1 の出力と同じフォントで比べるため）
#   2. FMKaiin/bin/Debug を、作業フォルダーの bin へ写す（参照先の DLL と、帳票の定義 system/report/*.rep が出力先に要るため）
#   3. FMKaiin.csproj を、この 2 つのファイルだけ 1 の写しに差し替えてビルドし、作業フォルダーの bin へ出す
#
# 前提:
#   先に FMKaiin を Debug でビルドしてあること（bin/Debug と obj/Debug/fmkaiin.exe.licenses を使う）。
#   作業フォルダーは、既定で %TEMP%/FMKaiinRepTest。変えるときは、環境変数 REPTEST_WORK にリポジトリの外のフォルダーを指定する。
#   MSBuild の場所が違う場合は、環境変数 MSBUILD に MSBuild.exe のパスを指定する。node が要る。
#
# 注意:
#   ライセンスのコンパイル（lc.exe）は、出力先を変えたこの形のビルドでは失敗する。
#   そのため、製品のビルドで出来たライセンスのリソースを、そのまま埋め込む。
#   製品のビルドの前に実行する updateAppVersion.exe は、走らせない（バージョンの番号を進めないため）。

HERE="$(cd "$(dirname "$0")" && pwd)"
ROOT="$(cd "$HERE/../.." && pwd)"
WORK="${REPTEST_WORK:-$(cygpath -u "$TEMP")/FMKaiinRepTest}"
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

# 1. テスト用の FormReportPreview2.cs
node "$HERE/make-hook.js" "$ROOT/FMKaiin/UpdateForm/FormReportPreview2.cs" "$WORK/src/FormReportPreview2.cs" || exit 1

# テスト用の Program.cs（帳票のフォントを置き換えない）
node "$HERE/make-program.js" "$ROOT/FMKaiin/Program.cs" "$WORK/src/Program.cs" || exit 1

# ライセンスのリソース（埋め込むときの名前は、アセンブリの名前と同じにする）
cp "$LICENSES" "$WORK/lic/FMKaiin.exe.licenses" || exit 1

# ビルドに差し込む設定。FormReportPreview2.cs と Program.cs を差し替え、ライセンスのコンパイルを、上のリソースを渡すだけの処理に置き換える
cat > "$WORK/reptest.targets" <<TARGETS
<Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
  <ItemGroup>
    <Compile Remove="UpdateForm\\FormReportPreview2.cs" />
    <Compile Include="$(cygpath -w "$WORK/src/FormReportPreview2.cs")" />
    <Compile Remove="Program.cs" />
    <Compile Include="$(cygpath -w "$WORK/src/Program.cs")" />
  </ItemGroup>
  <Target Name="CompileLicxFiles">
    <ItemGroup>
      <CompiledLicenseFile Include="$(cygpath -w "$WORK/lic/FMKaiin.exe.licenses")" />
    </ItemGroup>
  </Target>
</Project>
TARGETS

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
  "-p:CustomAfterMicrosoftCommonTargets=$(cygpath -w "$WORK/reptest.targets")" > "$WORK/build.log" 2>&1
RESULT=$?
if [ $RESULT -ne 0 ]; then
  iconv -c -f CP932 -t UTF-8 "$WORK/build.log" | grep -i " error " | cut -c1-300
  echo "テスト用のビルドに失敗しました（終了コード $RESULT。全文は $WORK/build.log）" >&2
  exit 1
fi
echo "テスト用のビルド: $WORK/bin"
