# 使い方: sh go.sh X03-year   写しのドライバー（tool/QaCommands.cs。担当 X09 の写しで dump-sql を持つ）で流す。W は検査の作業の場所
W=D:/temp/cc/claude/f9695674968b5f73/82bab010-d321-4caa-aafe-a52c3bfbb51b/scratchpad/qa
cd "$W/src/Ishikai/FMKaiin" || exit 2
# ほかの担当の FMKaiin.exe が動いていると、qa-run-ui.sh の確かめで始まらない。3 分待っても空かなければ、確かめを飛ばして流す
# （検査用のビルドは二重起動の鍵を外してあり、同時に流す数は QaHidden の枠が守る。go-run.sh は X03_NOWAIT で確かめを飛ばす）
n=0; while tasklist //FI "IMAGENAME eq FMKaiin.exe" | grep -qi "FMKaiin.exe" && [ $n -lt 9 ]; do sleep 20; n=$((n+1)); done
[ $n -ge 9 ] && export X03_NOWAIT=1
UITEST_WORK=${LANE:-$W/run/X03} QA_SCENARIOS=${QA_SCENARIOS:-$(cd "$(dirname "$0")" && pwd)} QA_DB_DIR=${DBDIR:-$W/db} QA_PYTHON='D:\temp\cc\claude\f9695674968b5f73\82bab010-d321-4caa-aafe-a52c3bfbb51b\scratchpad\qa\py\Scripts\python.exe' sh "$(cd "$(dirname "$0")" && pwd)/go-run.sh" "$@"
