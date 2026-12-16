# G-08d の出力（開発用 DB のコピーで作った総合振込）を確かめる。
# 使い方: python G-08d.check.py <作業フォルダー>
# 実データなので、表示するのは件数・行番号・金額だけ（氏名・口座番号・銀行名などの文字列は表示しない）。
# 期待値は決め打ちにしない。driver.log の show-sql の値（対象の月の引落データの集計）と、ファイルの集計を比べる。
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsdump  # noqa: E402

work = sys.argv[1]
path = os.path.join(work, "out", "furikomi.xlsx")
ng = 0
ISHISHIN = "医師信用組合"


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
m_sum = re.search(r"show-sql SELECT SUM\(Hiki_Cost\).*Hiki_Shiharai IN \(1, 2, 3\)\s+\[値: (-?\d+)", log)
if not (m_cnt and m_sum):
    print("NG driver.log から show-sql の値を読めません")
    sys.exit(1)
year, month, rows_in_db = int(m_cnt.group(1)), int(m_cnt.group(2)), int(m_cnt.group(3))
sql_total = int(m_sum.group(1))
print("   情報: 対象の月 %d/%d、引落データ %d 件、口座引落の合計 %d 円" % (year, month, rows_in_db, sql_total))

try:
    book = xlsdump.load(path)
except Exception as e:
    print("NG Excel で開けません: " + str(e))
    sys.exit(1)
check("Excel で開ける", True, True)
check("シートの構成（1 シート）", 1, len(book.sheets))
sh = book.sheet("総振（組合）")

# 処理日（I1）: 月分の翌月 15 日。土日なら次の月曜
ny, nm = (year + 1, 1) if month == 12 else (year, month + 1)
d = datetime.date(ny, nm, 15)
while d.weekday() >= 5:
    d += datetime.timedelta(days=1)
check("I1 の処理日（翌月 15 日。土日は月曜）", serial(d.year, d.month, d.day), sh.value("I1"))

# 明細の行数 N: B 列が 4 行目から 1, 2, 3, ... と続く
n = 0
while num(sh.value("B%d" % (4 + n))) == n + 1:
    n += 1
print("   情報: 明細 %d 行（テンプレートが用意した行は 60）" % n)
check("明細が 1 行以上ある", True, n >= 1)

# 合計の行: N ≦ 60 なら 65 行目、N > 60 なら N + 5 行目
total_row = max(65, n + 5)
check("合計の行", total_row, total_row if sh.value("H%d" % total_row) == "合計" else None)
marks = [a for a, c in sh.cells.items() if re.fullmatch(r"H\d+", a) and c.get("v") == "合計"]
check("H 列の「合計」は 1 つだけ（明細が合計を上書きしていない）", ["H%d" % total_row], marks)

# 明細の中身（金額・手数料）
costs = [sh.value("I%d" % r) for r in range(4, 4 + n)]
fees = [sh.value("J%d" % r) for r in range(4, 4 + n)]
check("振込額がすべて数値で 0 でない", True, all(num(x) is not None and x != 0 for x in costs))
check("手数料が 0 か 200 だけ", True, all(x in (0, 200) for x in fees))
istk = [(sh.text("C%d" % r) or "") for r in range(4, 4 + n)]
bad = [4 + i for i in range(n) if ISHISHIN in istk[i] and fees[i] != 0]
check("医師信用組合の行で手数料が 0 でない行（行番号）", [], bad)
print("   情報: 手数料 200 の行 %d 件、0 の行 %d 件" % (fees.count(200), fees.count(0)))

# 口座未設定の行（口座番号が空）は末尾にまとまっている
nokoza = [sh.value("F%d" % r) in (None, "") for r in range(4, 4 + n)]
first = nokoza.index(True) if True in nokoza else n
check("口座未設定の行は末尾にまとまっている", True, all(nokoza[first:]))
print("   情報: 口座未設定の行 %d 件" % nokoza.count(True))

# 合計
last = total_row - 1
check("I 列の合計の数式（明細の範囲全体）", "=SUM(I4:I%d)" % last, sh.formula("I%d" % total_row))
check("J 列の合計の数式", "=SUM(J4:J%d)" % last, sh.formula("J%d" % total_row))
check("I 列の合計 = 明細の合計", sum(costs), sh.value("I%d" % total_row))
check("J 列の合計 = 手数料の合計", sum(fees), sh.value("J%d" % total_row))
check("I 列の合計 = 引落データの口座引落分（SQL）", sql_total, sh.value("I%d" % total_row))

# 明細の無い行は非表示（N < 60 のとき、N + 4 行目～64 行目）
hidden = set(sh.hidden_rows)
if n < 60:
    check("使わない明細行（%d～64）は非表示" % (n + 4), [], [r for r in range(n + 4, 65) if r not in hidden])
check("明細の行は表示", [], [r for r in range(4, 4 + n) if r in hidden])
check("合計の行は表示", False, total_row in hidden)
print("   情報: 印刷範囲 " + str(sh.print_area) + "（行を足したとき、印刷範囲が伸びるかは目で確かめる）")

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
