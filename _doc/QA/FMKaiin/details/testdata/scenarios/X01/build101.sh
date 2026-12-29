W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
export MSYS_NO_PATHCONV=1
$W/run/X01/_driver/QaHidden.exe --limit run 2 "C:\\Program Files\\Microsoft Visual Studio\\2022\\Community\\MSBuild\\Current\\Bin\\MSBuild.exe" "$(cygpath -w $W/src101/Ishikai/FMKaiin/FMKaiin/FMKaiin.csproj)" /t:Build /p:Configuration=Debug /v:m /nologo /nr:false > $W/log/build101.log 2>&1
echo rc=$?; cut -c1-300 $W/log/build101.log; ls -la $W/src101/Ishikai/FMKaiin/FMKaiin/bin/Debug
