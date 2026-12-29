# 2019 年分を「2019」「H31」「R1」で出した 12 個のファイルを、同じ期待値（g11lib が表から計算）に照らし、打ち方どうしでも比べる
import os, sys, glob
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chkxls, g11lib as g
ck = chkxls.run(sys.argv[1], "boundary", csv_check=False, quiet=True)
out = os.path.join(sys.argv[1], "out")
for kind in ("meisai", "yotei"):
    for cd in (3301, 3302):
        vals = {}
        for yt in ("2019", "H31", "R1"):
            b = g.xls_load(os.path.join(out, "%s-2019-%06d-%s.xlsx" % (kind, cd, yt)))
            vals[yt] = [(sh.name, sorted((a, c.get("v")) for a, c in sh.cells.items() if a not in ("M6",))) for sh in b.sheets]
        ck.check("%s %06d: 「H31」と「2019」の中身が同じ" % (kind, cd), vals["2019"], vals["H31"])
        ck.check("%s %06d: 「R1」と「2019」の中身が同じ" % (kind, cd), vals["2019"], vals["R1"])
sys.exit(ck.finish())
