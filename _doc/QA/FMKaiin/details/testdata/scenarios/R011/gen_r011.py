"""R011・R012・R013 のシナリオ（R011・R012・R013 の出力）を作る。使い方: python gen_r011.py
1 つの出力は、条件を入れる → 条件の欄の値を show-value で残す → F9 → PDF に保存、の順。
"""
import os

HERE = os.path.dirname(os.path.abspath(__file__))
FORM = {"R011": ("btnRepHikiMeisai", "FormOutHikiotoshiKaiinMeisai2", "iKaiin"),
        "R012": ("btnRepHikiIkaiMeisai", "FormOutHikiotoshiIkaiMeisai2", "iIkai"),
        "R013": ("btnRepHikiIkaiShukei", "FormOutHikiotoshiIkaiShukei2", "iIkai")}


def combo(field, v):
    if v is None:
        return ["set %s index:-1" % field]
    return ["type %s %s" % (field, v), "vkey Tab"]


def block(rep, name, ym, ym_to=None, rng=(None, None), cost=(None, None), save=True, nodata=False):
    btn, form, pre = FORM[rep]
    L = ["", "# " + name]
    L.append("set %s checked:true" % ("rdoFukusu" if ym_to else "rdoTangetsu"))
    L.append("set iTaishoYM %s/01" % ym)
    if ym_to:
        L.append("set iTaishoYMTo %s/01" % ym_to)
    L += combo(pre + "From", rng[0])
    L += combo(pre + "To", rng[1])
    if rep != "R013":
        for f, v in (("iCostFrom", cost[0]), ("iCostTo", cost[1])):
            L.append("set %s%s" % (f, "" if v is None else " " + str(v)))
    shows = ["rdoFukusu.Checked", "iTaishoYM.Value", "iTaishoYMTo.Value", pre + "From.SelectedValue", pre + "To.SelectedValue"]
    if rep != "R013":
        shows += ["iCostFrom.Value", "iCostTo.Value"]
    L += ["show-value " + s for s in shows]
    L.append("key F9")
    if nodata:
        L.append("msgbox OK 出力するデータがありません")
        L.append("wait " + form)
        return L
    L += ["wait-long FormReportPreview2 180", "show-value repInfo.MaxPage"]
    if save:
        L += ["click btnSave", "filedialog out\\%s.pdf" % name, "wait-long FormReportPreview2 300"]
    L += ["close", "wait " + form]
    return L


def open_form(rep):
    btn, form, _ = FORM[rep]
    return ["", "click navHikiotoshi", "click " + btn, "wait " + form]


def close_form():
    return ["key F12", "wait FormMain2"]


def write(name, head, body):
    with open(os.path.join(HERE, name + ".txt"), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(head + ["login 1 mihon", "wait FormMain2"] + body) + "\n")


# ---- デモ用: 3 つの帳票を、同じ条件の組で出す
body = []
for rep in ("R011", "R012", "R013"):
    t = rep.lower()
    body += open_form(rep)
    body += block(rep, t + "-d1212", "2026/12")
    body += block(rep, t + "-d1212-again", "2026/12")
    body += block(rep, t + "-d1010", "2026/10")
    body += block(rep, t + "-d1111", "2026/11")
    body += block(rep, t + "-d1012", "2026/10", "2026/12")
    body += block(rep, t + "-d1012-rev", "2026/12", "2026/10")
    body += block(rep, t + "-d-same", "2026/12", "2026/12")
    body += block(rep, t + "-d-all", "2025/04", "2026/12")
    if rep == "R011":
        body += block(rep, t + "-d-range", "2026/12", rng=(10003, 10012))
        body += block(rep, t + "-d-range-rev", "2026/12", rng=(10012, 10003))
        body += block(rep, t + "-d-lo", "2026/12", rng=(None, 10006))
        body += block(rep, t + "-d-hi", "2026/12", rng=(10007, None))
        body += block(rep, t + "-d-one", "2026/12", rng=(10002, 10002))
        body += block(rep, t + "-d-range-1012", "2026/10", "2026/12", rng=(10003, 10012))
    else:
        body += block(rep, t + "-d-range", "2026/12", rng=(21000, 40400))
        body += block(rep, t + "-d-range-rev", "2026/12", rng=(40400, 21000))
        body += block(rep, t + "-d-lo", "2026/12", rng=(None, 31001))
        body += block(rep, t + "-d-hi", "2026/12", rng=(31011, None))
        body += block(rep, t + "-d-one", "2026/12", rng=(12000, 12000))
        body += block(rep, t + "-d-range-1012", "2026/10", "2026/12", rng=(21000, 40400))
    if rep != "R013":
        body += block(rep, t + "-d-cost", "2026/12", cost=(1000, 5000))
        body += block(rep, t + "-d-cost-rev", "2026/12", cost=(5000, 1000))
        body += block(rep, t + "-d-cost-from", "2026/12", cost=(4500, None))
        body += block(rep, t + "-d-cost-to", "2026/12", cost=(None, 600))
    body += block(rep, t + "-nodata", "2030/01", nodata=True)
    body += close_form()

