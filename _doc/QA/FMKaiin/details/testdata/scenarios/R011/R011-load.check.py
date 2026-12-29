# R011-load の出力を確かめる。使い方: python R011-load.check.py <作業フォルダー>（部品は r011_check.py）
import csv
import os
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], "load")
c.all_pdfs()
for t in ("r011", "r012", "r013"):
    c.sum_months([t + "-l1111"], t + "-l1111")
for s in ("-l1111", "-l1011"):
    c.inv20(["r011" + s, "r012" + s, "r013" + s])
    c.inv22("r012" + s, "r013" + s)
    c.inv23("r011" + s, "r012" + s)
# 長い期間: 出力のビューの、明細の金額の和 ＝ DB の和
for t, col, a in (("r011", "F_costHiki", "2025/12"), ("r012", "F_costHiki", "2025/12"), ("r013", "F_costHiki", "2016/12")):
    rows = list(csv.DictReader(open(os.path.join(sys.argv[1], "out", t + "-l-long.tsv"), encoding="utf-8"), delimiter="\t"))
    want = sum(h["cost"] for h in c.hiki if a <= h["ym"] <= "2026/11")
    if t == "r011":
        got = [int(float(r[col])) for r in rows if r.get("F_RowType") == "3"]
    else:
        got = [int(float(r[col])) for r in rows if r.get("F_ID_Kaihi") == "-2"]
    c.check("%s-l-long（%s～2026/11）の総合計 ＝ DB の和" % (t, a), [want], got)
c.finish()
