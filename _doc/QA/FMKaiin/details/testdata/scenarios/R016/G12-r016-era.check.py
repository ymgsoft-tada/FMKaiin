# G12-r016-era の出力を確かめる。使い方: python G12-r016-era.check.py <作業フォルダー>（PyMuPDF の入った Python）
# 置き場所: testdata/scenarios/R016 に入れる前提で、r015_lib.py は ../R015 から読む。別の場所で流すときは環境変数 R015_LIB に R015 のフォルダーを指す
import os
import sys

lib = os.environ.get("R015_LIB") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R015")
sys.path.insert(0, lib)
import r015_lib as g  # noqa: E402

ng = g.Ng()
want = {
    "1989": {"003301": ([None] * 2 + [5500] * 10, 55000), "003302": ([5500] * 12, 66000)},
    "2019": {"003301": ([5500] * 4 + [None] * 8, 22000), "003302": ([5500] * 5 + [None] * 7, 27500)},
}
for how, year in (("1989", "1989"), ("S64", "1989"), ("H1", "1989"), ("2019", "2019"), ("H31", "2019"), ("R1", "2019")):
    pages = g.read_choshu(os.path.join(sys.argv[1], "out", "e-%s.pdf" % how))
    seen = set()
    for p in pages:
        c = p.get("code")
        if c in want[year]:
            seen.add(c)
            ng.check("「%s」と打った %s: 見出し" % (how, c), "%s年分" % year, p.get("year"))
            got = [(r[1], r[2]) for r in p["rows"]]
            ng.check("「%s」と打った %s: 月の欄と行の合計" % (how, c), [want[year][c]], got)
            ng.check("「%s」と打った %s: 年間徴収金額" % (how, c), want[year][c][1], p.get("totaldisp"))
    ng.check("「%s」と打った: 出た会員" % how, sorted(want[year]), sorted(seen))
sys.exit(1 if ng.finish() else 0)
