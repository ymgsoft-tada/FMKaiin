"""R015-R017-load.txt を作る。負荷用のデータ（会員 1,800 人・120 か月）で、R015・R016・R017 を出して時間とメモリーを見る。"""
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gen import *  # noqa

H = ["# R015-R017-load 負荷用のデータで、R015・R016・R017 を PDF にし、時間（timing.log）とメモリー（res）を見る。照らすのは R015-R017-load.check.py",
     "#db qa-load", "#timeout 2400", "login 1 mihon", "wait FormMain2", "click navHikiotoshi", "res",
     "", "click btnRepSeikyuMinyukin", "wait FormOutSeikyuMinyukin2"]
B = seikyu("ls-1111", "2026/11/01") + ["res"]
B += seikyu("ls-1111-again", "2026/11/01") + ["res"]
B += open_form("btnRepChosyuMeisaiYear", "FormOutChosyuMeisaiYear2")
B += choshu("ly-2026", "2026/01/01") + ["res"]
B += choshu("ly-2025", "2025/01/01") + ["res"]
B += open_form("btnRepHikiKozaShukei", "FormOutHikiotoshiKozaShukei2")
B += koza("lk-1111", "2026/11/01")
B += koza("lk-1011", "2026/10/01", "2026/11/01")
B += koza("lk-all", "2016/12/01", "2026/11/01") + ["res"]
write(os.path.join(os.path.dirname(os.path.abspath(__file__)), "R015-R017-load.txt"), H, B)
