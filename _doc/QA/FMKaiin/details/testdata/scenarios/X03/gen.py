# X03 1 年の業務のシナリオ（X03-year.txt）を作る。使い方: python gen.py <出力フォルダー> [最後の月 1〜12]
#   毎月: その月の操作 → 引落データ作成 → 表の書き出し（out\mMM）→ 確認表（全部・口座①〜③）→ FB → 総合振込 → 振込依頼書 → 納付書 3 種
#   12 月の後: 確認表（1〜12 月）・年間会費徴収明細書（R016）・年会費内訳書（R007）
#   会員の一覧は「退会者も表示」にして、会員コードの順（10001 が 0 行目）で選ぶ。開いた後に会員コードを確かめる
import os
import sys

out_dir = sys.argv[1]
last = int(sys.argv[2]) if len(sys.argv) > 2 else 12
L = []
w = L.append


def kaiin_list():
    w("click navKaiin")
    w("click btnKaiin")
    w("wait-long FormKaiin2 60")
    w("set chkUnUsed checked:true")


def back():
    w("key F12")
    w("wait FormMain2")


def open_edit(code):
    w("select-row grid %d" % (code - 10001))
    w("key F3")
    w("wait FormKaiin2_DlgEntry")
    w("expect-text iCode %d" % code)


def op_add():
    w("# 入会: 10020（2027/02/01）日医 12000・県医 21000・市医 31001・臨床外科医会 40600、すべて口座①（横浜銀行 藤沢支店 普通 3000020）")
    kaiin_list()
    w("key F2")
    w("wait-long FormKaiin2_DlgEntry 60")
    w("expect-text iCode 10020")
    w("type iName 入会　一年")
    w("type iNameFurigana ﾆｭｳｶｲ ｲﾁﾈﾝ")
    w("type iNyukaiDate 2027/02/01")
    w("focus iIshikaiIdomae")
    w("vkey Tab")
    w("vkey Tab")
    w("expect-focus iIshikai")
    for i, c in enumerate(("12000", "21000", "31001")):
        if i:
            w("vkey Tab")
        w("type iIshikai " + c)
        w("vkey Tab")
    w("key F6")
    w("click btnKaihiAdd")
    w("type iSankaIkai 40600")
    w("vkey Tab")
    w("expect-focus iShiharai")
    w("set iShiharai index:0")
    w("expect-text iShiharai 口座①")
    w("type iBankCD1 138")
    w("type iShitenCD1 611")
    w("set iKozaType1 index:1")
    w("type iKozaNo1 3000020")
    w("type iKozaName1 ﾆｭｳｶｲ ｲﾁﾈﾝ")
    w("expect-text iBankName1 横浜銀行")
    w("key F11")
    w("wait FormKaiin2")
    w("expect-sql 4 SELECT COUNT(*) FROM t_kaiin_kaihi k INNER JOIN t_kaiin m ON k.ID_Kaiin = m.ID_Kaiin WHERE m.CD_Kaiin = 10020")
    back()


def op_koza(code, bank, shiten, typ, no, name, bankname):
    w("# 口座変更: %d の口座①を %s-%s %s %s に" % (code, bank, shiten, "普通" if typ == 1 else "当座", no))
    kaiin_list()
    open_edit(code)
    w("key F6")
    w("type iBankCD1 " + bank)
    w("type iShitenCD1 " + shiten)
    w("set iKozaType1 index:%d" % typ)
    w("type iKozaNo1 " + no)
    w("type iKozaName1 " + name)
    w("expect-text iBankName1 " + bankname)
    w("key F11")
    w("wait FormKaiin2")
    w("expect-sql %s SELECT Kaiin_BankKozaNo1 FROM t_kaiin WHERE CD_Kaiin = %d" % (no, code))
    back()


