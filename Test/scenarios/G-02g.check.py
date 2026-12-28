# G-02g の出力（会費調整のある月の会費納付書。xls。日医・県医・市医の 3 ファイル）を確かめる。G-02f.check.py と同じ検査で、期待値だけが違う。
# 使い方: python G-02g.check.py <作業フォルダー>
#
# 期待値の根拠は G-02g.txt の先頭のコメント（2026 年 12 月分。明細は 6 行目から。47 行目が合計、4 行目の C が合計の参照）
#   日医 6 行目: 「　A①」 会費 10,500、7 人、金額 66,000（会員 1 は調整 3,000 の行だけ。会費設定に日医があるので 1 人と数える）
#   県医 6 行目: 「　A①A」 8,650 × 7 人 = 60,550
#   市医 6 行目: 「　A」 会費 4,500、3 人、金額 14,000（会員 2 の調整 500 を含む。会員 2 は数えない）、7 行目: 「　B」 4,500 × 4 人 = 18,000
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsdump  # noqa: E402

work = sys.argv[1]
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
    """Excel の日付のシリアル値"""
    return (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days


log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()


def sql_sum(zokusei):
    m = re.search(r"show-sql SELECT SUM\(h\.Hiki_Cost\).*k\.Kaihi_Zokusei = %d\s+\[値: (-?\d+)" % zokusei, log)
    return int(m.group(1)) if m else None


def check_file(tag, fname, title, print_area, rows, zokusei):
    """rows: 明細（会員区分、会費、会員数、金額）のリスト。6 行目から並ぶ"""
    global ng
    print("-- " + tag)
    path = os.path.join(work, "out", fname)
    # G-01: Excel で開ける
    try:
        book = xlsdump.load(path)
    except Exception as e:
        ng += 1
        print("NG Excel で開けません: " + str(e))
        return
    check(tag + " Excel で開ける", True, True)
    check(tag + " シートの構成（月分の 1 シートだけ）", ["2026年12月"], book.names())
    sh = book.sheet("2026年12月")

    check(tag + " A1 の表題", title, (sh.value("A1") or "").replace(SP, ""))
    check(tag + " A3 の月分", SP + "2026年12月分", sh.value("A3"))
    check(tag + " E4 の処理日 2027/01/15", serial(2027, 1, 15), sh.value("E4"))

    n = len(rows)
    total = sum(r[3] for r in rows)
    for i, (name, cost, count, amount) in enumerate(rows):
        r = 6 + i
        check("%s A%d 会員区分" % (tag, r), SP + name, sh.value("A%d" % r))
        check("%s B%d 会費" % (tag, r), cost, sh.value("B%d" % r))
        check("%s C%d 会員数" % (tag, r), count, sh.value("C%d" % r))
        check("%s D%d 金額" % (tag, r), amount, sh.value("D%d" % r))
        check("%s G%d 前月比は空（前月の引落データが無い）" % (tag, r), None, sh.value("G%d" % r))

    # 明細の無い行（6+n～45）は A～D 列が空
    stray = []
    for addr, c in sh.cells.items():
        m = re.fullmatch(r"([A-D])(\d+)", addr)
        if m and 6 + n <= int(m.group(2)) <= 46 and c.get("v") not in (None, ""):
            stray.append(addr)
    check(tag + " 明細の無い行（%d～46）の A～D 列は空" % (6 + n), [], sorted(stray))

    # 合計: 数式はプログラムが書く。会員数の合計は会員区分の行だけ
    check(tag + " A47 の見出し「合計」", "合計", (sh.value("A47") or "").replace(SP, ""))
    check(tag + " D47 の数式", "=SUM(D6:D46)", sh.formula("D47"))
    check(tag + " D47 の合計", total, sh.value("D47"))
    # 区分が 1 つのときは「=SUM(C6)」（「C6:C6」と書くと Excel で「=SUM(@C6:C6)」と表示されるので、2026/12/07 に直した）
    check(tag + " C47 の数式", "=SUM(C6)" if n == 1 else "=SUM(C6:C%d)" % (5 + n), sh.formula("C47"))
    check(tag + " C47 の会員数の合計", sum(r[2] for r in rows), sh.value("C47"))
    check(tag + " C4 の金額は合計の参照", "=D47", sh.formula("C4"))
    check(tag + " C4 の値", total, sh.value("C4"))
    check(tag + " D47 の合計 = 引落データの医会分（SQL）", sql_sum(zokusei), sh.value("D47"))

    # G-03（自動の部分）: 印刷範囲、非表示の行
    check(tag + " 印刷範囲", print_area, sh.print_area)
    hidden = set(sh.hidden_rows)
    check(tag + " 使わない明細行（%d～45）は非表示" % (6 + n), [], [r for r in range(6 + n, 46) if r not in hidden])
    check(tag + " 明細（6～%d）と合計（47）の行は表示" % (5 + n), [], [r for r in list(range(6, 6 + n)) + [47] if r in hidden])


check_file("日医", "nichii.xlsx", "日医会費納付書", "$A$1:$E$61", [("A①", 10500, 7, 66000)], 1)
check_file("県医", "keni.xlsx", "県医会費納付書", "$A$1:$E$61", [("A①A", 8650, 7, 60550)], 2)
check_file("市医", "shii.xlsx", "藤沢市医師会会費納付書", "$A$1:$E$63", [("A", 4500, 3, 14000), ("B", 4500, 4, 18000)], 3)

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
