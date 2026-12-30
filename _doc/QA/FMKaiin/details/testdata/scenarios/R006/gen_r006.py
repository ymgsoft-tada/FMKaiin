"""R006～R010・F013～F016のシナリオを作る。使い方: python gen_r006.py <出力のフォルダー>
できるもの: R006-demo.txt・R006-boundary.txt・R006-load.txt（照らすのは同じ名前の .check.py）。命令は testdata/tools/qa-commands.md。
"""
import os
import sys

OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.dirname(os.path.abspath(__file__))

FORM = {"R006": ("btnRepKaihiUchiwakeMonth", "FormOutKaihiUchiwakeMonth2"), "R007": ("btnRepKaihiUchiwakeYear", "FormOutKaihiUchiwakeYear2"),
        "R008": ("btnRepKaihiList", "FormOutKaihiList2"), "R010": ("btnRepKaihiYoteiYear", "FormOutKaihiYoteiYear2")}


def combo(f, v):
    if v is None:
        return ["set %s index:-1" % f]
    return ["type %s %s" % (f, v), "vkey Tab"]


def block(rep, name, date=None, k=(None, None), z=(1, 2), u=0, t=(0, 0), h=(None, None), bank=False, hidden=False, ir=(None, None), zero=False, again=False):
    L = ["", "# " + name]
    if rep in ("R006", "R010"):
        L.append("set iTaishoYM %s" % date)
    if rep == "R007":
        L.append("set iTaishoYear %s" % date)
    if rep in ("R006", "R007", "R010"):
        L += combo("iKaiinFrom", k[0]) + combo("iKaiinTo", k[1])
        L += ["set iZaisekiFrom index:%d" % z[0], "set iZaisekiTo index:%d" % z[1]]
    if rep in ("R006", "R007"):
        L.append("set iUchiwakeFrom index:%d" % u)
    if rep == "R010":
        L += combo("iIryoFrom", ir[0]) + combo("iIryoTo", ir[1])
    if rep == "R008":
        L += ["set iTypeKaihiFrom index:%d" % t[0], "set iTypeKaihiTo index:%d" % t[1]]
        L += combo("iKaihiFrom", h[0]) + combo("iKaihiTo", h[1])
        L += ["set iFlgBankList checked:%s" % ("true" if bank else "false"), "set iFlgHidden checked:%s" % ("true" if hidden else "false")]
    show = {"R006": ["iTaishoYM.Value", "iKaiinFrom.SelectedValue", "iKaiinTo.SelectedValue", "iZaisekiFrom.SelectedIndex", "iZaisekiTo.SelectedIndex", "iUchiwakeFrom.SelectedIndex"],
            "R007": ["iTaishoYear.Value", "iKaiinFrom.SelectedValue", "iKaiinTo.SelectedValue", "iZaisekiFrom.SelectedIndex", "iZaisekiTo.SelectedIndex", "iUchiwakeFrom.SelectedIndex"],
            "R008": ["iTypeKaihiFrom.SelectedIndex", "iTypeKaihiTo.SelectedIndex", "iKaihiFrom.SelectedValue", "iKaihiTo.SelectedValue", "iFlgBankList.Checked", "iFlgHidden.Checked"],
            "R010": ["iTaishoYM.Value", "iKaiinFrom.SelectedValue", "iKaiinTo.SelectedValue", "iZaisekiFrom.SelectedIndex", "iZaisekiTo.SelectedIndex", "iIryoFrom.SelectedValue", "iIryoTo.SelectedValue"]}[rep]
    L += ["show-value " + s for s in show]
    # 選んだ値が空でないことを確かめる（一覧に無いコードは知らせなしに空になる。QA-004）
    for f, v in (("iKaiinFrom", k[0]), ("iKaiinTo", k[1]), ("iKaihiFrom", h[0]), ("iKaihiTo", h[1]), ("iIryoFrom", ir[0]), ("iIryoTo", ir[1])):
        if v is not None:
            sql = {"iKaiin": "SELECT ID_Kaiin FROM t_kaiin WHERE CD_Kaiin = %s", "iKaihi": "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = %s",
                   "iIryo": "SELECT ID_Iryokikan FROM t_iryokikan WHERE IRK_Code = %s"}[f.replace("From", "").replace("To", "")]
            L.append("expect-value-sql %s.SelectedValue %s" % (f, sql % v))
    L.append("key F9")
    if zero:
        L += ["msgbox OK 出力するデータがありません", "wait " + FORM[rep][1]]
        return L
    L += ["wait-long FormReportPreview2 300", "show-value repInfo.MaxPage", "click btnSave", "filedialog out\\%s.pdf" % name,
          "wait-long FormReportPreview2 600", "close", "wait " + FORM[rep][1]]
    return L


