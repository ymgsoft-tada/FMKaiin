# E-15 の出力（開発用 DB のコピーで作った FB データ）を確かめる。
# 使い方: python E-15.check.py <作業フォルダー>
# 実データなので、表示するのは件数と金額だけ（氏名・口座番号は表示しない）。
import os
import re
import sys

work = sys.argv[1]
path = os.path.join(work, "out", "ZENGIN.TXT")
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label + " (" + str(actual) + ")")
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


if not os.path.exists(path):
    # 不整合があると、アプリはファイルを作らない。そのときは、ログの件数（driver.log の count-table）を見ること
    print("NG ファイルが作られていません（不整合で中断した可能性があります。driver.log の count-table の行を見てください）")
    sys.exit(1)

data = open(path, "rb").read()
try:
    data.decode("cp932")
    print("ok Shift_JIS として読める")
except UnicodeDecodeError:
    ng += 1
    print("NG Shift_JIS として読めない")

lines = [x for x in data.split(b"\r\n") if len(x) > 0]
check("LF だけの改行が無い", 0, data.count(b"\n") - data.count(b"\r\n"))
bad = [i + 1 for i, x in enumerate(lines) if len(x) != 120]
check("120 バイトでない行の数", 0, len(bad))

kinds = "".join(chr(x[0]) for x in lines)
check("データ区分の並び（1、2 の繰り返し、8、9）", True, re.fullmatch(r"12+89", kinds) is not None)

records = [x for x in lines if x[0:1] == b"2"]
total = sum(int(x[80:90]) for x in records)
trailer = [x for x in lines if x[0:1] == b"8"]
if len(trailer) == 1:
    check("トレーラーの合計件数 = データ レコードの数", len(records), int(trailer[0][1:7]))
    check("トレーラーの合計金額 = データ レコードの金額の合計", total, int(trailer[0][7:19]))

check("銀行番号が 0000 のデータ レコードの数", 0, len([x for x in records if x[1:5] == b"0000"]))
check("金額が 0 のデータ レコードの数", 0, len([x for x in records if int(x[80:90]) == 0]))
blank_bank = len([x for x in records if x[5:20].strip() == b""])
blank_shiten = len([x for x in records if x[23:38].strip() == b""])
print("   情報: 銀行名が空白のレコード " + str(blank_bank) + " 件、支店名が空白のレコード " + str(blank_shiten) + " 件（銀行コードマスタに無い銀行・支店）")
customers = [int(x[91:111]) for x in records]
check("顧客番号（会員コード）が昇順", True, customers == sorted(customers))

# 引落データの集計（driver.log の show-sql の値）と比べる
log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()
m_sum = re.search(r"show-sql SELECT SUM\(Hiki_Cost\).*Hiki_Shiharai IN \(1, 2, 3\)\s+\[値: (-?\d+)", log)
m_cnt = re.search(r"show-sql SELECT COUNT\(\*\) FROM \(SELECT DISTINCT ID_Kaiin, Hiki_Shiharai.*\[値: (\d+)", log)
if m_sum and m_cnt:
    print("   情報: 引落データ（口座引落）の合計 " + m_sum.group(1) + " 円・" + m_cnt.group(1) + " 件 / FB の合計 " + str(total) + " 円・" + str(len(records)) + " 件")
    print("   情報: 差 " + str(int(m_sum.group(1)) - total) + " 円・" + str(int(m_cnt.group(1)) - len(records)) + " 件（0 円以下で対象外にした分があれば、差が出る）")

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
