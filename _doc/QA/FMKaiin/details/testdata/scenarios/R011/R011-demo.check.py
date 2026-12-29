# R011-demo の出力を確かめる。使い方: python R011-demo.check.py <作業フォルダー>（部品は r011_check.py）
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], "demo")
c.all_pdfs()
for t in ("r011", "r012", "r013"):
    c.same(t + "-d1212", t + "-d1212-again", "同じ条件で 2 回")
    c.same(t + "-d1212", t + "-d-same", "複数月で、開始と終了が同じ月")
    c.same(t + "-d1212", t + "-d-back", "複数月から単月に戻すと、終了の月を使わない")
    c.same(t + "-d1012", t + "-d1012-rev", "年月の逆順。INV-28")
    c.same(t + "-d-range", t + "-d-range-rev", "範囲の逆順。INV-28")
    c.split([t + "-d-lo", t + "-d-hi"], t + "-d1212")
    c.split([t + "-d1010", t + "-d1111", t + "-d1212"], t + "-d1012", "INV-26 の行")
    c.sum_months([t + "-d1010", t + "-d1111", t + "-d1212"], t + "-d1012")
for t in ("r011", "r012"):
    c.same(t + "-d-cost", t + "-d-cost-rev", "金額の逆順")
for s in ("-d1212", "-d1012", "-d-all"):
    c.inv20(["r011" + s, "r012" + s, "r013" + s])
    c.inv22("r012" + s, "r013" + s)
    c.inv23("r011" + s, "r012" + s)
c.finish()