def op_kaitei(row, code, months, cost):
    w("# 会費の改定: %s の %d〜%d 月の月額を %d 円に（前の月の欄は変えない）" % (code, months[0], months[-1], cost))
    w("click navMaster")
    w("click btnMasterIkaiKaihi")
    w("wait FormMasterKaihi2")
    w("select-row grid %d" % row)
    w("key F3")
    w("wait FormMasterKaihi2_DlgEntry")
    w("expect-text iCode " + code)
    for m in months:
        w("type iCost%d %d" % (m, cost))
        w("press Tab")
    w("key F11")
    w("wait FormMasterKaihi2")
    for m in months:
        w("expect-sql %d SELECT Kaihi_GetsugakuCost%d FROM t_kaihi WHERE CD_Kaihi = %s" % (cost, m, code))
    back()


def op_chosei(code, items):
    w("# 会費額調整: %d に %s" % (code, "、".join("%s %s %d 円 %s" % i for i in items)))
    kaiin_list()
    w("select-row grid %d" % (code - 10001))
    w("key F9")
    w("wait FormKaiin2_DlgChosei")
    w("expect-text iKaiin %d*" % code)
    for ym, fee, cost, pay in items:
        w("key F2")
        w("type iDateYM " + ym)
        w("press Tab")
        w("type iKaihi " + fee)
        w("press Tab")
        w("type iCost %d" % cost)
        w("press Tab")
        w("set iShiharai index:%d" % {"口座①": 0, "口座②": 1, "口座③": 2, "現金": 3}[pay])
        w("expect-text iShiharai " + pay)
        w("press Tab")
    w("key F11")
    w("wait FormKaiin2")
    back()


def op_taikai(code, date):
    w("# 退会: %d（%s、在籍区分を退会に）" % (code, date))
    kaiin_list()
    open_edit(code)
    w("set iZaiseki index:2")
    w("key F7")
    w("type iTaikaiDate " + date)
    w("press Tab")
    w("set iTaikaiJiyu index:0")
    w("key F11")
    w("wait FormKaiin2")
    w("expect-sql 3 SELECT Kaiin_TypeZaiseki FROM t_kaiin WHERE CD_Kaiin = %d" % code)
    back()


def op_rejoin(code, newcode, date):
    w("# 再入会: %d から %d を作る（入会 %s。会費設定は引き継ぐ）" % (code, newcode, date))
    kaiin_list()
    w("select-row grid %d" % (code - 10001))
    w("key F8")
    w("wait FormKaiin2_DlgEntry")
    w("expect-title 会員データ：追加(再入会)")
    w("expect-text iCode %d" % newcode)
    w("type iNyukaiDate " + date)
    w("key F11")
    w("wait FormKaiin2")
    w("expect-sql 1 SELECT Kaiin_TypeZaiseki FROM t_kaiin WHERE CD_Kaiin = %d" % newcode)
    back()


def op_pay(code, row, name, idx, pay):
    w("# 支払方法の変更: %d の %s を %s に" % (code, name, pay))
    kaiin_list()
    open_edit(code)
    w("key F6")
    w("select-row grid_Kaihi %d" % row)
    w("call sgrid_kaihi.SelectInput")
    w("press Tab")
    w("expect-focus iShiharai")
    w("expect-text iSankaIkai " + name)
    w("set iShiharai index:%d" % idx)
    w("expect-text iShiharai " + pay)
    w("key F11")
    w("wait FormKaiin2")
    back()


TABLES = ("t_kaiin", "t_kaiin_kaihi", "t_kaiin_chosei", "t_kaihi", "t_hikiotoshi")


def dump(sub):
    for t in TABLES:
        w("dump-sql out\\%s\\%s.tsv SELECT * FROM %s ORDER BY ID_Auto" % (sub, t, t))


def kakunin(name, ym, koza, ym_to=None):
    w("")
    w("# " + name)
    w("set rdo%s checked:true" % ("Fukusu" if ym_to else "Tangetsu"))
    w("set iTaishoYM " + ym)
    if ym_to:
        w("set iTaishoYMTo " + ym_to)
    w("set iKaiinFrom index:-1")
    w("set iKaiinTo index:-1")
    if koza:
        w("set iShiharaiFrom index:1")
        w("show-value iShiharaiFrom.Text")
        w("set iShiharaiTo index:3")
        w("show-value iShiharaiTo.Text")
    else:
        w("set iShiharaiFrom index:-1")
        w("set iShiharaiTo index:-1")
    w("key F9")
    w("wait-long FormReportPreview2 120")
    w("show-value repInfo.MaxPage")
    w("click btnSave")
    w("filedialog out\\%s.pdf" % name)
    w("wait-long FormReportPreview2 300")
    w("close")
    w("wait FormOutHikiotoshiKakunin2")


