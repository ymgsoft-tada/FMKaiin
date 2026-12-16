# G-02b の出力（市民病院会費請求。xlsx、県医と市医）を確かめる。期待値の根拠は G-02b.txt の先頭。
# 使い方: python G-02b.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc  # noqa: E402

work = sys.argv[1]
ck = gcommon_abc.Checker()

# 会員コード順に 会員 3・4・5・7。月は 4・5・6・7 月。None は '-'（在籍していない月）
CASES = {
    "keni": ("県医", "県医",
             [("藤沢　一郎", [9650, 8650, 8650, 8650]),
              ("湘南　美咲", [None, None, 8650, 8650]),
              ("江島　健", [8650, 8650, None, None]),
              ("鵠沼　誠", [8650, 8650, 8650, 8650])]),
    "shii": ("市医", "市医",
             [("藤沢　一郎", [5200, 4500, 4500, 4500]),
              ("湘南　美咲", [None, None, 4500, 4500]),
              ("江島　健", [4500, 4500, None, None]),
              ("鵠沼　誠", [4500, 4500, 4500, 4500])]),
}

for key, (sheet_name, label, rows) in CASES.items():
    book = gcommon_abc.load(ck, os.path.join(work, "out", key + ".xlsx"), label)
    if book is None:
        continue

    # 出力しない側のシートは消えている
    ck.check(label + ": シートは 1 つだけ", [sheet_name], book.names())
    sh = book.sheets[0]

    ck.check(label + ": A3 の年度", "2026年度", sh.value("A3"))
    for i, m in enumerate(["4月", "5月", "6月", "7月"]):
        ck.check(label + ": %s4 の見出し" % "BCDE"[i], m, sh.value("%s4" % "BCDE"[i]))
    ck.check(label + ": F4 の見出し", "Ⅰ期計", sh.value("F4"))

    n = len(rows)
    for i, (name, costs) in enumerate(rows):
        r = 5 + i
        ck.check(label + ": A%d の会員名" % r, name, sh.value("A%d" % r))
        for j, c in enumerate(costs):
            addr = "%s%d" % ("BCDE"[j], r)
            ck.check(label + ": %s の金額" % addr, "-" if c is None else c, sh.value(addr), show=False)
        total = sum(c for c in costs if c is not None)
        ck.check(label + ": F%d の期計 = SUM(B:E)" % r, "=SUM(B%d:E%d)" % (r, r), sh.formula("F%d" % r))
        ck.check(label + ": F%d の期計" % r, total, gcommon_abc.num(sh.value("F%d" % r)))

    # 合計行（明細の次の行）
    rt = 5 + n
    ck.check(label + ": A%d は「合計」（明細が合計行を上書きしていない）" % rt, "合計", sh.value("A%d" % rt))
    col_totals = []
    for j in range(4):
        col = "BCDE"[j]
        t = sum(c[1][j] for c in rows if c[1][j] is not None)
        col_totals.append(t)
        ck.check(label + ": %s%d の合計の数式" % (col, rt), "=SUM(%s5:%s%d)" % (col, col, rt - 1), sh.formula("%s%d" % (col, rt)))
        ck.check(label + ": %s%d の合計" % (col, rt), t, gcommon_abc.num(sh.value("%s%d" % (col, rt))))
    ck.check(label + ": F%d の合計の数式" % rt, "=SUM(F5:F%d)" % (rt - 1), sh.formula("F%d" % rt))
    ck.check(label + ": F%d の合計" % rt, sum(col_totals), gcommon_abc.num(sh.value("F%d" % rt)))

    # 印刷範囲は、合計行まで（県医のテンプレートは 1 行長かったのを 2026/12/07 に直した）
    end = gcommon_abc.print_end_row(sh.print_area)
    ck.check(label + ": 印刷範囲の最後の行が合計行（%d 行目）" % rt, rt, end)
    ck.info(label + ": 印刷範囲 " + str(sh.print_area))

sys.exit(ck.finish())
