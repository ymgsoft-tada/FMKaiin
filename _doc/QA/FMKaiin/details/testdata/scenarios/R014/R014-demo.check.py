# R014-demo の出力を確かめる。使い方: python R014-demo.check.py <作業フォルダー>（Python には PyMuPDF が要る。r014_check.py の先頭）
import sys

import r014_check

c = r014_check.Checker(sys.argv[1], "demo")
for name in c.cond:
    c.kakunin(name)
c.same("d-1212", "d-1212-again", "同じ条件で 2 回")
c.same("d-1212", "d-same", "複数月で、開始と終了が同じ月")
c.same("d-1212-koza", "d-1212-koza-rev", "支払方法の逆順。INV-28")
c.same("d-1012", "d-1012-rev", "年月の逆順。INV-28")
c.same("d-range", "d-range-rev", "会員の逆順。INV-28")
c.split("d-lo", "d-hi", "d-1212")
c.months(["d-1010", "d-1111", "d-1212"], "d-1012")
for ym, name in (("2026/12", "d-1212-koza"), ("2026/10", "d-1010-koza"), ("2027/01", "d-0101-koza")):
    c.fb(ym, name)
    c.souhuri(ym, name)
TAGS = [("kaiinmeisai", "11_HikiotoshiKaiinMeisai"), ("ikaimeisai", "12_HikiotoshiIkaiMeisai"), ("ikaishukei", "13_HikiotoshiIkaiShukei"), ("kozashukei", "17_HikiotoshiKozaShukei")]
c.others("d", "d-1212", [(t + "-1212", r) for t, r in TAGS])
c.others("d", "d-1012", [(t + "-1012", r) for t, r in TAGS])
c.seikyu("d-seikyu-1212", "d-1212")
c.grid("2026/12", "d-1212")
c.grid("2026/10", "d-1010")
c.finish()
