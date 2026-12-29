"""R015-R017-demo.txt を作る。デモ用のデータで、R015・R016・R017 を出力条件ごとに PDF にする。"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen import *  # noqa

H = ["# R015-R017-demo デモ用のデータで、未入金者用請求書（R015）・年間会費徴収明細書（R016）・引落口座別集計表（R017）を、出力条件ごとに PDF にする",
     "# 照らすのは R015-R017-demo.check.py（r015_lib.py を使う。PyMuPDF の入った Python で流す）",
     "#db qa-demo", "#timeout 1500", "login 1 mihon", "wait FormMain2", "click navHikiotoshi"]
B = create_month("2027/01/01")
# 画面の一覧（B5）
for ym in ("2026/12/01", "2026/10/01"):
    B += ["", "click btnHikiotoshi", "wait FormHikiotoshi2", "set iDateYM " + ym, "wait FormHikiotoshi2", "sleep 500",
          "show-value iTotalCount.Value", "show-value iTotalCost.Value",
          "dump-table dvGrid out\\grid-%s.tsv" % ym[:7].replace("/", ""), "key F12", "wait FormMain2"]

B += ["", "click btnRepSeikyuMinyukin", "wait FormOutSeikyuMinyukin2"]
B += seikyu("s-1212", "2026/12/01")
B += seikyu("s-1212-again", "2026/12/01")
B += seikyu("s-1010", "2026/10/01")
B += seikyu("s-0101", "2027/01/01")
B += seikyu("s-1212-koza", "2026/12/01", sf=1, st=3)
B += seikyu("s-1212-koza-rev", "2026/12/01", sf=3, st=1)
B += seikyu("s-1212-genkin", "2026/12/01", sf=4, st=4)
B += seikyu("s-1212-from2", "2026/12/01", sf=2)
B += seikyu("s-1212-to1", "2026/12/01", st=1)
B += seikyu("s-range", "2026/12/01", kf=2, kt=8)
B += seikyu("s-range-rev", "2026/12/01", kf=8, kt=2)
B += seikyu("s-lo", "2026/12/01", kt=9)
B += seikyu("s-hi", "2026/12/01", kf=10)
B += seikyu("s-one", "2026/12/01", kf=15, kt=15)
B += seikyu("s-zero-kaiin", "2026/12/01", kf=7, kt=7, nodata=True)   # 10008 は 2025/03 に退会
B += seikyu("s-nodata", "2028/01/01", nodata=True)

B += open_form("btnRepChosyuMeisaiYear", "FormOutChosyuMeisaiYear2")
B += choshu("y-2026", "2026/01/01")
B += choshu("y-2026-again", "2026/01/01")
B += choshu("y-2025", "2025/01/01")
B += choshu("y-2027", "2027/01/01")
B += choshu("y-range", "2026/01/01", kf=2, kt=8)
B += choshu("y-range-rev", "2026/01/01", kf=8, kt=2)
B += choshu("y-lo", "2026/01/01", kt=9)
B += choshu("y-hi", "2026/01/01", kf=10)
B += choshu("y-zai12", "2026/01/01", zf=1, zt=2)
B += choshu("y-zai3", "2026/01/01", zf=3, zt=3)
B += choshu("y-zai-rev", "2026/01/01", zf=3, zt=1)
B += choshu("y-iryo2", "2026/01/01", irf=1, irt=1)
B += choshu("y-iryo-rev", "2026/01/01", irf=3, irt=0)
B += choshu("y-zero-kaiin", "2026/01/01", kf=8, kt=8, nodata=True)  # 10009 は 2015 年に退会
B += choshu("y-nodata", "2030/01/01", nodata=True)

B += open_form("btnRepHikiKozaShukei", "FormOutHikiotoshiKozaShukei2")
B += koza("k-1212", "2026/12/01")
B += koza("k-1212-again", "2026/12/01")
B += koza("k-1010", "2026/10/01")
B += koza("k-1111", "2026/11/01")
B += koza("k-0101", "2027/01/01")
B += koza("k-1012", "2026/10/01", "2026/12/01")
B += koza("k-1012-rev", "2026/12/01", "2026/10/01")
B += koza("k-same", "2026/12/01", "2026/12/01")
B += koza("k-all", "2025/04/01", "2027/01/01")
B += koza("k-tan-after-fuku", "2026/12/01")   # 複数月の後に単月へ戻す（終了の欄の値は残る）
B += koza("k-nodata", "2028/01/01", nodata=True)
B += koza("k-nodata-fuku", "2027/02/01", "2028/01/01", nodata=True)

write(os.path.join(os.path.dirname(os.path.abspath(__file__)), "R015-R017-demo.txt"), H, B)
