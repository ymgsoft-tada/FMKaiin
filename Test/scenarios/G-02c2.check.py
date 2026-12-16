# G-02c2 の出力（年間会費徴収明細書。xlsx、会員 1 と会員 7）を確かめる。期待値の根拠は G-02c2.txt の先頭。
# 使い方: python G-02c2.check.py <作業フォルダー>
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()
lay = g.MEISAI
TODAY = datetime.date.today()


def amounts(v):
    """1～9 月は期間中で引落データがないので 0、10～12 月は金額"""
    return [0] * 9 + [v] * 3


def check_header(label, sh, code):
    ck.check(label + ": A13 の対象年", "明細書作成対象期間　　　　2026年分", sh.value("A13"))
    ck.check(label + ": N5 の会員コード", code, str(sh.value("N5")).strip(" 　"))
    m = re.fullmatch(r"(\d{4})年(\d{2})月(\d{2})日", str(sh.value("M6")))
    ck.check(label + ": M6 の発行日の形（yyyy年MM月dd日。「発行」が付かない）", True, m is not None)
    if m:
        d = datetime.date(int(m.group(1)), int(m.group(2)), int(m.group(3)))
        ck.check(label + ": M6 の日付は実行した日（前日まで許す）", True, 0 <= (TODAY - d).days <= 1)


def check_sheet(label, sh, expected, month_totals, total):
    rows = g.read_details(sh, lay)
    g.check_nenkan_rows(ck, label, rows, {k: (v[0], v[1], False) for k, v in expected.items()})
    g.check_nenkan_total_row(ck, label, sh, lay, len(rows), month_totals, total)


# ---- 会員 1 ----
label = "会員 1"
book = g.load(ck, os.path.join(work, "out", "meisai-m1.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成（口座①→現金）", ["010001_1", "010001_現金"], book.names())
    if book.names() == ["010001_1", "010001_現金"]:
        s1, s9 = book.sheets
        check_header(label + " 10001_1", s1, "010001")
        check_sheet(label + " 10001_1", s1, {
            "日医A①": (amounts(10500), 31500),
            "県医A①A": (amounts(8650), 25950),
            "市医A": (amounts(4500), 13500),
        }, [0] * 9 + [23650] * 3, 70950)
        ck.check(label + " 10001_1: J8 の引落銀行名", "横浜銀行", g.norm(s1.value("J8")))
        t = g.norm(s1.value("J9"))
        ck.check(label + " 10001_1: J9 の支店名（「藤沢」で始まる）", True, t.startswith("藤沢"))
        if not t.startswith("藤沢"):
            ck.info("J9 の実際の文字列: " + t)

        check_header(label + " 10001_現金", s9, "010001")
        check_sheet(label + " 10001_現金", s9, {
            "内科医会": (amounts(2000), 6000),
        }, [0] * 9 + [2000] * 3, 6000)
        ck.check(label + " 10001_現金: J8 の引落銀行名は空欄", True, g.blank(s9.value("J8")))
        ck.check(label + " 10001_現金: J9 の支店名は空欄", True, g.blank(s9.value("J9")))

# ---- 会員 7（現金）----
label = "会員 7"
book = g.load(ck, os.path.join(work, "out", "meisai-m7.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成（現金だけ）", ["010007_現金"], book.names())
    if book.names() == ["010007_現金"]:
        s = book.sheets[0]
        check_header(label, s, "010007")
        check_sheet(label, s, {
            "日医A①": (amounts(10500), 31500),
            "県医A①A": (amounts(8650), 25950),
            "市医B": (amounts(4500), 13500),
            "内科医会": (amounts(2000), 6000),
        }, [0] * 9 + [25650] * 3, 76950)
        ck.check(label + ": J8 の引落銀行名は空欄", True, g.blank(s.value("J8")))

sys.exit(ck.finish())
