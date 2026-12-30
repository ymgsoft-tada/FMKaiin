# R021-demo.txt / R021-boundary.txt を作る（シナリオの命令を並べるだけ）
import sys

def out1(code, typ, sett):
    return f"""type iKaiinFrom {code}
press Tab
show-text iKaiinFrom
set rdo{typ} checked:true
key F11
filedialog-name
filedialog out\\{sett}-{code}-{typ}.xlsx
sleep 1500
wait FormOutExcelKaihiShinsei2
msgbox-none
"""

HEAD = """login 1 mihon
wait FormMain2
click navKaiin
click btnXlsKaihiShinsei
wait FormOutExcelKaihiShinsei2
"""

TYPES = ["Nyukai", "NyukaiKenshui", "Henko", "HenkoKorei", "Henko4joC"]

def demo():
    s = """# 各種医会等申請書（F017・R021〜R025）: デモ用の会員で 5 種類を出し、会員の欄・書類タイプ・保存の画面の扱い・開閉のくり返しを見る
#   中身は R021-demo.check.py が、テンプレートと DB から照らす（グループ会費が 2 つある会員 10005 の変更の申請書は、2 つとも出るのが正しい。QA-139）
#   同じ名前への保存は、上書きの確認に「いいえ」で変わらず、「はい」で上書きする（照らしは over-no.xlsx と over.xlsx の中身）。保存の画面の初めの名前は結果の記録に出る
#qa QA-139 QA-137 QA-138 QA-004
#spec-open QA-137 QA-138
#db qa-demo
#timeout 1800
""" + HEAD + """must expect-focus iKaiinFrom
show-text iKaiinFrom
must expect-value rdoNyukai.Checked true
must expect-value chkTaikai.Checked false
must expect-value iKaiinFrom.RowCount 14
tab-order Tab 8
tab-order Shift+Tab 8
# 会員を選ばずに F11（A4）
key F11
expect-tooltip 空欄
msgbox-none
# 一覧に無いコード（A8・QA-004）
type iKaiinFrom 99999
press Tab
show-text iKaiinFrom
show-value iKaiinFrom.SelectedValue
type iKaiinFrom 99999
vkey F11
show-tooltip
msgbox-none
# 退会者は、チェックを付けないと選べない
type iKaiinFrom 10008
press Tab
show-text iKaiinFrom
show-value iKaiinFrom.SelectedValue
set chkTaikai checked:true
expect-value iKaiinFrom.RowCount 19
type iKaiinFrom 10008
press Tab
show-text iKaiinFrom
set chkTaikai checked:false
show-text iKaiinFrom
show-value iKaiinFrom.SelectedValue
key F11
show-tooltip
msgbox-none
# 選んだ後に別の会員を打って、欄を離れずに F11（確定の前に読むか）
type iKaiinFrom 10001
press Tab
show-text iKaiinFrom
type iKaiinFrom 10002
vkey F11
filedialog-name
filedialog cancel
wait FormOutExcelKaihiShinsei2
show-text iKaiinFrom
# 名前の一部・前後の空白つきの貼り付け
type iKaiinFrom 市民
press Tab
show-text iKaiinFrom
paste iKaiinFrom \\s10003\\s
press Tab
show-text iKaiinFrom
"""
    for t in TYPES:
        s += out1(10001, t, "demo")
    for code, t in [(10005, "Henko"), (10006, "Nyukai"), (10012, "HenkoKorei"), (10011, "NyukaiKenshui"),
                    (10016, "NyukaiKenshui"), (10019, "Henko4joC"), (10002, "Henko"), (10015, "Henko"),
                    (10005, "Nyukai"), (10012, "Henko"), (10005, "HenkoKorei"), (10005, "Henko4joC")]:
        s += out1(code, t, "demo")
    s += "set chkTaikai checked:true\n" + out1(10008, "Nyukai", "demo") + "set chkTaikai checked:false\n"
    s += """# 同じ条件をもう一度（D4）
type iKaiinFrom 10001
press Tab
set rdoHenko checked:true
key F11
filedialog out\\again-10001-Henko.xlsx
sleep 1500
wait FormOutExcelKaihiShinsei2
# 時間（データの読み出しから保存の画面が出るまで）
repeat 1 key F11 | filedialog cancel | wait FormOutExcelKaihiShinsei2
# 保存の画面: 取り消し・.xls・拡張子なし・上書き・2 度押し・Esc（B2・B6・D5）
key F11
filedialog cancel
wait FormOutExcelKaihiShinsei2
msgbox-none
key F11
filedialog out\\ext.xls
sleep 1500
wait FormOutExcelKaihiShinsei2
expect-file out\\ext.xlsx exists
expect-file out\\ext.xls missing
key F11
filedialog out\\noext
sleep 1500
wait FormOutExcelKaihiShinsei2
expect-file out\\noext.xlsx exists
set rdoNyukai checked:true
key F11
filedialog out\\over.xlsx
sleep 1500
wait FormOutExcelKaihiShinsei2
copy out\\over.xlsx out\\over-mae.xlsx
set rdoHenko checked:true
key F11
filedialog-over out\\over.xlsx No
sleep 800
wait FormOutExcelKaihiShinsei2
msgbox-none
copy out\\over.xlsx out\\over-no.xlsx
key F11
filedialog-over out\\over.xlsx Yes
sleep 1500
wait FormOutExcelKaihiShinsei2
msgbox-none
vkey F11 2 200
filedialog cancel
sleep 1500
show-top
wait FormOutExcelKaihiShinsei2
msgbox-none
vkey Escape
sleep 500
show-top
wait FormOutExcelKaihiShinsei2
capture R021-form
key F12
wait FormMain2
res
repeat 3 click btnXlsKaihiShinsei | wait FormOutExcelKaihiShinsei2 | key F12 | wait FormMain2
res
repeat 20 click btnXlsKaihiShinsei | wait FormOutExcelKaihiShinsei2 | key F12 | wait FormMain2
res
open-time click:btnXlsKaihiShinsei FormOutExcelKaihiShinsei2
key F12
wait FormMain2
"""
    return s

def boundary():
    s = """# 各種医会等申請書（R021〜R025）: 境界用の会員（記号・サロゲートペアの字・15 字の氏名・30 字の医療機関名・医療機関なし）で出す
#   中身は R021-boundary.check.py が、テンプレートと DB から照らす。保存の画面の初めの名前は結果の記録に出る
#qa QA-137 QA-138 QA-139 QA-140
#spec-open QA-137 QA-138 QA-140
#db qa-boundary
#timeout 1200
""" + HEAD
    for code in (102, 103, 999999, 4002, 4004, 1):
        for t in ("Henko", "NyukaiKenshui"):
            s += out1(code, t, "bnd")
    return s

open(sys.argv[1] + "/R021-demo.txt", "w", encoding="utf-8", newline="\n").write(demo())
open(sys.argv[1] + "/R021-boundary.txt", "w", encoding="utf-8", newline="\n").write(boundary())