def scenario(title, db, blocks, timeout=1800):
    L = ["# " + title, "#db " + db, "#timeout %d" % timeout, "login 1 mihon", "wait FormMain2"]
    cur = None
    for rep, kw in blocks:
        bank = rep == "R009"
        rep = "R008" if bank else rep
        if bank:
            kw = dict(kw, bank=True)
        if rep != cur:
            if cur:
                L += ["key F12", "wait FormMain2"]
            L += ["", "click navKaiin", "click " + FORM[rep][0], "wait " + FORM[rep][1]]
            cur = rep
        L += block(rep, **kw)
    L += ["key F12", "wait FormMain2"]
    return "\n".join(L) + "\n"


demo = []
for n, d in (("r006-d1212", "2026/12/01"), ("r006-d1212-again", "2026/12/01"), ("r006-d1010", "2026/10/01"), ("r006-d0909", "2026/09/01"), ("r006-d2504", "2025/04/01")):
    demo.append(("R006", dict(name=n, date=d)))
demo += [
    ("R006", dict(name="r006-d-zall", date="2026/02/01", z=(0, 0))),
    ("R006", dict(name="r006-d-z33", date="2026/02/01", z=(3, 3))),
    ("R006", dict(name="r006-d-z12", date="2026/02/01", z=(1, 2))),
    ("R006", dict(name="r006-d-zrev", date="2026/02/01", z=(3, 1))),
    ("R006", dict(name="r006-d-range", date="2026/12/01", k=("10003", "10012"))),
    ("R006", dict(name="r006-d-range-rev", date="2026/12/01", k=("10012", "10003"))),
    ("R006", dict(name="r006-d-lo", date="2026/12/01", k=(None, "10006"))),
    ("R006", dict(name="r006-d-hi", date="2026/12/01", k=("10007", None))),
    ("R006", dict(name="r006-d-one", date="2026/12/01", k=("10005", "10005"))),
    ("R006", dict(name="r006-d-u1", date="2026/12/01", u=1)),
    ("R006", dict(name="r006-d-u2", date="2026/12/01", u=2)),
    ("R006", dict(name="r006-d-z-nodata", date="2030/01/01", zero=True)),
    ("R006", dict(name="r006-d-z-taikai", date="2026/12/01", z=(3, 3), zero=True)),
    ("R006", dict(name="r006-d-z-kaiin", date="2026/12/01", k=("10009", "10009"), z=(0, 0), zero=True)),
]
for n, y in (("r007-d2026", "2026/01/01"), ("r007-d2026-again", "2026/06/15"), ("r007-d2025", "2025/01/01"), ("r007-d2027", "2027/01/01")):
    demo.append(("R007", dict(name=n, date=y)))
demo += [
    ("R007", dict(name="r007-d-zall", date="2026/01/01", z=(0, 0))),
    ("R007", dict(name="r007-d-zrev", date="2026/01/01", z=(2, 1))),
    ("R007", dict(name="r007-d-range", date="2026/01/01", k=("10003", "10012"))),
    ("R007", dict(name="r007-d-range-rev", date="2026/01/01", k=("10012", "10003"))),
    ("R007", dict(name="r007-d-lo", date="2026/01/01", k=(None, "10006"))),
    ("R007", dict(name="r007-d-hi", date="2026/01/01", k=("10007", None))),
    ("R007", dict(name="r007-d-u1", date="2026/01/01", u=1)),
    ("R007", dict(name="r007-d-u2", date="2026/01/01", u=2)),
    ("R007", dict(name="r007-d1990", date="1990/01/01", z=(0, 0))),
    ("R007", dict(name="r007-d-taikai-past", date="2026/01/01", k=("10009", "10009"), z=(3, 3))),
]
demo += [
    ("R008", dict(name="r008-d-all")),
    ("R008", dict(name="r008-d-all-again")),
    ("R008", dict(name="r008-d-hidden", hidden=True)),
    ("R008", dict(name="r008-d-t1", t=(1, 1))),
    ("R008", dict(name="r008-d-t2", t=(2, 2))),
    ("R008", dict(name="r008-d-t3", t=(3, 3))),
    ("R008", dict(name="r008-d-trev", t=(3, 1))),
    ("R008", dict(name="r008-d-code", h=("12000", "15000"))),
    ("R008", dict(name="r008-d-code-rev", h=("15000", "12000"))),
    ("R008", dict(name="r008-d-code-lo", h=(None, "12020"))),
    ("R009", dict(name="r009-d-all", bank=True)),
    ("R009", dict(name="r009-d-hidden", bank=True, hidden=True)),
    ("R009", dict(name="r009-d-t1", bank=True, t=(1, 1))),
    ("R009", dict(name="r009-d-code", bank=True, h=("12000", "15000"))),
    ("R008", dict(name="r008-d-z-type3hidden", t=(3, 3), h=("12000", "12010"), zero=True)),
]
for n, d in (("r010-d2601", "2026/01/01"), ("r010-d2612", "2026/12/01"), ("r010-d2612-again", "2026/12/01"), ("r010-d2607", "2026/07/01"), ("r010-d2504", "2025/04/01"), ("r010-d2701", "2027/01/01")):
    demo.append(("R010", dict(name=n, date=d)))
