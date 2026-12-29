# R011-boundary の出力を確かめる。使い方: python R011-boundary.check.py <作業フォルダー>（部品は r011_check.py）
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], "boundary")
c.all_pdfs()
for t in ("r011", "r012", "r013"):
    c.split([t + "-b1010", t + "-b1111"], t + "-b1011", "INV-26 の行")
    c.sum_months([t + "-b1010", t + "-b1111"], t + "-b1011")
for s in ("-b1010", "-b1111", "-b1011"):
    c.inv20(["r011" + s, "r012" + s, "r013" + s])
    c.inv22("r012" + s, "r013" + s)
    c.inv23("r011" + s, "r012" + s)
c.finish()
