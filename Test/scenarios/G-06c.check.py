# G-06c の出力（年間会費徴収書類。年の境界）を確かめる。期待値の根拠は G-06c.txt の先頭。
# 使い方: python G-06c.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()


def month_list(first_month_value, month, base=0):
    v = [base] * 12
    v[month - 1] = first_month_value
    return v


def meisai(fname, month, year):
    label = "明細書 %d 年" % year
    book = g.load(ck, os.path.join(work, "out", fname), label)
    if book is None:
        return
    ck.check(label + ": シートの構成", ["010001_1"], book.names())
    sh = book.sheets[0]
    lay = g.MEISAI
    ck.check(label + ": A13 の対象年", "明細書作成対象期間　　　　%d年分" % year, sh.value("A13"))
    rows = g.read_details(sh, lay)
    exp = {
        "日医A①": (month_list(10500, month), 10500, False),
        "県医A①A": (month_list(8650, month), 8650, False),
        "市医A": (month_list(4500, month), 4500, False),
        "内科医会": (month_list(2000, month), 2000, False),
    }
    g.check_nenkan_rows(ck, label, rows, exp)
    g.check_nenkan_total_row(ck, label, sh, lay, len(rows), month_list(25650, month), 25650)


meisai("meisai-2026.xlsx", 1, 2026)
meisai("meisai-2025.xlsx", 12, 2025)

# e. 会員 3・2027 年。入会月の 1 月から 12 か月とも期間中
label = "予定通知書 会員 3・2027 年"
book = g.load(ck, os.path.join(work, "out", "yotei-m3-2027.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010003"], book.names())
    sh = book.sheets[0]
    lay = g.YOTEI
    ck.check(label + ": A10 の対象年", "2027年分", sh.value("A10"))
    rows = g.read_details(sh, lay)
    g.check_nenkan_rows(ck, label, rows, {
        "日医A①": ([10500] * 12, 126000, 1),
        "県医A①A": ([8650] * 12, 103800, 1),
        "市医A": ([4500] * 12, 54000, 1),
    })
    g.check_nenkan_total_row(ck, label, sh, lay, len(rows), [23650] * 12, 283800)
    ck.check(label + ": B12（1 月、入会月）に金額がある", True, not g.blank(sh.value("B12")))

# f. 会員 8・2025 年。退会日 3/31 → 1～3 月だけ期間中
label = "予定通知書 会員 8・2025 年"
book = g.load(ck, os.path.join(work, "out", "yotei-m8-2025.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010008"], book.names())
    sh = book.sheets[0]
    lay = g.YOTEI
    ck.check(label + ": A10 の対象年", "2025年分", sh.value("A10"))
    rows = g.read_details(sh, lay)
    # 会員 8 の会費は現金。2026/12/23 から、現金の行の扱銀行は 9（以前は空）
    three = [0, 0, 0] + [None] * 9
    g.check_nenkan_rows(ck, label, rows, {
        "日医未入会": (three, 0, 9),
        "県医未入会": (three, 0, 9),
        "市医A": ([4500] * 3 + [None] * 9, 13500, 9),
    })
    g.check_nenkan_total_row(ck, label, sh, lay, len(rows), [4500] * 3 + [None] * 9, 13500)

sys.exit(ck.finish())
