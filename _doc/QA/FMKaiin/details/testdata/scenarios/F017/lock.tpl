# 開かれているファイルへ保存する（D5。QA-086・QA-086 と同じかを見る）
#   別のプロセス（hold.ps1）が LOCKDIR の *-locked.xlsx を開いたままにしてから流す
#   使い方: LOCKDIR を、そのフォルダーの絶対パスに替えた写しを流す。保存できないのでエラーログに書かれるのが正しい動き。流す写しには、書かれる文を #errlog-ok で書く（tools/qa-commands.md の「シナリオの印」）
#   lock 用のファイルは、前もって同じ帳票を出したもの（Shimin-locked.xlsx は市民病院会費請求、Shinsei-locked.xlsx は申請書）を置く
#db qa-demo
#timeout 600
login 1 mihon
wait FormMain2
click navKaiin
click btnXlsShiminByoin
wait FormOutExcelShimingyoinKaihi2
type iYear 2026
press Tab
key F11
filedialog-over LOCKDIR\Shimin-locked.xlsx Yes
show-top
msgbox OK
wait FormOutExcelShimingyoinKaihi2
capture lock-Shimin
key F12
wait FormMain2
click btnXlsKaihiShinsei
wait FormOutExcelKaihiShinsei2
type iKaiinFrom 10001
press Tab
key F11
filedialog-over LOCKDIR\Shinsei-locked.xlsx Yes
show-top
msgbox OK
wait FormOutExcelKaihiShinsei2
capture lock-Shinsei
key F12
wait FormMain2
