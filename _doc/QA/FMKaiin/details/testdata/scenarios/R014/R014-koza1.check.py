# R014-koza1 の出力を確かめる。使い方: python R014-koza1.check.py <作業フォルダー>（Python には PyMuPDF が要る。r014_check.py の先頭）
import sys

import r014_check

c = r014_check.Checker(sys.argv[1], "demo")
c.kakunin("k1-1212")
c.table["koza"] = [r for r in c.table["k1-1212"] if r[1] != "9999"]
c.fb("2026/12", "koza")
c.finish()
