#!/bin/sh
# X08-taikai-today.txt を、流す日の今日と明日の日付で作る（シナリオに今日の日付を書けないため）
# 使い方: sh X08-make-taikai-today.sh <シナリオのフォルダー>
set -eu
dir="${1:-}"
if [ -z "$dir" ] || [ ! -d "$dir" ]; then
  echo "シナリオのフォルダーを指定してください" >&2
  exit 2
fi
today=$(date +%Y/%m/%d)
tomorrow=$(date -d tomorrow +%Y/%m/%d)
cat > "$dir/X08-taikai-today.txt" <<SCEN
# X08-taikai-today 退会年月日が「今日ちょうど」と「明日」の境目（Test/cases の B-23 で確かめていなかった所）
#   この台本は X08-make-taikai-today.sh が $today に作った。別の日に流すときは作り直す
#   在籍のまま退会年月日を今日にすると止まる（今日以前は退会）。明日なら登録できる（退会の予定）
#db qa-demo
#timeout 300
login 1 mihon
wait-long FormMain2 60
click btnKaiin
wait-long FormKaiin2 60
select-row grid 0
# 在籍期間（F6）の、退会年月日を入れる前の値
key F6
wait FormKaiin2_DlgHistory
show-value iTotal.Text
show-table dvGrid
key F12
wait FormKaiin2
key F3
wait FormKaiin2_DlgEntry
set iZaiseki index:0
key F7
type iTaikaiDate $today
press Tab
show-value iTaikaiDate.Value
key F11
expect-tooltip 在籍区分を「退会」にしてください。
wait FormKaiin2_DlgEntry
type iTaikaiDate $tomorrow
press Tab
show-value iTaikaiDate.Value
key F11
wait FormKaiin2
# 退会の予定を先の日（2099/03/31）にしたときの在籍期間。在籍中なので、今日までで数えるのが説明（AppKaiin の GetMembershipMonths）どおり
select-row grid 0
key F3
wait FormKaiin2_DlgEntry
key F7
type iTaikaiDate 2099/03/31
press Tab
key F11
wait FormKaiin2
select-row grid 0
key F6
wait FormKaiin2_DlgHistory
show-value iTotal.Text
show-table dvGrid
key F12
wait FormKaiin2
key F12
wait FormMain2
SCEN
echo "$dir/X08-taikai-today.txt"
