"""R015-R017-boundary.txt と R016-2019.txt を作る。境界用のデータ。"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen import *  # noqa

HERE = os.path.dirname(os.path.abspath(__file__))

H = ["# R015-R017-boundary 境界用のデータで、R015・R016・R017 を PDF にする（改ページの境目、0 円・マイナス・大きい金額、同じ会費の 2 行、支払方法 0）",
     "# 照らすのは R015-R017-boundary.check.py", "#db qa-boundary", "#timeout 1200", "login 1 mihon", "wait FormMain2", "click navHikiotoshi",
     "", "click btnRepSeikyuMinyukin", "wait FormOutSeikyuMinyukin2"]
B = seikyu("bs-1111", "2026/11/01")
B += seikyu("bs-1010", "2026/10/01")
B += seikyu("bs-1111-koza", "2026/11/01", sf=1, st=3)
B += seikyu("bs-1111-genkin", "2026/11/01", sf=4, st=4)
B += open_form("btnRepChosyuMeisaiYear", "FormOutChosyuMeisaiYear2")
B += choshu("by-2026", "2026/01/01")
B += open_form("btnRepHikiKozaShukei", "FormOutHikiotoshiKozaShukei2")
B += koza("bk-1111", "2026/11/01")
B += koza("bk-1011", "2026/10/01", "2026/11/01")
write(os.path.join(HERE, "R015-R017-boundary.txt"), H, B)

# 改元の年（2019 年）。3301 は 2019/04/30（平成）、3302 は 2019/05/01（令和）に入会。12 か月の行を直接入れる
sql = []
n = 9000
for cd, kid in ((3301, 37), (3302, 38)):
    for m in range(1, 13):
        n += 1
        sql.append("sql INSERT INTO t_hikiotoshi (ID_Auto, ID_Hikiotoshi, ID_Kaiin, ID_Kaihi, Hiki_DateYM, Hiki_Cost, Hiki_Memo, Hiki_Shiharai, LastUpdate, LastUpdateUser)"
                   " VALUES (%d, %d, %d, 4, #2019/%02d/01#, 5500, '', 1, #2019/%02d/10#, 1)" % (n, n, kid, m, m))
H2 = ["# R016-2019 改元の年の年間会費徴収明細書。入会月より前の月を空けるかどうかが、対象年の打ち方（「2019」か「H31」か）で変わらないか",
      "# 3301 は 2019/04/30、3302 は 2019/05/01 に入会。どちらも 2019 年の 12 か月に 5,500 円の行を直接入れる",
      "# 正しくは、どちらの打ち方でも、3301 は 1〜3 月、3302 は 1〜4 月が空欄（product-model の ⑦）。照らすのは R016-2019.check.py",
      "#db qa-boundary", "#timeout 600"] + sql + ["login 1 mihon", "wait FormMain2", "click navHikiotoshi",
                                                 "click btnRepChosyuMeisaiYear", "wait FormOutChosyuMeisaiYear2"]
B2 = []
for name, typed in (("e-2019-seireki", "2019"), ("e-2019-H31", "H31"), ("e-2019-R1", "R1")):
    B2 += ["", "# " + name, "type iTaishoYear " + typed, "vkey Tab", "show-value iTaishoYear.Value", "show-text iTaishoYear"]
    B2 += kaiin("iKaiinFrom", 35) + kaiin("iKaiinTo", 36)
    B2 += out(name, "FormOutChosyuMeisaiYear2")
write(os.path.join(HERE, "..", "R016", "R016-2019.txt"), H2, B2)
