# R014-boundary の出力を確かめる。使い方: python R014-boundary.check.py <作業フォルダー>（Python には PyMuPDF が要る。r014_check.py の先頭）
import sys

import r014_check

c = r014_check.Checker(sys.argv[1], "boundary")
for name in c.cond:
    c.kakunin(name)
c.same("b-1111-koza", "b-1111-koza-rev", "支払方法の逆順。INV-28")
c.same("b-1012", "b-1012-rev", "年月の逆順。INV-28")
c.same("b-range", "b-range-rev", "会員の逆順。INV-28")
c.split("b-lo", "b-hi", "b-1111")
c.months(["b-1010", "b-1111", "b-1212"], "b-1012")
for ym, name in (("2026/10", "b-1010-koza"), ("2026/11", "b-1111-koza"), ("2026/12", "b-1212-koza"), ("2027/01", "b-0101-koza")):
    c.fb(ym, name)
    c.souhuri(ym, name)
c.others("b", "b-1111", [("kaiinmeisai-1111", "11_HikiotoshiKaiinMeisai"), ("ikaimeisai-1111", "12_HikiotoshiIkaiMeisai"), ("ikaishukei-1111", "13_HikiotoshiIkaiShukei"), ("kozashukei-1111", "17_HikiotoshiKozaShukei")])
c.seikyu("b-seikyu-1111", "b-1111")
c.grid("2026/11", "b-1111")
c.finish()