# 複数月を選んでから単月に戻すと、終了の月は使われない
for rep in ("R011", "R012", "R013"):
    t = rep.lower()
    btn, form, pre = FORM[rep]
    body += open_form(rep)
    body += ["", "# " + t + "-d-back", "set rdoFukusu checked:true", "set iTaishoYM 2026/12/01", "set iTaishoYMTo 2026/10/01",
             "set rdoTangetsu checked:true", "expect-enabled iTaishoYMTo false"]
    body += ["show-value " + s for s in ("rdoFukusu.Checked", "iTaishoYM.Value", "iTaishoYMTo.Value")]
    body += ["key F9", "wait-long FormReportPreview2 180", "show-value repInfo.MaxPage", "click btnSave",
             "filedialog out\\%s-d-back.pdf" % t, "wait-long FormReportPreview2 300", "close", "wait " + form]
    body += close_form()

write("R011-demo", ["# R011-demo R011・R012・R013 を、デモ用のデータで出す。照らすのは R011-demo.check.py",
                  "# 作り方は gen_r011.py。命令は testdata/tools/qa-commands.md", "#db qa-demo", "#timeout 1500"], body)
print("ok")


# ---- デモ用: 該当の無い条件（どれも「出力するデータがありません。」で止まるのが正しい。F-03 の決定）
def zero(rep):
    t = rep.lower()
    L = open_form(rep)
    if rep == "R011":
        L += block(rep, t + "-z-kaiin", "2026/12", rng=(10009, 10009), nodata=True)
        L += block(rep, t + "-z-cost", "2026/12", cost=(9000000, 9999999), nodata=True)
    else:
        L += block(rep, t + "-z-kaihi", "2026/12", rng=(40410, 40410), nodata=True)
        if rep == "R012":
            L += block(rep, t + "-z-cost", "2026/12", cost=(9000000, 9999999), nodata=True)
    return L + close_form()


for rep in ("R011", "R012", "R013"):
    write("R011-zero-" + rep.lower(), ["# R011-zero-%s %s で、該当の無い条件。知らせで止まるのが正しい（Test/cases の F-03 の決定）" % (rep.lower(), rep),
                                      "#db qa-demo"], zero(rep))

# ---- 境界用
body = []
for rep in ("R011", "R012", "R013"):
    t = rep.lower()
    body += open_form(rep)
    body += block(rep, t + "-b1010", "2026/10")
    body += block(rep, t + "-b1111", "2026/11")
    body += block(rep, t + "-b1011", "2026/10", "2026/11")
    if rep != "R013":
        body += block(rep, t + "-b-minus", "2026/11", cost=(-9999999, -1))
        body += block(rep, t + "-b-big", "2026/11", cost=(1000000, 9999999))
    body += ["", "# " + t + "-b1111 の絵", "set rdoTangetsu checked:true", "set iTaishoYM 2026/11/01", "key F9",
             "wait-long FormReportPreview2 180", "sleep 1500", "capture %s-b1111-preview" % t,
             "print-image repInfo out\\%s-b1111-print" % t, "close", "wait " + FORM[rep][1]]
    body += close_form()
write("R011-boundary", ["# R011-boundary R011・R012・R013 を、境界用のデータで出す。照らすのは R011-boundary.check.py", "#db qa-boundary", "#timeout 1500"], body)

# ---- 金額の範囲に 0 を入れたとき（0 も値として扱うのが正しい、として照らす）
body = []
for rep in ("R011", "R012"):
    t = rep.lower()
    body += open_form(rep)
    body += block(rep, t + "-c-00", "2026/11", cost=(0, 0))
    body += block(rep, t + "-c-0from", "2026/11", cost=(0, None))
    body += block(rep, t + "-c-0to", "2026/11", cost=(None, 0))
    body += block(rep, t + "-c-m1to0", "2026/11", cost=(-1, 0))
    body += close_form()
