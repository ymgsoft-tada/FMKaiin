# G-06b の出力（市民病院会費請求。2026 年度Ⅲ期、2027 年度Ⅰ期、2026 年度Ⅱ期。県医）を確かめる。期待値の根拠は G-06b.txt の先頭。
# 使い方: python G-06b.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()

K3, K4, K5 = "藤沢　一郎", "湘南　美咲", "江島　健"

# (ファイル, 年度の表示, 見出しの月 4 つ, 期計の見出し, [(会員名, [4 か月の金額。None = '-'])])
CASES = [
    ("p3-2026.xlsx", "2026年度", ["12月", "1月", "2月", "3月"], "Ⅲ期計",
     [(K3, [8650, 8650, 8650, 8650]), (K5, [8650, None, None, None])]),
    ("p1-2027.xlsx", "2027年度", ["4月", "5月", "6月", "7月"], "Ⅰ期計",
     [(K4, [8650, 8650, 8650, 8650])]),
    ("p2-2026.xlsx", "2026年度", ["8月", "9月", "10月", "11月"], "Ⅱ期計",
     [(K3, [8650, 8650, 8650, 8650]), (K5, [8650, 8650, 8650, 8650])]),
]

for fname, nendo, heads, period_total, rows in CASES:
    label = fname
    book = g.load(ck, os.path.join(work, "out", fname), label)
    if book is None:
        continue
    ck.check(label + ": シートは「県医」だけ", ["県医"], book.names())
    sh = book.sheets[0]
    ck.check(label + ": A3 の年度", nendo, sh.value("A3"))
    for i, h in enumerate(heads):
        ck.check(label + ": %s4 の見出し" % "BCDE"[i], h, sh.value("%s4" % "BCDE"[i]))
    ck.check(label + ": F4 の見出し", period_total, sh.value("F4"))

    n = len(rows)
    ck.check(label + ": 会員の行数", n, len([r for r in range(5, 5 + n + 3) if sh.value("A%d" % r) not in (None, "", "合計")]))
    for i, (name, costs) in enumerate(rows):
        r = 5 + i
        ck.check(label + ": A%d の会員名" % r, name, sh.value("A%d" % r))
        for j, c in enumerate(costs):
            addr = "%s%d" % ("BCDE"[j], r)
            ck.check(label + ": %s の金額" % addr, "-" if c is None else c, sh.value(addr), show=False)
        ck.check(label + ": F%d の期計" % r, sum(c for c in costs if c is not None), g.num(sh.value("F%d" % r)))
    rt = 5 + n
    ck.check(label + ": A%d は「合計」" % rt, "合計", sh.value("A%d" % rt))
    total = 0
    for j in range(4):
        t = sum(c[1][j] for c in rows if c[1][j] is not None)
        total += t
        ck.check(label + ": %s%d の合計" % ("BCDE"[j], rt), t, g.num(sh.value("%s%d" % ("BCDE"[j], rt))), show=False)
    ck.check(label + ": F%d の合計" % rt, total, g.num(sh.value("F%d" % rt)))

sys.exit(ck.finish())