demo += [
    ("R010", dict(name="r010-d-zall", date="2026/01/01", z=(0, 0))),
    ("R010", dict(name="r010-d-range", date="2026/01/01", k=("10003", "10012"))),
    ("R010", dict(name="r010-d-range-rev", date="2026/01/01", k=("10012", "10003"))),
    ("R010", dict(name="r010-d-iryo", date="2026/01/01", ir=("20002", "20003"))),
    ("R010", dict(name="r010-d-iryo-rev", date="2026/01/01", ir=("20003", "20002"))),
    ("R010", dict(name="r010-d-iryo-lo", date="2026/01/01", ir=(None, "20001"))),
]
# R008 の会費区分 3 には、コードの範囲 12000～12010（区分 1）の会費が無いので 0 件

# R007 と R010（1 月から）の年額をそろえる（INV-43）
r2 = [("R007", dict(name="r007-d2026-zall", date="2026/01/01", z=(0, 0)))]

open(os.path.join(OUT, "R006-demo.txt"), "w", encoding="utf-8", newline="\n").write(
    "# R006-demo R006～R010 を、デモ用のデータで出す。照らすのは R006-demo.check.py（部品は r006_check.py）\n#   期待値は正しい動き（r006_check.py の先頭）\n# 作り方は gen_r006.py\n#qa QA-124\n" +
    scenario("R006-demo", "qa-demo", demo + r2, 2400))

bnd = []
for n, d in (("r006-b2610", "2026/10/01"), ("r006-b2611", "2026/11/01")):
    bnd.append(("R006", dict(name=n, date=d, z=(0, 0))))
bnd.append(("R006", dict(name="r006-b2611-def", date="2026/11/01")))
for n, y in (("r007-b2026", "2026/01/01"), ("r007-b2027", "2027/01/01")):
    bnd.append(("R007", dict(name=n, date=y, z=(0, 0))))
bnd.append(("R007", dict(name="r007-b2026-def", date="2026/01/01")))
bnd += [("R008", dict(name="r008-b-hidden", hidden=True)), ("R009", dict(name="r009-b-hidden", bank=True, hidden=True))]
for n, d in (("r010-b2601", "2026/01/01"), ("r010-b2610", "2026/10/01"), ("r010-b2701", "2027/01/01")):
    bnd.append(("R010", dict(name=n, date=d, z=(0, 0))))
open(os.path.join(OUT, "R006-boundary.txt"), "w", encoding="utf-8", newline="\n").write(
    "# R006-boundary R006～R010 を、境界用のデータで出す。照らすのは R006-boundary.check.py（部品は r006_check.py）\n#   期待値は正しい動き（r006_check.py の先頭）\n# 作り方は gen_r006.py\n#qa QA-122 QA-124 QA-125\n" +
    scenario("R006-boundary", "qa-boundary", bnd, 2400))

load = [("R006", dict(name="r006-l2611", date="2026/11/01")), ("R007", dict(name="r007-l2026", date="2026/01/01")),
        ("R008", dict(name="r008-l-hidden", hidden=True)), ("R009", dict(name="r009-l-hidden", bank=True, hidden=True)),
        ("R010", dict(name="r010-l2601", date="2026/01/01"))]
txt = scenario("R006-load", "qa-load", load, 3600)
txt = txt.replace("key F9\nwait-long", "res\nkey F9\nwait-long").replace("close\nwait", "close\nres\nwait")
open(os.path.join(OUT, "R006-load.txt"), "w", encoding="utf-8", newline="\n").write(
    "# R006-load R006～R010 を、負荷用のデータで出す。時間は result/timing.log、メモリは res の行。照らすのは R006-load.check.py（部品は r006_check.py）\n#   期待値は正しい動き（r006_check.py の先頭）\n# 作り方は gen_r006.py\n#qa QA-124 QA-125\n" + txt)
