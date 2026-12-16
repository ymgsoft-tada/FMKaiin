# G-06d の出力（総合振込の 2027 年 1 月分）を確かめる。
# 使い方: python G-06d.check.py <作業フォルダー>
#
# 期待値は G-02d と同じ集計（1 月度も会費は同じ金額）。ただし、銀行コードは変えないので手数料はすべて 0。
#   4 行目 日医 63,000、5 行目 内科医会 6,000、6 行目 県医 51,900、7 行目 市医 27,000。合計 147,900、手数料 0
#   処理日: 1 月分の初期値は翌月 15 日の 2027/02/15（月曜）
#   out フォルダーの Excel のファイル（.xls・.xlsx）は furikomi-jan.xlsx だけ（12 月分は保存を取り消したので、できていない）
import datetime
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

# out の中身は、xlsdump が JSON を作る前に調べる
out = os.path.join(sys.argv[1], "out")
files = sorted(x for x in os.listdir(out) if x.lower().endswith((".xls", ".xlsx"))) if os.path.isdir(out) else []

import xlsdump  # noqa: E402

work = sys.argv[1]
path = os.path.join(out, "furikomi-jan.xlsx")
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def serial(y, m, d):
    return (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days


check("out の Excel ファイルは 1 月分の 1 つだけ（取り消した 12 月分と、0 件の 11 月分は作られていない）", ["furikomi-jan.xlsx"], files)

try:
    book = xlsdump.load(path)
except Exception as e:
    print("NG Excel で開けません: " + str(e))
    sys.exit(1)
check("Excel で開ける", True, True)
sh = book.sheet("総振（組合）")

check("I1 の処理日 2027/02/15", serial(2027, 2, 15), sh.value("I1"))
for r, (zokusei, cost) in {4: (1, 63000), 5: (7, 6000), 6: (2, 51900), 7: (3, 27000)}.items():
    check("A%d 会費属性" % r, zokusei, sh.value("A%d" % r))
    check("B%d 連番" % r, r - 3, sh.value("B%d" % r))
    check("I%d 振込額" % r, cost, sh.value("I%d" % r))
    check("J%d 手数料（銀行コードは 2304 のまま）" % r, 0, sh.value("J%d" % r))
check("A8 以降は空（行は 4 つだけ）", None, sh.value("A8"))
check("I65 の合計", 147900, sh.value("I65"))
check("J65 の手数料の合計", 0, sh.value("J65"))
check("I65 の数式", "=SUM(I4:I64)", sh.formula("I65"))
check("印刷範囲", "$B$1:$J$72", sh.print_area)

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
