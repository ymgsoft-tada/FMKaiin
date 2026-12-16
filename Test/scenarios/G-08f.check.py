# G-08f の出力（開発用 DB のコピーで作った会費納付書。日医・県医・市医の 3 ファイル）を確かめる。
# 使い方: python G-08f.check.py <作業フォルダー>
# 実データなので、表示するのは件数・行番号・金額だけ（会員区分の名称・調整金の内訳の氏名などの文字列は表示しない）。
# 期待値は決め打ちにしない。driver.log の show-sql の値（対象の月の医会ごとの引落金額）と、ファイルの集計を比べる。
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsdump  # noqa: E402

work = sys.argv[1]
ng = 0
SP = "　"
DETAIL_ROWS = 40  # テンプレートが用意した明細の行数（6～45 行目）。合計は 47 行目


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label + " (" + str(actual) + ")")
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def serial(y, m, d):
    return (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days


def num(v):
    return v if isinstance(v, (int, float)) and not isinstance(v, bool) else None


log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()
m_cnt = re.search(r"show-sql SELECT COUNT\(\*\) FROM t_hikiotoshi WHERE Hiki_DateYM = #(\d+)/(\d+)/01#\s+\[値: (\d+)", log)
if not m_cnt:
    print("NG driver.log から show-sql の値を読めません")
    sys.exit(1)
year, month, rows_in_db = int(m_cnt.group(1)), int(m_cnt.group(2)), int(m_cnt.group(3))
print("   情報: 対象の月 %d/%d、引落データ %d 件" % (year, month, rows_in_db))


def sql_sum(zokusei):
    m = re.search(r"show-sql SELECT SUM\(h\.Hiki_Cost\).*k\.Kaihi_Zokusei = %d\s+\[値: (-?\d+)" % zokusei, log)
    return int(m.group(1)) if m else None


ny, nm = (year + 1, 1) if month == 12 else (year, month + 1)
d = datetime.date(ny, nm, 15)
while d.weekday() >= 5:
    d += datetime.timedelta(days=1)
shoribi = serial(d.year, d.month, d.day)


def check_file(tag, fname, zokusei):
    global ng
    print("-- " + tag)
    try:
        book = xlsdump.load(os.path.join(work, "out", fname))
    except Exception as e:
        ng += 1
        print("NG Excel で開けません: " + str(e))
        return
    check(tag + " Excel で開ける", True, True)
    check(tag + " シートの構成（1 シート）", 1, len(book.sheets))
    sh = book.sheets[0]
    check(tag + " シート名", "%d年%d月" % (year, month), sh.name)
    check(tag + " A3 の月分", SP + "%d年%d月分" % (year, month), sh.value("A3"))
    check(tag + " E4 の処理日（翌月 15 日。土日は月曜）", shoribi, sh.value("E4"))

    # 合計の行（A 列が「合計」）: 明細が N ≦ 40 なら 47 行目、N > 40 なら 47 + (N - 40) 行目
    totals = [int(a[1:]) for a, c in sh.cells.items()
              if re.fullmatch(r"A\d+", a) and isinstance(c.get("v"), str) and c["v"].replace(SP, "").replace(" ", "") == "合計"]
    check(tag + " A 列の「合計」は 1 つだけ（明細が合計を上書きしていない）", 1, len(totals))
    if len(totals) != 1:
        return
    t = totals[0]
    hidden = set(sh.hidden_rows)

    # 明細の行: 6～t-1 行目のうち、A 列に文字がある行（会員区分の行と調整金の行）
    detail = [r for r in range(6, t) if (sh.value("A%d" % r) or "") != ""]
    n = len(detail)
    print("   情報: 明細 %d 行、合計の行 %d" % (n, t))
    check(tag + " 合計の行 = 47 + 超えた分", 47 + max(0, n - DETAIL_ROWS), t)
    check(tag + " 明細は 6 行目から切れ目なく並ぶ", list(range(6, 6 + n)), detail)
    check(tag + " 明細の行は表示", [], [r for r in detail if r in hidden])
    if n < DETAIL_ROWS:
        check(tag + " 使わない明細行（%d～45）は非表示" % (6 + n), [], [r for r in range(6 + n, 46) if r not in hidden])

    amounts = [sh.value("D%d" % r) for r in detail]
    counts = [sh.value("C%d" % r) for r in detail]
    check(tag + " 金額がすべて数値", True, all(num(x) is not None for x in amounts))
    check(tag + " 会員数がすべて 0 以上の数値", True, all(num(x) is not None and x >= 0 for x in counts))

    check(tag + " D 列の合計の数式（明細の範囲全体）", "=SUM(D6:D%d)" % (t - 1), sh.formula("D%d" % t))
    check(tag + " 4 行目 C の金額は合計の参照", "=D%d" % t, sh.formula("C4"))
    check(tag + " D 列の合計 = 明細の合計", sum(amounts), sh.value("D%d" % t))
    check(tag + " C4 の金額 = D 列の合計", sh.value("D%d" % t), sh.value("C4"))
    check(tag + " D 列の合計 = 引落データの医会分（SQL）", sql_sum(zokusei), sh.value("D%d" % t))
    total_count = sh.value("C%d" % t)
    # 会員数の合計は会員区分の行だけ（調整金の人数は含めない）なので、明細の会員数の合計以下
    check(tag + " 会員数の合計 ≦ 明細の会員数の合計", True, num(total_count) is not None and total_count <= sum(counts))
    print("   情報: 会員数の合計 %s、明細の会員数の合計 %s、印刷範囲 %s" % (total_count, sum(counts), sh.print_area))


check_file("日医", "nichii.xlsx", 1)
check_file("県医", "keni.xlsx", 2)
check_file("市医", "shii.xlsx", 3)

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
