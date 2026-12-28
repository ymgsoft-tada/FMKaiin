# G-06f の出力（会費納付書・市医の 2027 年 1 月分）を確かめる。
# 使い方: python G-06f.check.py <作業フォルダー>
#
# 期待値は G-02f の市医と同じ（1 月度も会費・会員は同じ）。前月（2026 年 12 月）の引落データがあるので、前月比（G 列）は 0。
#   6 行目「　A」 4,500 × 3 人 = 13,500、7 行目「　B」 4,500 × 4 人 = 18,000。合計 31,500、会員数 7
#   処理日: 1 月分の初期値は 2027/02/15（月曜）
#   out フォルダーの Excel のファイル（.xls・.xlsx）は shii-jan.xlsx だけ（12 月分は保存を取り消したので、できていない）
import datetime
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

# out の中身は、xlsdump が JSON を作る前に調べる
out = os.path.join(sys.argv[1], "out")
files = sorted(x for x in os.listdir(out) if x.lower().endswith((".xls", ".xlsx"))) if os.path.isdir(out) else []

import xlsdump  # noqa: E402

path = os.path.join(out, "shii-jan.xlsx")
ng = 0
SP = "　"


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def serial(y, m, d):
    return (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days


check("out の Excel ファイルは 1 月分の 1 つだけ（取り消した 12 月分と、0 件の 11 月分は作られていない）", ["shii-jan.xlsx"], files)

try:
    book = xlsdump.load(path)
except Exception as e:
    print("NG Excel で開けません: " + str(e))
    sys.exit(1)
check("Excel で開ける", True, True)
check("シートの構成（月分の 1 シートだけ）", ["2027年1月"], book.names())
sh = book.sheet("2027年1月")

check("A1 の表題（市医のシートが残っている）", "藤沢市医師会会費納付書", (sh.value("A1") or "").replace(SP, ""))
check("A3 の月分", SP + "2027年1月分", sh.value("A3"))
check("E4 の処理日 2027/02/15", serial(2027, 2, 15), sh.value("E4"))

for r, (name, count, amount) in {6: ("A", 3, 13500), 7: ("B", 4, 18000)}.items():
    check("A%d 会員区分" % r, SP + name, sh.value("A%d" % r))
    check("B%d 会費" % r, 4500, sh.value("B%d" % r))
    check("C%d 会員数" % r, count, sh.value("C%d" % r))
    check("D%d 金額" % r, amount, sh.value("D%d" % r))
    check("G%d 前月比（前年 12 月との差）" % r, 0, sh.value("G%d" % r))
check("A8 は空（行は 2 つだけ）", None, sh.value("A8"))

check("D47 の合計", 31500, sh.value("D47"))
check("C47 の会員数の合計", 7, sh.value("C47"))
check("C4 の金額", 31500, sh.value("C4"))
check("印刷範囲", "$A$1:$E$63", sh.print_area)
hidden = set(sh.hidden_rows)
check("使わない明細行（8～45）は非表示", [], [r for r in range(8, 46) if r not in hidden])

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