write("R011-cost0", ["# R011-cost0 金額の範囲の端に 0 を入れる（境界用のデータ。マイナスと 0 の行がある）。照らすのは R011-cost0.check.py", "#db qa-boundary", "#timeout 900"], body)

# ---- 会費の口座を書き換えたデモ用（R013）
SQL = [
    "sql UPDATE t_kaihi SET Kaihi_BankCode = 9998 WHERE CD_Kaihi = 40300",
    "sql UPDATE t_kaihi SET Kaihi_BankKozaNo = NULL WHERE CD_Kaihi = 40400",
    "sql UPDATE t_kaihi SET Kaihi_BankCode = NULL, Kaihi_BankCodeShiten = NULL, Kaihi_BankKozaType = NULL, Kaihi_BankKozaNo = NULL, Kaihi_BankKozaName = NULL, Kaihi_BankKozaNameKana = NULL WHERE CD_Kaihi = 40500",
    "sql UPDATE t_kaihi SET Kaihi_BankCode = 304, Kaihi_BankCodeShiten = 571 WHERE CD_Kaihi = 40600",
    "sql UPDATE t_kaihi SET Kaihi_BankCode = 484, Kaihi_BankCodeShiten = 1, Kaihi_BankKozaNameKana = '%s' WHERE CD_Kaihi = 40700" % ("ｱ" * 30),
    "sql UPDATE t_kaihi SET Kaihi_BankKozaNameKana = '%s' WHERE CD_Kaihi = 40800" % ("ｲ" * 32),
    "sql UPDATE t_kaihi SET Kaihi_BankCodeShiten = 998 WHERE CD_Kaihi = 40900",
]
body = open_form("R013") + block("R013", "r013-k1212", "2026/12")
body += ["", "# r013-k1212 の絵", "set rdoTangetsu checked:true", "set iTaishoYM 2026/12/01", "key F9", "wait-long FormReportPreview2 180",
         "sleep 1500", "capture r013-k1212-preview", "close", "wait FormOutHikiotoshiIkaiShukei2"] + close_form()
with open(os.path.join(HERE, "R011-bank.txt"), "w", encoding="utf-8", newline="\n") as f:
    f.write("\n".join(["# R011-bank R013 の口座の欄。会費マスターの口座を書き換えたデモ用のデータ（40300 はマスターに無い銀行、40400 は口座番号なし、"
                       "40500 は口座なし、40600・40700 は長い銀行名・支店名、40700 は名義 30 字、40800 は名義 32 字、40900 はマスターに無い支店）",
                       "#db qa-demo"] + SQL + ["login 1 mihon", "wait FormMain2"] + body) + "\n")

# ---- 参照切れの引落データ（会員マスターに無い会員、会費マスターに無い会費）
ORPHAN = [
    "sql INSERT INTO t_hikiotoshi (ID_Hikiotoshi, ID_Kaiin, ID_Kaihi, Hiki_DateYM, Hiki_Cost, Hiki_Shiharai, LastUpdate, LastUpdateUser) VALUES (900001, 9999, 1, #2026/12/01#, 1234, 1, #2026/12/10#, 1)",
    "sql INSERT INTO t_hikiotoshi (ID_Hikiotoshi, ID_Kaiin, ID_Kaihi, Hiki_DateYM, Hiki_Cost, Hiki_Shiharai, LastUpdate, LastUpdateUser) VALUES (900002, 1, 99999, #2026/12/01#, 4321, 1, #2026/12/10#, 1)",
]
for rep in ("R011", "R012", "R013"):
    t = rep.lower()
    with open(os.path.join(HERE, "R011-orphan-%s.txt" % t), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(["# R011-orphan-%s 会員マスターに無い会員（ID 9999）と、会費マスターに無い会費（ID 99999）の引落データが 1 行ずつある月を出す" % t,
                           "#db qa-demo"] + ORPHAN + ["login 1 mihon", "wait FormMain2"] + open_form(rep) + block(rep, t + "-o1212", "2026/12") + close_form()) + "\n")
print("ok2")


