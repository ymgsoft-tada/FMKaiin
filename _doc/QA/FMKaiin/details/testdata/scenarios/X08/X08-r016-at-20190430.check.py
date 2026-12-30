# X08-r016-at-* の出力を確かめる（R016-2019.check.py と同じ期待値。打たずに出した e-2019-open.pdf だけを見る）。使い方: python X08-r016-at.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R015"))
import r015_lib as g  # noqa: E402

ng = g.Ng()
want = {"003301": ([None] * 3 + [5500] * 9, 49500), "003302": ([None] * 4 + [5500] * 8, 44000)}
seen = set()
for p in g.read_choshu(os.path.join(sys.argv[1], "out", "e-2019-open.pdf")):
    if p.get("code") in want:
        seen.add(p["code"])
        ng.check("打たずに出した %s: 見出し" % p["code"], "2019年分", p.get("year"))
        ng.check("打たずに出した %s: 月の欄と行の合計（入会月より前は空）" % p["code"], [want[p["code"]]], [(r[1], r[2]) for r in p["rows"]])
        ng.check("打たずに出した %s: 年間徴収金額" % p["code"], want[p["code"]][1], p.get("totaldisp"))
ng.check("2 人とも出た", sorted(want), sorted(seen))
sys.exit(1 if ng.finish() else 0)
