# G-02e の出力（振込依頼書。xlsx）を確かめる。仕様は CC/調査/Excel出力.md の「会費振込依頼書」。
# 使い方: python G-02e.check.py <作業フォルダー>
#
# 期待値は、架空データ（#db demo）の 2026 年 12 月度。口座引落は会員 1～6（会員 7 は現金で対象外）。
#   日医 10,500 × 6 = 63,000、県医 8,650 × 6 = 51,900、市医 4,500 × 6 = 27,000（会費 2 つ × 3 人ずつ。13,500 × 2）、
#   内科医会 2,000 × 3（会員 1・4・6）= 6,000。合計 147,900（G-02e.txt の show-sql の値と一致する）
#   行は「4＋会費属性」: 日医 = 5、県医 = 6、市医 = 7、内科医会 = 11
#   手数料: 内科医会の振込先だけを 2304 以外にしたので、11 行目だけ 200。ほかは 0
#   送金指定日: 翌月 15 日。土日なら次の月曜。12 月分は画面の処理日（初期値 2027/01/15）
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsdump  # noqa: E402

work = sys.argv[1]
path = os.path.join(work, "out", "irai.xlsx")
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def serial(y, m, d):
    """Excel の日付のシリアル値"""
    return (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days


# G-01: Excel で開ける
try:
    book = xlsdump.load(path)
except Exception as e:
    print("NG Excel で開けません: " + str(e))
    sys.exit(1)
check("Excel で開ける", True, True)
check("シートの構成（4 シート）", ["振込依頼書", "送金通知", "人数変更通知", "送金通知送付先一覧"], book.names())

sh = book.sheet("振込依頼書")

# 見出し（4 行目）。H 列が前年 12 月、I～T 列が 1～12 月
check("H4 の見出し", "振込金額\n（2025年12月分）", sh.value("H4"))
for m in range(1, 13):
    col = xlsdump.col_name(8 + m)
    check(col + "4 の見出し", "振込金額\n（2026年" + str(m) + "月分）", sh.value(col + "4"))

# 送金指定日（3 行目）
dates = {"H": (2026, 1, 15)}
for m in range(1, 13):
    y, mm = (2026, m + 1) if m < 12 else (2027, 1)
    d = datetime.date(y, mm, 15)
    while d.weekday() >= 5:
        d += datetime.timedelta(days=1)
    dates[xlsdump.col_name(8 + m)] = (d.year, d.month, d.day)
for col, ymd in dates.items():
    check(col + "3 の送金指定日 " + "/".join(str(x) for x in ymd), serial(*ymd), sh.value(col + "3"))

# 金額（T 列 = 12 月分）。引落データがあるのは 12 月だけなので、40 行すべてに書かれる（無い属性は 0）
expected = {5: 63000, 6: 51900, 7: 27000, 11: 6000}
for row in range(5, 45):
    check("T%d の金額" % row, expected.get(row, 0), sh.value("T%d" % row))
check("T45 の合計", 147900, sh.value("T45"))

# 引落データの無い月（前年 12 月～11 月）は空欄
blank = [c + str(r) for c in ["H"] + [xlsdump.col_name(8 + m) for m in range(1, 12)] for r in range(5, 45) if sh.value(c + str(r)) not in (None, "")]
check("12 月分以外の金額は空欄", [], blank)

# 年合計（U 列）・手数料（V 列）・前月比（X 列）
check("U45 の年合計", 147900, sh.value("U45"))
for row in range(5, 45):
    check("V%d の手数料" % row, 200 if row == 11 else 0, sh.value("V%d" % row))
check("V45 の手数料の合計", 200, sh.value("V45"))
check("X5 の前月比は「12 月 − 11 月」の数式", "=T5-S5", sh.formula("X5"))
check("X45 の前月比", "=T45-S45", sh.formula("X45"))
check("X5 の前月比の値", 63000, sh.value("X5"))

# 行の無い属性の合計（Y4・Y5）は、0 なので出さない
check("Y5 は空（行の無い属性の引落なし）", None, sh.value("Y5"))

# 印刷範囲、非表示の列（A、C～G）
check("印刷範囲", "$A$1:$X$50", sh.print_area)
check("非表示の列（A、C～G）", [1, 3, 4, 5, 6, 7], sh.hidden_columns)

# 送金通知・人数変更通知のプルダウン
for name in ("送金通知", "人数変更通知"):
    v = book.sheet(name).validations
    check(name + " の K1 のプルダウン", [{"range": "K1", "type": 3, "formula1": "=送金通知送付先一覧!$B$2:$B$30"}], v)
    check(name + " の印刷範囲", "$A$2:$I$37", book.sheet(name).print_area)

# 送金通知: G2 に処理日、E22 は数式で「2026年12月分」
tsu = book.sheet("送金通知")
check("送金通知の G2 は処理日 2027/01/15", serial(2027, 1, 15), tsu.value("G2"))
check("送金通知の E22", "2026年12月分", tsu.value("E22"))

# 引落データ（口座引落）の合計（G-02e.txt の show-sql）と一致する
log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()
m = re.search(r"show-sql SELECT SUM\(Hiki_Cost\).*Hiki_Shiharai IN \(1, 2, 3\)\s+\[値: (-?\d+)", log)
check("T45 の合計 = 引落データの口座引落分（SQL）", int(m.group(1)) if m else None, sh.value("T45"))

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
