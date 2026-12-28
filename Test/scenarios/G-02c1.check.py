# G-02c1 の出力（年間会費徴収予定通知書。xlsx、会員 1・4・5・7・8）を確かめる。期待値の根拠は G-02c1.txt の先頭。
# 使い方: python G-02c1.check.py <作業フォルダー>
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()
lay = g.YOTEI

NICHII, KENI, SHII_A, SHII_B, NAIKA = "日医A①", "県医A①A", "市医A", "市医B", "内科医会"
TODAY = datetime.date.today()


def check_header(label, sh, code, year, post, addr1, addr2, kikan, name):
    ck.check(label + ": A10 の対象年", "%d年分" % year, sh.value("A10"))
    ck.check(label + ": N5 の会員コード", code, str(sh.value("N5")).strip(" 　"))
    m = re.fullmatch(r"(\d{4})年(\d{2})月(\d{2})日発行", str(sh.value("M6")))
    ck.check(label + ": M6 の発行日の形（yyyy年MM月dd日発行）", True, m is not None)
    if m:
        d = datetime.date(int(m.group(1)), int(m.group(2)), int(m.group(3)))
        ck.check(label + ": M6 の発行日は実行した日（前日まで許す）", True, 0 <= (TODAY - d).days <= 1)
    for i, exp in enumerate([post, addr1, addr2, kikan, name + "　様"]):
        ck.check(label + ": A%d の宛先" % (2 + i), exp, str(sh.value("A%d" % (2 + i)) or "").strip(" 　"))


def full_year(v):
    return [v] * 12


def rows_with_totals(label, sh, expected, month_totals, total):
    rows = g.read_details(sh, lay)
    g.check_nenkan_rows(ck, label, rows, expected)
    g.check_nenkan_total_row(ck, label, sh, lay, len(rows), month_totals, total)
    return rows


# ---- 会員 1 ----
label = "会員 1"
book = g.load(ck, os.path.join(work, "out", "yotei-m1.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010001"], book.names())
    sh = book.sheets[0]
    check_header(label, sh, "010001", 2026, "251-0000", "藤沢市見本町1-2-3", "", "医療法人見本会　みほん内科クリニック", "見本　太郎")
    nichii = full_year(10500)
    nichii[2] = 1500  # 3 月は調整額 1,500 だけ（2026/12/23 から、調整額がある月は月額を入れない）
    kaihi_miharai = [0] * 12
    kaihi_miharai[4] = 3000
    expected = {
        NICHII: (nichii, 117000, 1),
        KENI: (full_year(8650), 103800, 2),
        SHII_A: (full_year(4500), 54000, 1),
        NAIKA: (full_year(2000), 24000, 1),
        "会費未納分": (kaihi_miharai, 3000, 1),
    }
    mt = full_year(25650)
    mt[2] = 16650
    mt[4] = 28650
    rows_with_totals(label, sh, expected, mt, 301800)
    # 2025/12 の調整額（+999）は 2026 年ではないので、どの月にも入らない
    ck.check(label + ": 2025 年の調整額は入らない（日医A①の合計 117,000）", 117000, g.num([r for r in g.read_details(sh, lay) if r[1] == NICHII][0][3]))
    # 扱銀行の情報（口座 1 と口座 2）
    for i, (no, kozano) in enumerate([(1, "1000001"), (2, "2000001")]):
        text = g.norm(sh.value("A%d" % (37 + i)))
        ck.check(label + ": A%d の扱銀行（口座%d）" % (37 + i, no), True,
                 re.fullmatch(r"扱銀行 %d\. 横浜銀行 藤沢\S* 普通 %s" % (no, kozano), text) is not None)
        if re.fullmatch(r"扱銀行 %d\. 横浜銀行 藤沢\S* 普通 %s" % (no, kozano), text) is None:
            ck.info("A%d の実際の文字列: %s" % (37 + i, text))
    ck.check(label + ": A39 は空（銀行情報は口座の数だけ）", True, g.blank(sh.value("A39")))

