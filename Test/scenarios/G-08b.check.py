# G-08b の出力（市民病院会費請求。開発用 DB のコピー。全会員を市民病院にした 県医・2026 年度Ⅰ期 と 市医・2026 年度Ⅲ期）を確かめる。
# 実データなので、表示するのは件数と金額だけ（会員名などは表示しない）。期待値は driver.log の show-sql の値。
# 使い方: python G-08b.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()

vals = g.sql_values(work)
rows_sql = [g.num(v) for (s, v) in vals if s.startswith("SELECT COUNT(*) FROM t_kaiin AS m")]
month_sql = [g.num(v) for (s, v) in vals if s.startswith("SELECT SUM(v) FROM")]
ck.info("組コード 11 のマスターの行数 %s、医療機関の数 %s" % (g.sql_find(vals, "FROM t_kumicd WHERE CD_KumiCode = 11"), g.sql_find(vals, "SELECT COUNT(*) FROM t_iryokikan")))
ck.check("SQL の件数（行数 2、月ごとの金額 8）", (2, 8), (len(rows_sql), len(month_sql)))

CASES = [
    ("b-keni.xlsx", "県医", "2026年度", ["4月", "5月", "6月", "7月"], "Ⅰ期計"),
    ("b-shii.xlsx", "市医", "2026年度", ["12月", "1月", "2月", "3月"], "Ⅲ期計"),
]

for c, (fname, sheet_name, nendo, heads, period_total) in enumerate(CASES):
    label = fname
    if len(rows_sql) < 2 or len(month_sql) < 8:
        ck.fail(label + ": driver.log に SQL の値がありません")
        continue
    n = rows_sql[c]
    months = month_sql[c * 4:c * 4 + 4]
    ck.info("%s: 行数 %d、月ごとの金額（SQL）%s" % (label, n, months))
    book = g.load(ck, os.path.join(work, "out", fname), label)
    if book is None:
        continue
    ck.check(label + ": シートは 1 つだけ", [sheet_name], book.names())
    sh = book.sheets[0]
    ck.check(label + ": A3 の年度", nendo, sh.value("A3"))
    for i, h in enumerate(heads):
        ck.check(label + ": %s4 の見出し" % "BCDE"[i], h, sh.value("%s4" % "BCDE"[i]))
    ck.check(label + ": F4 の見出し", period_total, sh.value("F4"))

    rt = 5 + n
    # 明細の行数: 5 行目から合計行の手前まで、会員名がある行の数
    names = len([r for r in range(5, rt) if not g.blank(sh.value("A%d" % r))])
    ck.check(label + ": 会員の行数（SQL の集計）", n, names)
    # 合計行は、会員の行のすぐ下。明細が合計行を上書きしていない（「合計」の行は 1 つだけ）
    ck.check(label + ": A%d は「合計」" % rt, "合計", sh.value("A%d" % rt))
    ck.check(label + ": 明細の中に「合計」が無い", 0, len([r for r in range(5, rt) if sh.value("A%d" % r) == "合計"]))
    # 各行の期計の数式（= SUM(B:E)）が、行の追加後も正しい行を指している
    bad = [r for r in range(5, rt) if sh.formula("F%d" % r) != "=SUM(B%d:E%d)" % (r, r)]
    ck.check(label + ": 期計の数式が合わない行の数", 0, len(bad))
    # 月ごとの金額（合計行）は、SQL の集計と一致する
    for j in range(4):
        col = "BCDE"[j]
        ck.check(label + ": %s%d の合計の数式" % (col, rt), "=SUM(%s5:%s%d)" % (col, col, rt - 1), sh.formula("%s%d" % (col, rt)))
        ck.check(label + ": %s%d の月の合計（SQL の集計）" % (col, rt), months[j], g.num(sh.value("%s%d" % (col, rt))))
    ck.check(label + ": F%d の合計の数式" % rt, "=SUM(F5:F%d)" % (rt - 1), sh.formula("F%d" % rt))
    ck.check(label + ": F%d の期計の合計（SQL の月の合計の和）" % rt, sum(months), g.num(sh.value("F%d" % rt)))
    # 明細の金額の合計 = 合計行（'-' は数えない）
    detail_sum = 0
    for r in range(5, rt):
        for col in "BCDE":
            v = sh.value("%s%d" % (col, r))
            if isinstance(v, (int, float)):
                detail_sum += v
    ck.check(label + ": 明細の金額の和 = 合計行の期計", sum(months), int(round(detail_sum)))
    # 印刷範囲は、合計行まで（県医のテンプレートは 1 行長かったのを 2026/12/07 に直した）
    end = g.print_end_row(sh.print_area)
    ck.check(label + ": 印刷範囲の最後の行が合計行（%d 行目）" % rt, rt, end)
    ck.info(label + ": 印刷範囲 " + str(sh.print_area))

sys.exit(ck.finish())
