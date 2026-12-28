# G-08c の出力（年間会費徴収書類。開発用 DB のコピー。会員 A・B の予定通知書と徴収明細書）を確かめる。
# 実データなので、表示するのは件数と金額だけ（氏名・住所などは表示しない）。期待値は driver.log の show-sql の値。
# 使い方: python G-08c.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()

vals = g.sql_values(work)
kcount = [g.num(v) for (s, v) in vals if s.startswith("SELECT COUNT(*) FROM t_kaiin_kaihi AS k")]
chosei_only = [g.num(v) for (s, v) in vals if s.startswith("SELECT COUNT(*) FROM (SELECT DISTINCT ID_Kaihi FROM t_kaiin_chosei")]
months = [g.num(v) for (s, v) in vals if s.startswith("SELECT SUM(v) FROM")]
mcount = [g.num(v) for (s, v) in vals if s.startswith("SELECT COUNT(*) FROM (SELECT DISTINCT ID_Kaihi FROM t_hikiotoshi")]
msum = [g.num(v) for (s, v) in vals if s.startswith("SELECT SUM(Hiki_Cost) FROM t_hikiotoshi")]
ck.check("SQL の件数（会費の数 2、調整額の行 2、月 24、引落の種類 8、引落の金額 8）", (2, 2, 24, 8, 8),
         (len(kcount), len(chosei_only), len(months), len(mcount), len(msum)))
if (len(kcount), len(chosei_only), len(months), len(mcount), len(msum)) != (2, 2, 24, 8, 8):
    sys.exit(1)

ACCOUNTS = [(1, "1"), (2, "2"), (3, "3"), (9, "現金")]


def formula_rows(sh, first, last, col="N"):
    """col 列に =SUM( の数式がある行（明細の行）"""
    return [r for r in range(first, last + 1) if str(sh.formula("%s%d" % (col, r)) or "").startswith("=SUM(")]


for m, tag in enumerate(["A", "B"]):
    # ---- 予定通知書 ----
    label = "会員 %s 予定通知書" % tag
    n = kcount[m] + chosei_only[m]
    mt = months[m * 12:(m + 1) * 12]
    extra = max(0, n - g.DETAIL_COUNT)
    ck.info("%s: 行数 %d（会費 %d + 調整額だけの会費 %d）、追加する行 %d、年間 %d" % (label, n, kcount[m], chosei_only[m], extra, sum(mt)))
    book = g.load(ck, os.path.join(work, "out", "c-yotei-%s.xlsx" % tag), label)
    if book is not None:
        ck.check(label + ": シートは 1 つ", 1, len(book.sheets))
        sh = book.sheets[0]
        lay = g.YOTEI
        rt = g.total_row(lay, n)
        ck.check(label + ": 合計行（%d 行目）に「【合計】」" % rt, "【合計】", sh.value("A%d" % rt))
        rows = formula_rows(sh, lay.first, rt - 1)
        ck.check(label + ": 明細の行数（SQL の集計）", n, len(rows))
        # 明細が合計行・年間金額・銀行情報の行を上書きしていない: 合計行の数式が、行の追加後の範囲を指す
        ck.check(label + ": N%d の合計の数式" % rt, "=SUM(N%d:N%d)" % (lay.first, rt - 1), sh.formula("N%d" % rt))
        for i in range(12):
            c = g.MONTH_COLS[i]
            ck.check(label + ": %s%d の月の合計（SQL の集計）" % (c, rt), mt[i], g.num(sh.value("%s%d" % (c, rt))), show=False)
        ck.check(label + ": N%d の年間の合計（SQL の集計）" % rt, sum(mt), g.num(sh.value("N%d" % rt)))
        ya = "M%d" % (lay.nenkan_row + extra)
        ck.check(label + ": %s の年間徴収予定金額" % ya, sum(mt), g.num(sh.value(ya)))
        ck.check(label + ": 印刷範囲（行の追加 %d 行）" % extra, "$A$1:$O$%d" % (48 + extra), sh.print_area)
        # 明細の金額の和 = 合計行
        s = 0
        for r in rows:
            for c in g.MONTH_COLS:
                v = sh.value("%s%d" % (c, r))
                if isinstance(v, (int, float)):
                    s += v
        ck.check(label + ": 明細の金額の和 = 年間の合計", sum(mt), int(round(s)))

    # ---- 徴収明細書 ----
    label = "会員 %s 徴収明細書" % tag
    cnts = mcount[m * 4:(m + 1) * 4]
    sums = msum[m * 4:(m + 1) * 4]
    expected = [(acc, suffix, cnts[i], sums[i]) for i, (acc, suffix) in enumerate(ACCOUNTS) if cnts[i] > 0]
    ck.info("%s: 口座ごとの会費の種類 %s、金額 %s" % (label, cnts, sums))
    book = g.load(ck, os.path.join(work, "out", "c-meisai-%s.xlsx" % tag), label)
    if book is None:
        continue
    suffixes = [name.split("_")[-1] for name in book.names()]
    ck.check(label + ": シートの口座（口座①→②→③→現金の順）", [e[1] for e in expected], suffixes)
    if suffixes != [e[1] for e in expected]:
        continue
    for sh, (acc, suffix, cnt, total) in zip(book.sheets, expected):
        lab = "%s %s" % (label, suffix)
        lay = g.MEISAI
        extra = max(0, cnt - g.DETAIL_COUNT)
        rt = g.total_row(lay, cnt)
        ck.info("%s: 行数 %d、追加する行 %d、合計 %d" % (lab, cnt, extra, total))
        ck.check(lab + ": 合計行（%d 行目）に「【合計】」" % rt, "【合計】", sh.value("A%d" % rt))
        rows = formula_rows(sh, lay.first, rt - 1)
        ck.check(lab + ": 明細の行数（SQL の集計）", cnt, len(rows))
        ck.check(lab + ": N%d の合計の数式" % rt, "=SUM(N%d:N%d)" % (lay.first, rt - 1), sh.formula("N%d" % rt))
        ck.check(lab + ": N%d の合計（SQL の集計）" % rt, total, g.num(sh.value("N%d" % rt)))
        ya = "L%d" % (lay.nenkan_row + extra)
        ck.check(lab + ": %s の年間金額" % ya, total, g.num(sh.value(ya)))
        ck.check(lab + ": 印刷範囲（行の追加 %d 行）" % extra, "$A$1:$N$%d" % (52 + extra), sh.print_area)
        s = 0
        for r in rows:
            for c in g.MONTH_COLS:
                v = sh.value("%s%d" % (c, r))
                if isinstance(v, (int, float)):
                    s += v
        ck.check(lab + ": 明細の金額の和 = 合計", total, int(round(s)))

sys.exit(ck.finish())