# ---- 会員 4（6 月入会、文書送付先が自宅）----
label = "会員 4"
book = g.load(ck, os.path.join(work, "out", "yotei-m4.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010004"], book.names())
    sh = book.sheets[0]
    check_header(label, sh, "010004", 2026, "251-0000", "藤沢市見本町4-4-4", "見本ビル401", "サンプル総合病院", "湘南　美咲")
    def seven(v):
        return [None] * 5 + [v] * 7
    # 3 月（入会前）の調整額 1,234 は、日医の行と合計行に出る（2026/12/23 から、調整額は入会期間に関係なく出す）
    nichii = seven(10500)
    nichii[2] = 1234
    expected = {
        NICHII: (nichii, 74734, 1),
        KENI: (seven(8650), 60550, 1),
        SHII_B: (seven(4500), 31500, 1),
        NAIKA: (seven(2000), 14000, 1),
    }
    mt = [None] * 5 + [25650] * 7
    mt[2] = 1234
    rows_with_totals(label, sh, expected, mt, 180784)

# ---- 会員 5（9 月に退会日。在籍区分は在籍のまま）----
label = "会員 5"
book = g.load(ck, os.path.join(work, "out", "yotei-m5.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010005"], book.names())
    sh = book.sheets[0]
    check_header(label, sh, "010005", 2026, "251-0000", "藤沢市見本町4-5-6", "", "サンプル総合病院", "江島　健")
    def nine(v):
        return [v] * 9 + [None] * 3
    # 11 月（退会後）の調整額 2,345 は、会費設定にない会費（会費未納分）なので行が足され、合計行にも出る（2026/12/23 から）
    miharai = [0] * 9 + [None, 2345, None]
    expected = {
        NICHII: (nine(10500), 94500, 1),
        KENI: (nine(8650), 77850, 1),
        SHII_B: (nine(4500), 40500, 1),
        "会費未納分": (miharai, 2345, 1),
    }
    mt = [23650] * 9 + [None, 2345, None]
    rows_with_totals(label, sh, expected, mt, 215195)

# ---- 会員 7（現金）----
label = "会員 7"
book = g.load(ck, os.path.join(work, "out", "yotei-m7.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010007"], book.names())
    sh = book.sheets[0]
    check_header(label, sh, "010007", 2026, "251-0000", "藤沢市例示台7-8-9", "", "湘南みほん小児科医院", "鵠沼　誠")
    expected = {
        NICHII: (full_year(10500), 126000, 9),
        KENI: (full_year(8650), 103800, 9),
        SHII_B: (full_year(4500), 54000, 9),
        NAIKA: (full_year(2000), 24000, 9),
    }
    rows_with_totals(label, sh, expected, full_year(25650), 307800)
    # 2026/12/23 から、現金の行の扱銀行は 9、銀行情報に「扱銀行 9. 現金」が出る（帳票と同じ）
    ck.check(label + ": A37 の扱銀行（現金）", "扱銀行 9. 現金", re.sub(r"\s+", " ", str(sh.value("A37") or "")).strip())
    ck.check(label + ": A38 は空（銀行情報は現金の 1 行だけ）", True, g.blank(sh.value("A38")))

# ---- 会員 8（退会。2026 年に入会期間が無い。4 月に調整額 777。2026/12/23 に追加）----
label = "会員 8"
book = g.load(ck, os.path.join(work, "out", "yotei-m8.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010008"], book.names())
    sh = book.sheets[0]
    check_header(label, sh, "010008", 2026, "251-0000", "藤沢市例示台7-8-9", "", "湘南みほん小児科医院", "辻堂　修")
    # 会費設定の行は出ない。調整額のある会費（日医A①）の行だけが出る
    chosei = [None] * 12
    chosei[3] = 777
    expected = {
        NICHII: (chosei, 777, 9),
    }
    rows_with_totals(label, sh, expected, chosei, 777)
    # 2026/12/23 から、現金の行の扱銀行は 9、銀行情報に「扱銀行 9. 現金」が出る（帳票と同じ）
    ck.check(label + ": A37 の扱銀行（現金）", "扱銀行 9. 現金", re.sub(r"\s+", " ", str(sh.value("A37") or "")).strip())
    ck.check(label + ": A38 は空（銀行情報は現金の 1 行だけ）", True, g.blank(sh.value("A38")))

sys.exit(ck.finish())
