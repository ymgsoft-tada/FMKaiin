# R030-fee の出力を照らす。引数は作業フォルダー
# 引落の無い会費（日医の調整金。ID_Kaihi 548）の銀行だけを変えて、2026/11 分を出す。
# 振込依頼書と総合振込の手数料の数え方をそろえるかは決まっていない（QA-150。要確認）。そこで、今の動きを期待値にする:
#   振込依頼書の日医の行（V5）に 200 円が付き、総合振込の日医の行には付かない
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "R029"))
from xlsx_read import rd
import furi
out = os.path.join(sys.argv[1], "out")
bad = 0
def ck(label, exp, act):
    global bad
    if exp == act:
        print("ok", label, act)
    else:
        bad += 1
        print("NG", label, "期待", exp, "/ 実際", act)
num = lambda x: None if x in (None, "") else float(x)
c = rd(os.path.join(out, "irai-202611.xlsx"))[0]["振込依頼書"][0]
ck("振込依頼書の日医の行の手数料（今の動き。QA-150）", 200.0, num(c.get("V5", (None,))[0]))
sh, R = furi.rows(os.path.join(out, "furi-202611.xlsx"))
ck("総合振込の日医の行の手数料の和（今の動き。QA-150）", 0, sum(int(r["J"] or 0) for r in R if int(r["A"]) == 1))
sys.exit(1 if bad else 0)