# ---- 条件の画面（F024・F025・F026）の入力の検査。見るだけの命令が多い。結果は result.log を読む
def form_ops(rep):
    t = rep.lower()
    btn, form, pre = FORM[rep]
    L = ["", "res", "open-time click:%s %s" % (btn, form) if False else "click navHikiotoshi", "open-time click:%s %s" % (btn, form)]
    L += ["show-focus", "show-value rdoTangetsu.Checked", "show-value iTaishoYM.Value", "show-value iTaishoYMTo.Value",
          "expect-enabled iTaishoYMTo false", "capture %s-open" % t, "tab-order Tab 8", "tab-order Shift+Tab 8", "tab-order Enter 8"]
    # 必須
    L += ["", "# 必須", "set iTaishoYM", "key F9", "show-tooltip", "show-focus", "msgbox-none",
          "set iTaishoYM 2026/12/01", "set rdoFukusu checked:true", "show-value iTaishoYMTo.Value", "expect-enabled iTaishoYMTo true",
          "set iTaishoYMTo", "key F9", "show-tooltip", "show-focus", "msgbox-none",
          "set rdoTangetsu checked:true", "set rdoFukusu checked:true", "show-value iTaishoYMTo.Value", "set rdoTangetsu checked:true"]
    # 年月の打ち方
    L += ["", "# 年月の打ち方"]
    for v in ("202611", "R8.11", "２０２６／１１", "H31.4", "11", "2026/2/30", "2026/13", "abc"):
        L += ["type iTaishoYM 2026/12", "vkey Tab", "type iTaishoYM " + v, "vkey Tab", "show-value iTaishoYM.Value", "show-text iTaishoYM"]
    # 範囲の欄
    L += ["", "# 範囲の欄"]
    vals = ["10003", "010003", "1000", "見本", "ミホン", "99998"] if rep == "R011" else ["40400", "内科", "ナイカ", "99998", "3", "00003"]
    for v in vals:
        L += ["set %sFrom index:-1" % pre, "type %sFrom %s" % (pre, v), "vkey Tab", "show-value %sFrom.SelectedValue" % pre, "show-text %sFrom" % pre]
    L += ["set %sFrom index:-1" % pre, "paste %sFrom 40400" % pre if rep != "R011" else "paste %sFrom 10003" % pre, "vkey Tab",
          "show-value %sFrom.SelectedValue" % pre, "set %sFrom index:-1" % pre]
    # 金額
    if rep != "R013":
        L += ["", "# 金額"]
        for v in ("1234567", "12345678", "-1234567", "-12345678", "１２３", "1.5", "1,000", "abc", "--5", "5-", "0", "-0"):
            L += ["type iCostFrom " + v, "vkey Tab", "show-value iCostFrom.Value", "show-text iCostFrom"]
        for v in ("\\s1,000\\s", "12345678", "1.5", "-5000", "1000\\r\\n"):
            L += ["paste iCostFrom " + v, "vkey Tab", "show-value iCostFrom.Value", "show-text iCostFrom"]
        L += ["type iCostFrom 1000", "vkey Ctrl+Shift+D6", "show-text iCostFrom", "vkey Tab", "show-value iCostFrom.Value", "show-text iCostFrom",
              "set iCostFrom", "set iCostTo"]
    # F9 の連打
    L += ["", "# F9 の連打", "set iTaishoYM 2026/12/01", "focus iTaishoYM", "vkey F9 3 50", "wait-long FormReportPreview2 180", "close",
          "wait " + form, "msgbox-none", "show-top"]
    # 欄に打った直後に F9（欄を離れずに）
    L += ["", "# 欄を離れずに F9", "type iTaishoYM 2026/10", "vkey F9", "wait-long FormReportPreview2 180", "show-value repInfo.MaxPage",
          "click btnSave", "filedialog out\\%s-f-noleave.pdf" % t, "wait-long FormReportPreview2 300", "close", "wait " + form]
    # 保存の画面での取り消し
    L += ["", "# 保存の取り消し", "key F9", "wait-long FormReportPreview2 180", "click btnSave", "filedialog cancel", "wait FormReportPreview2",
          "close", "wait " + form]
    # Esc・F12
    L += ["", "# Esc と F12", "vkey Escape", "show-top", "key F12", "wait FormMain2"]
    # 開け閉めの繰り返し
    L += ["", "# 開け閉め", "res", "repeat 20 click navHikiotoshi | click %s | wait %s | key F12 | wait FormMain2" % (btn, form), "res"]
    return L


for rep, fid in (("R011", "F024"), ("R012", "F025"), ("R013", "F026")):
    with open(os.path.join(HERE, "R011-%s-ops.txt" % fid), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(["# R011-%s-ops %s の条件の画面の入力。見るだけの命令が多いので、結果は result.log を読む" % (fid, fid), "#db qa-demo", "#timeout 900",
                           "login 1 mihon", "wait FormMain2"] + form_ops(rep)) + "\n")


