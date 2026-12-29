# R016-2019 の出力を確かめる。使い方: python R016-2019.check.py <作業フォルダー>（PyMuPDF の入った Python）
# 正しくは、どの打ち方でも、003301（2019/04/30 入会）は 1〜3 月、003302（2019/05/01 入会）は 1〜4 月が空欄（product-model の ⑦）
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R015"))
import r015_lib as g  # noqa: E402

ng = g.Ng()
want = {"003301": ([None] * 3 + [5500] * 9, 49500), "003302": ([None] * 4 + [5500] * 8, 44000)}
for how in ("seireki", "H31", "R1"):
    pages = g.read_choshu(os.path.join(sys.argv[1], "out", "e-2019-%s.pdf" % how))
    for p in pages:
        if p.get("code") in want:
            ng.check("「%s」と打った %s: 見出し" % (how, p["code"]), "2019年分", p.get("year"))
            got = [(r[1], r[2]) for r in p["rows"]]
            ng.check("「%s」と打った %s: 月の欄と行の合計（入会月より前は空）" % (how, p["code"]), [want[p["code"]]], got)
            ng.check("「%s」と打った %s: 年間徴収金額" % (how, p["code"]), want[p["code"]][1], p.get("totaldisp"))
sys.exit(1 if ng.finish() else 0)
