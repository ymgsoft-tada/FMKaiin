# G-02d の出力（医師信用組合振込データ一覧＝総合振込。xlsx）を確かめる。仕様は CC/調査/Excel出力.md の「総合振込」。
# 使い方: python G-02d.check.py <作業フォルダー>
#
# 期待値の根拠は G-02d.txt の先頭のコメント。
#   4 行目 日医   63,000 手数料 0    5 行目 内科医会 6,000 手数料 200（銀行コードを 9 に変えた）
#   6 行目 県医   51,900 手数料 0    7 行目 市医    27,000 手数料 0       合計 147,900 / 手数料 200
#   明細は 4～63 行目（60 行）。使わない行（8～63）と、テンプレートの元から非表示の 64 行目は非表示。65 行目が合計
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsdump  # noqa: E402

work = sys.argv[1]
path = os.path.join(work, "out", "furikomi.xlsx")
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
check("シートの構成（1 シート）", ["総振（組合）"], book.names())
sh = book.sheet("総振（組合）")

# 処理日（I1）。テンプレートの H1「処理日　：　」はそのまま
check("I1 の処理日 2027/01/15", serial(2027, 1, 15), sh.value("I1"))
check("H1 の見出しが残っている", "処理日　：　", sh.value("H1"))

# 明細（4～7 行目）。A = 会費属性の区分値、B = 連番、C = 金融機関名、D = 支店名、E = 口座種類、F = 口座番号、H = 名義フリガナ、
# I = 振込額、J = 手数料、K = 会費属性の名称
ishishin = "神奈川県医師信用組合"
rows = {
    4: dict(A=1, B=1, C=ishishin, D="本店", E="普通", F=16818, H="ｶﾅｶﾞﾜｹﾝｲｼｶｲｲﾂﾊﾟﾝｶｲｹｲ", I=63000, J=0, K="日本医師会"),
    # 銀行コード 9 は、テンプレートの銀行マスターでは三井住友銀行（支店コードはもとのままなので、その支店名が出る）
    5: dict(A=7, B=2, C="三井住友銀行", D="神保町", E="普通", F=44429, H="ﾌｼﾞｻﾜｼﾅｲｶｲｶｲ", I=6000, J=200, K="内科医会"),
    6: dict(A=2, B=3, C=ishishin, D="本店", E="普通", F=16818, H="ｶﾅｶﾞﾜｹﾝｲｼｶｲｲﾂﾊﾟﾝｶｲｹｲ", I=51900, J=0, K="神奈川県医師会"),
    7: dict(A=3, B=4, C=ishishin, D="本店", E="普通", F=18465, H="ｼﾔ)ﾌｼﾞｻﾜｼｲｼｶｲ", I=27000, J=0, K="藤沢市医師会"),
}
for r, cells in rows.items():
    for col, exp in cells.items():
        check("%s%d" % (col, r), exp, sh.value("%s%d" % (col, r)))
print("   情報: F4 の表示 " + repr(sh.text("F4")) + "（テンプレートの表示形式は 7 桁の 0 埋めのはず）")

# 明細の無い行（8～63）は、A～K 列が空
stray = []
for addr, c in sh.cells.items():
    m = re.fullmatch(r"([A-K])(\d+)", addr)
    if m and 8 <= int(m.group(2)) <= 63 and c.get("v") not in (None, ""):
        stray.append(addr)
check("8～63 行目の A～K 列は空", [], sorted(stray))

# 合計（65 行目）: 数式はテンプレートのまま。値は G-02d.txt の show-sql（口座引落の合計）と一致する
check("H65 の見出し「合計」", "合計", sh.value("H65"))
check("I65 の数式", "=SUM(I4:I64)", sh.formula("I65"))
check("J65 の数式", "=SUM(J4:J64)", sh.formula("J65"))
check("I65 の合計", 147900, sh.value("I65"))
check("J65 の手数料の合計", 200, sh.value("J65"))
log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()
m = re.search(r"show-sql SELECT SUM\(Hiki_Cost\).*Hiki_Shiharai IN \(1, 2, 3\)\s+\[値: (-?\d+)", log)
check("I65 の合計 = 引落データの口座引落分（SQL）", int(m.group(1)) if m else None, sh.value("I65"))

# G-03（自動の部分）: 印刷範囲、非表示の行
check("印刷範囲", "$B$1:$J$72", sh.print_area)
hidden = set(sh.hidden_rows)
check("使わない明細行（8～63）と 64 行目は非表示", [], [r for r in range(8, 65) if r not in hidden])
check("明細（4～7）と合計（65）の行は表示", [], [r for r in (4, 5, 6, 7, 65) if r in hidden])
check("入力規則は無い（テンプレートのまま）", [], sh.validations)

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