def month(m):
    ym = "2027/%02d/01" % m
    t = "2027%02d" % m
    w("")
    w("# ======== 2027/%02d ========" % m)
    OPS.get(m, lambda: None)()
    w("click navHikiotoshi")
    w("click btnHikiotoshi")
    w("wait FormHikiotoshi2")
    w("set iDateYM " + ym)
    w("wait FormHikiotoshi2")
    w("expect-sql 0 SELECT COUNT(*) FROM t_hikiotoshi WHERE Hiki_DateYM = #%s#" % ym)
    w("key F5")
    w("msgbox Yes 引落データを作成します")
    w("msgbox OK 引落データを作成しました")
    w("wait FormHikiotoshi2")
    w("show-value iTotalCount.Value")
    w("show-value iTotalCost.Value")
    w("expect-value-sql iTotalCost.Value SELECT SUM(Hiki_Cost) FROM t_hikiotoshi WHERE Hiki_DateYM = #%s#" % ym)
    w("dump-table dvGrid out\\grid-%s.tsv" % t)
    back()
    dump("m%02d" % m)
    w("click navHikiotoshi")
    w("click btnRepHikiotoshiKakunin")
    w("wait FormOutHikiotoshiKakunin2")
    kakunin("k-" + t, ym, False)
    kakunin("k-%s-koza" % t, ym, True)
    back()
    w("click btnCreateBankFile")
    w("wait FormCreateBankFile2")
    w("set iDateYM " + ym)
    w("set iDate 2027/%02d/25" % m)
    w("key F11")
    w("filedialog out\\fb-%s.txt" % t)
    w("wait-long FormLogView2 120")
    w("dump-table Table out\\fb-%s-log.tsv" % t)
    w("click btnClose")
    w("wait FormCreateBankFile2")
    back()
    w("click btnXlsFurikomi")
    w("wait FormOutExcelFurikomi2")
    w("set iDateYM " + ym)
    w("wait FormOutExcelFurikomi2")
    w("key F11")
    w("filedialog out\\furikomi-%s.xlsx" % t)
    w("sleep 2500")
    w("expect-file out\\furikomi-%s.xlsx exists" % t)
    w("wait FormOutExcelFurikomi2")
    back()
    w("click btnXlsFurikomiIrai")
    w("wait FormOutExcelFurikomiIrai2")
    w("set iDateYM " + ym)
    w("wait FormOutExcelFurikomiIrai2")
    w("key F11")
    w("filedialog out\\irai-%s.xlsx" % t)
    w("sleep 1500")
    w("wait FormOutExcelFurikomiIrai2")
    w("expect-file out\\irai-%s.xlsx exists" % t)
    back()
    w("click btnXlsNofusho")
    w("wait FormOutExcelNofusho2")
    w("set iDateYM " + ym)
    w("wait FormOutExcelNofusho2")
    for i, r in ((1, "rdoNichii"), (2, "rdoKeni"), (3, "rdoShii")):
        w("set %s checked:true" % r)
        w("key F11")
        w("filedialog out\\nof-%s-%d.xlsx" % (t, i))
        w("sleep 1200")
        w("wait FormOutExcelNofusho2")
        w("expect-file out\\nof-%s-%d.xlsx exists" % (t, i))
    back()


