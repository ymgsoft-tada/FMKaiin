# R014-load の出力を確かめる。使い方: python R014-load.check.py <作業フォルダー>（Python には PyMuPDF が要る。r014_check.py の先頭）
import sys

import r014_check

c = r014_check.Checker(sys.argv[1], "load")
for name in c.cond:
    c.kakunin(name)
c.split("l-lo", "l-hi", "l-1111")
c.months(["l-1010", "l-1111"], "l-1011")
c.fb("2026/11", "l-1111-koza")
c.souhuri("2026/11", "l-1111-koza")
c.others("l", "l-1111", [("kaiinmeisai-1111", "11_HikiotoshiKaiinMeisai"), ("ikaimeisai-1111", "12_HikiotoshiIkaiMeisai"), ("ikaishukei-1111", "13_HikiotoshiIkaiShukei"), ("kozashukei-1111", "17_HikiotoshiKozaShukei")])
c.grid("2026/11", "l-1111")
c.finish()