# ---- QA-001・QA-003・QA-004 が、この画面でも起きるか（1 回ずつ）
def known(rep):
    t = rep.lower()
    btn, form, pre = FORM[rep]
    L = open_form(rep)
    # QA-001: 複数月で、開始の年を打ち間違えてから直す
    L += ["", "# %s-k-qa001" % t, "set rdoFukusu checked:true", "type iTaishoYM 3026/11", "vkey Tab", "type iTaishoYM 2026/11", "vkey Tab",
          "set iTaishoYMTo 2026/12/01"]
    L += ["show-value " + s for s in ("rdoFukusu.Checked", "iTaishoYM.Value", "iTaishoYMTo.Value", pre + "From.SelectedValue", pre + "To.SelectedValue")]
    L += ["show-text iTaishoYM", "key F9", "wait-long FormReportPreview2 180", "show-value repInfo.MaxPage", "capture %s-k-qa001" % t,
          "click btnSave", "filedialog out\\%s-k-qa001.pdf" % t, "wait-long FormReportPreview2 300", "close", "wait " + form]
    L += ["set rdoTangetsu checked:true", "key F9", "show-top"]
    L += ["msgbox OK", "wait " + form] if True else []
    L += close_form() + open_form(rep)
    # QA-003: 読めない年月を打って、欄を離れずに F9
    L += ["", "# %s-k-qa003" % t, "set rdoTangetsu checked:true", "type iTaishoYM 2026/11", "vkey Tab", "type iTaishoYM 2026/13", "vkey F9",
          "wait-long FormReportPreview2 180", "show-value repInfo.MaxPage", "close", "wait " + form, "show-value iTaishoYM.Value"]
    # QA-004: 一覧に無いコードを打って F9
    L += ["", "# %s-k-qa004" % t, "set iTaishoYM 2026/12/01", "type %sFrom 99998" % pre, "vkey F9", "wait-long FormReportPreview2 180",
          "show-value repInfo.MaxPage", "close", "wait " + form, "show-value %sFrom.SelectedValue" % pre]
    return L + close_form()


body = []
for rep in ("R011", "R012", "R013"):
    body += known(rep)
write("R011-known", ["# R011-known QA-001・QA-003・QA-004 が F024〜F026 でも起きるかを、1 回ずつ見る。照らすのは R011-known.check.py（QA-001 の PDF）",
                   "#db qa-demo", "#timeout 900"], body)
print("ok3")


# ---- 負荷用。時間は result/timing.log、メモリーは res の行
body = ["", "res"]
for rep in ("R011", "R012", "R013"):
    t = rep.lower()
    body += open_form(rep)
    body += block(rep, t + "-l1111", "2026/11")
    body += block(rep, t + "-l1011", "2026/10", "2026/11")
    body += ["", "# %s-l1111 の最後のページ" % t, "set rdoTangetsu checked:true", "set iTaishoYM 2026/11/01", "key F9",
             "wait-long FormReportPreview2 180", "sleep 1500", "capture %s-l1111-first" % t, "click btnPageLast", "sleep 1000",
             "capture %s-l1111-last" % t, "res", "close", "wait " + FORM[rep][1]]
    # 12 か月（R013 は 120 か月すべて）。PDF にはせず、時間とページ数と、出力のビューの合計だけを見る
    a = "2016/12" if rep == "R013" else "2025/12"
    body += ["", "# %s-l-long" % t, "set rdoFukusu checked:true", "set iTaishoYM %s/01" % a, "set iTaishoYMTo 2026/11/01", "key F9",
             "wait-long FormReportPreview2 900", "show-value repInfo.MaxPage", "dump-table repInfo.View out\\%s-l-long.tsv" % t, "res",
             "close", "wait " + FORM[rep][1], "res"]
    body += close_form()
body += ["", "res"]
write("R011-load", ["# R011-load R011・R012・R013 を、負荷用のデータで出す。照らすのは R011-load.check.py。時間は result/timing.log", "#db qa-load", "#timeout 3600"], body)
print("ok4")


# ---- 該当の無い医会の範囲で出た帳票を、証拠に残す（R011-zero-r012・r013 の 2 回めの起こし直し）
body = []
for rep in ("R012", "R013"):
    t = rep.lower()
    body += open_form(rep)
    body += block(rep, t + "-z2-kaihi", "2026/12", rng=(40410, 40410))
    body += ["capture %s-z2-kaihi" % t] if False else []
    body += close_form()
write("R011-zero2", ["# R011-zero2 R012・R013 で、該当の無い医会の範囲を選んで出す（QA-013・QA-013 の証拠。知らせで止まるのが正しい）", "#db qa-demo"], body)
print("ok5")
