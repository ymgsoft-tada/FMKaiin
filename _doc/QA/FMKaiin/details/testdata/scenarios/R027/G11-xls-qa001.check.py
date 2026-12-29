# 2027 年分の徴収明細書のシートの合計を、期待値 hikiotoshi_kaiin.csv の 2027/01（1 回分）と比べる
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import g11lib as g
ck = g.Ck()
exp = {int(r["会員コード"]): r for r in g.expected_csv("demo", "hikiotoshi_kaiin.csv") if r["月度"] == "2027/01"}
for cd in (10001, 10002):
    b = g.xls_load(os.path.join(sys.argv[1], "out", "meisai-2027-%06d.xlsx" % cd))
    for sh in b.sheets:
        s = sh.name.split("_")[1]
        col = {"1": "口座①", "2": "口座②", "3": "口座③", "現金": "現金"}[s]
        r = 16
        while sh.value("A%d" % r) != "【合計】":
            r += 1
        jan = g.cellnum(sh.value("B%d" % r))
        tot = g.cellnum(sh.value("N%d" % r))
        ck.check("%06d %s の 1 月 = 期待値の 2027/01" % (cd, sh.name), g.num(exp[cd][col]), jan)
        ck.check("%06d %s の年間 = 期待値の 2027/01（1 回分）" % (cd, sh.name), g.num(exp[cd][col]), tot)
sys.exit(ck.finish())