OPS = {
    2: op_add,
    3: lambda: op_koza(10003, "2304", "1", 2, "7654321", "ﾌｼﾞｻﾜ ｲﾁﾛｳ", "神奈川県医師信用組合"),
    4: lambda: op_kaitei(1007, "31001", range(4, 13), 5000),
    5: lambda: (op_chosei(10002, [("2027/05", "12000", 5250, "口座①")]),
                op_chosei(10006, [("2027/05", "10157", 3000, "口座①"), ("2027/09", "40400", 500, "口座①")])),
    6: lambda: op_taikai(10004, "2027/06/30"),
    8: lambda: op_rejoin(10004, 10021, "2027/08/01"),
    9: lambda: op_pay(10013, 1, "第8グループ会", 3, "現金"),
    10: lambda: op_kaitei(501, "12000", range(10, 13), 11000),
    11: lambda: (op_koza(10021, "1", "1", 1, "1234567", "ｼﾖｳﾅﾝ ﾐｻｷ", "みずほ銀行"), op_taikai(10020, "2027/11/30")),
    12: lambda: op_chosei(10004, [("2027/12", "10157", 3000, "口座①")]),
}

w("# 1 年の業務（2027/01〜12）。毎月、操作をはさんで引落データを作り、確認表・FB・総合振込・振込依頼書・納付書を、作った直後の表から計算した期待値と不変条件に照らす")
w("#   年の終わりに、確認表（1〜12 月）・年間会費徴収明細書・年会費内訳書を出す。照らすのは X03-year.check.py（x03_check.py）")
w("#   期待値: FB の口座名義に使えない字（小書きのカナ）が無い（QA-159 の「正しくは」）。年間会費徴収明細書は、在籍期間の外の月を数えない今の決まり（product-model の ⑦）で照らす")
w("#   gen.py で作る")
w("#qa QA-039 QA-150 QA-159 QA-165")
w("#spec-open QA-039")
w("#db qa-demo")
w("#timeout %d" % (600 + 420 * last))
w("login 1 mihon")
w("wait-long FormMain2 60")
dump("m00")
w("dump-sql out\\m00\\t_bank_code.tsv SELECT * FROM t_bank_code ORDER BY ID_Auto")
for m in range(1, last + 1):
    month(m)
if last == 12:
    w("")
    w("# ======== 年の終わり ========")
    w("click navHikiotoshi")
    w("click btnRepHikiotoshiKakunin")
    w("wait FormOutHikiotoshiKakunin2")
    kakunin("k-2027all", "2027/01/01", False, "2027/12/01")
    back()
    w("click btnRepChosyuMeisaiYear")
    w("wait FormOutChosyuMeisaiYear2")
    w("set iTaishoYear 2027/01/01")
    for f in ("iKaiinFrom", "iKaiinTo", "iZaisekiFrom", "iZaisekiTo", "iIryoFrom", "iIryoTo"):
        w("set %s index:-1" % f)
    w("key F9")
    w("wait-long FormReportPreview2 180")
    w("show-value repInfo.MaxPage")
    w("click btnSave")
    w("filedialog out\\y-2027.pdf")
    w("wait-long FormReportPreview2 300")
    w("close")
    w("wait FormOutChosyuMeisaiYear2")
    back()
    w("click navKaiin")
    w("click btnRepKaihiUchiwakeYear")
    w("wait FormOutKaihiUchiwakeYear2")
    w("set iTaishoYear 2027/01/01")
    for f in ("iKaiinFrom", "iKaiinTo", "iZaisekiFrom", "iZaisekiTo"):
        w("set %s index:-1" % f)
    w("set iUchiwakeFrom index:0")
    for f in ("iTaishoYear.Value", "iKaiinFrom.SelectedValue", "iKaiinTo.SelectedValue", "iZaisekiFrom.SelectedIndex", "iZaisekiTo.SelectedIndex", "iUchiwakeFrom.SelectedIndex"):
        w("show-value " + f)
    w("key F9")
    w("wait-long FormReportPreview2 180")
    w("show-value repInfo.MaxPage")
    w("click btnSave")
    w("filedialog out\\r007-2027.pdf")
    w("wait-long FormReportPreview2 300")
    w("close")
    w("wait FormOutKaihiUchiwakeYear2")
    back()
    dump("final")

name = "X03-year" if last == 12 else "X03-m%02d" % last
with open(os.path.join(out_dir, name + ".txt"), "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(L) + "\n")
print(name, len(L), "行")
