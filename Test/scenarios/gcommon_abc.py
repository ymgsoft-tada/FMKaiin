# G（Excel 出力）の check.py に共通の道具。シナリオごとの check.py から `import gcommon_abc` で使う。
#
#   ck = gcommon_abc.Checker()
#   book = gcommon_abc.load(ck, path, "ラベル")          # 開けなければ NG を数えて None を返す
#   ck.check("ラベル", 期待, 実際)
#   vals = gcommon_abc.sql_values(work)                  # driver.log の show-sql の (SQL, 値) を、書いた順に返す
#   sys.exit(ck.finish())
#
# 会費申請書類（コードは FMKaiin/UpdateExcel/AppExcelKaihiShinsei2.cs）の書式の定義と、基本会費の年額（マスターの値）もここに置く。
import datetime
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xlsdump  # noqa: E402


class Checker:
    def __init__(self):
        self.ng = 0

    def check(self, label, expected, actual, show=True):
        if expected == actual:
            print("ok " + label + ((" (" + str(actual) + ")") if show and not isinstance(actual, (list, dict)) else ""))
        else:
            self.ng += 1
            print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))

    def fail(self, label):
        self.ng += 1
        print("NG " + label)

    def info(self, text):
        print("   情報: " + text)

    def finish(self):
        if self.ng == 0:
            print("ALL PASSED")
        return 0 if self.ng == 0 else 1


def load(ck, path, label):
    """Excel のファイルを開く（G-01）。開けなければ NG を数えて None を返す。"""
    if not os.path.exists(path):
        ck.fail(label + ": ファイルがありません " + path)
        return None
    try:
        book = xlsdump.load(path)
    except Exception as e:  # noqa: BLE001
        ck.fail(label + ": Excel で開けません: " + str(e))
        return None
    ck.check(label + ": Excel で開ける", True, True, show=False)
    return book


def blank(v):
    return v is None or (isinstance(v, str) and v.strip(" 　") == "")


def num(v):
    """セルの値を数にする。空欄・空文字は 0。"""
    if v is None or v == "":
        return 0
    return int(round(float(v)))


def norm(s):
    """全角空白を半角にして、連続する空白を 1 つにする。"""
    if s is None:
        return ""
    return re.sub(r"\s+", " ", str(s).replace("　", " ")).strip()


def serial(y, m, d):
    return (datetime.date(y, m, d) - datetime.date(1899, 12, 30)).days


def sql_values(work):
    """driver.log の show-sql 行を、書いた順に (SQL, 値の文字列) で返す。"""
    log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()
    out = []
    for line in log.splitlines():
        m = re.search(r"show-sql (.*?)\s+\[値: ([^\]]*)\]", line)
        if m:
            out.append((m.group(1), m.group(2).strip()))
    return out


def sql_find(vals, fragment, nth=0):
    """SQL に fragment を含む show-sql の値を、nth 番目（0 始まり）のものから返す。無ければ None。"""
    hits = [v for (s, v) in vals if fragment in s]
    return hits[nth] if nth < len(hits) else None


def sql_num(vals, fragment, nth=0):
    v = sql_find(vals, fragment, nth)
    return None if v is None else num(v)


def print_end_row(print_area):
    """印刷範囲 "$A$1:$G$10" の終わりの行番号。"""
    m = re.search(r":\$[A-Z]+\$(\d+)$", print_area or "")
    return int(m.group(1)) if m else None


# ---------------------------------------------------------------------------------------------
# 会費申請書類（コードは FMKaiin/UpdateExcel/AppExcelKaihiShinsei2.cs）
# ---------------------------------------------------------------------------------------------

CODES_STANDARD = [12000, 13000, 13001, 15000, 21000, 22000, 23000, 23001, 25000, 25001, 31001, 32001, 35001]
CODES_KENSHUI = [12000, 13000, 13001, 15000, 14001, 16001, 21000, 22000, 23000, 23001, 25000, 25001, 24001, 26001,
                 31001, 32001, 35001, 35121]
CODES_KOREI = [12010, 13010, 15010, 21010, 22010, 23010, 25010, 31001, 32011, 35011, 35111]
CODES_4JOC = CODES_STANDARD + [35101]
CODES_KOREI_MONTHLY = [31001, 32011, 35011, 35111]

# マスター（system\Data.mdb の t_kaihi）の 1～12 月の月額の合計（年額）。月額で出す会費は、1 月の月額
# 2026/12/07 に Data.mdb のコピーを Jet で読んだ値（月額が月ごとに違う会費は、12 か月を足した値）
ANNUAL = {
    12000: 126000, 13000: 64000, 13001: 39000, 15000: 28000, 14001: 15000, 16001: 0,
    21000: 103800, 22000: 111720, 23000: 38200, 23001: 6400, 25000: 35400, 25001: 2400, 24001: 3600, 26001: 0,
    31001: 54000, 32001: 54000, 35001: 42000, 35121: 0,
    12010: 78000, 13010: 48000, 15010: 0, 21010: 7200, 22010: 16320, 23010: 6400, 25010: 2400,
    32011: 18000, 35011: 6000, 35111: 18000, 35101: 54000,
}
MONTH1 = {31001: 4500, 32011: 1500, 35011: 500, 35111: 1500}

# 各医会の行（IkaiZokuseis の並び）に対応する会費属性 → 行の順番（0 始まり）。62 日本臨床内科医会費（19 番目）は空
IKAI_INDEX = {4: 0, 33: 0, 5: 1, 7: 2, 8: 3, 9: 4, 10: 5, 11: 6, 12: 7, 13: 8, 14: 9, 15: 10, 16: 11,
              18: 12, 17: 13, 6: 14, 34: 15, 32: 16, 19: 17, 20: 18}
HAIKU = [36]
SHOGI = [37]
GROUP = [21, 22, 23, 24, 25, 26, 27, 28, 29, 30, 31, 41]

# 書類タイプごとのテンプレート上の位置（行は 1 始まり）
LAYOUTS = {
    "nyukai": dict(title="新入会", print_area="$A$1:$F$53", atena=True, kihon=11, codes=CODES_STANDARD, monthly=[],
                   ikai=26, haiku=None, shogi=None, group=46, write_group=False),
    "kenshui": dict(title="新入会（研修医）", print_area="$A$1:$F$56", atena=False, kihon=10, codes=CODES_KENSHUI, monthly=[],
                    ikai=30, haiku=None, shogi=None, group=None, write_group=False),
    "henko": dict(title="変更", print_area="$A$1:$I$55", atena=True, kihon=10, codes=CODES_STANDARD, monthly=[],
                  ikai=25, haiku=45, shogi=46, group=47, write_group=True),
    "korei": dict(title="変更（高齢用）", print_area="$A$1:$I$52", atena=True, kihon=10, codes=CODES_KOREI,
                  monthly=CODES_KOREI_MONTHLY, ikai=23, haiku=43, shogi=44, group=45, write_group=True),
    "henko4joc": dict(title="変更（4条C）", print_area="$A$1:$I$56", atena=True, kihon=10, codes=CODES_4JOC, monthly=[],
                      ikai=26, haiku=46, shogi=47, group=48, write_group=True),
}


def row62(lay):
    """日本臨床内科医会費（62）の行"""
    return lay["ikai"] + 19


def expected_marus(lay, kaihis):
    """会員の会費 [(会費コード, 会費属性, 会費種別(1 医師会 / 2 医会等))] から、○が付くセルの集合（D 列）を返す。
    戻り値: (○のセルの集合, 組グループの会費属性 or None)"""
    cells = set()
    group_zokusei = None
    for (code, zokusei, ktype) in kaihis:
        if ktype == 1:
            if code in lay["codes"]:
                cells.add("E%d" % (lay["kihon"] + lay["codes"].index(code)))
        elif ktype == 2:
            if zokusei in IKAI_INDEX:
                cells.add("E%d" % (lay["ikai"] + IKAI_INDEX[zokusei]))
            elif lay["haiku"] and zokusei in HAIKU:
                cells.add("E%d" % lay["haiku"])
            elif lay["shogi"] and zokusei in SHOGI:
                cells.add("E%d" % lay["shogi"])
            elif lay["group"] and zokusei in GROUP:
                cells.add("E%d" % lay["group"])
                group_zokusei = zokusei
    return cells, group_zokusei


def kihon_cost(lay, code):
    if code in lay["monthly"]:
        return MONTH1[code]
    return ANNUAL[code]


def check_shinsei_basic(ck, sh, lay, label):
    """基本会費の金額（D 列）と印刷範囲を確かめる。"""
    for i, code in enumerate(lay["codes"]):
        ck.check("%s: D%d の基本会費 %d" % (label, lay["kihon"] + i, code), kihon_cost(lay, code),
                 num(sh.value("D%d" % (lay["kihon"] + i))), show=False)
    ck.check(label + ": 印刷範囲", lay["print_area"], sh.print_area)


def marus_in_sheet(sh):
    """E 列の「○」があるセルの集合"""
    return set(a for a, c in sh.cells.items() if re.fullmatch(r"E\d+", a) and c.get("v") == "○")


# ---------------------------------------------------------------------------------------------
# 年間会費徴収書類（コードは FMKaiin/UpdateExcel/AppExcelNenkanChoshu2.cs）。予定通知書（Yotei）・徴収明細書（Meisai）
# 行は 1 始まり。列は B～M が 1～12 月、N が合計、予定通知書の O が扱銀行
# ---------------------------------------------------------------------------------------------

MONTH_COLS = "BCDEFGHIJKLM"
DETAIL_COUNT = 23  # テンプレートの明細行数


class NenkanLayout:
    def __init__(self, kind, first, nenkan_row, nenkan_col, year_row, print_area, total_label_col="A"):
        self.kind = kind
        self.first = first                # 明細の先頭行
        self.nenkan_row = nenkan_row      # 年間金額の行（行の追加が無いとき）
        self.nenkan_col = nenkan_col
        self.year_row = year_row
        self.print_area = print_area      # テンプレートの印刷範囲（行の追加が無いとき）


YOTEI = NenkanLayout("yotei", 12, 39, "M", 10, "$A$1:$O$48")
MEISAI = NenkanLayout("meisai", 16, 43, "L", 13, "$A$1:$N$52")


def total_row(lay, n):
    """明細が n 行のときの、合計行"""
    return lay.first + max(DETAIL_COUNT, n)


def read_details(sh, lay, n=None):
    """明細の行を読む。戻り値: [(行, 会費名, [1～12 月の値], N 列の値, O 列の値)]。会費名が空の行は除く"""
    last = total_row(lay, n if n is not None else DETAIL_COUNT) - 1
    if n is None:
        # 行の追加の有無が分からないときは、合計のラベル「【合計】」の行までを明細とする
        r = lay.first
        while r < lay.first + 200 and sh.value("A%d" % r) != "【合計】":
            r += 1
        last = r - 1
    out = []
    for r in range(lay.first, last + 1):
        name = sh.value("A%d" % r)
        if blank(name):
            continue
        out.append((r, name, [sh.value("%s%d" % (c, r)) for c in MONTH_COLS], sh.value("N%d" % r), sh.value("O%d" % r)))
    return out


def check_nenkan_rows(ck, label, rows, expected):
    """明細の行を、会費名で突き合わせる。expected: {会費名: ([12 か月の期待値。None = 空欄], 合計, 扱銀行(None = 空欄))}"""
    ck.check(label + ": 明細の行数", len(expected), len(rows))
    by_name = {r[1]: r for r in rows}
    ck.check(label + ": 会費名", sorted(expected.keys()), sorted(by_name.keys()))
    for name, (months, total, bank) in expected.items():
        if name not in by_name:
            continue
        _, _, vals, tot, bk = by_name[name]
        for i, exp in enumerate(months):
            v = vals[i]
            if exp is None:
                ck.check("%s: %s の %d 月は空欄" % (label, name, i + 1), True, blank(v), show=False)
            else:
                ck.check("%s: %s の %d 月" % (label, name, i + 1), exp, None if v is None else num(v), show=False)
        ck.check("%s: %s の合計" % (label, name), total, num(tot))
        if bank is not False:
            ck.check("%s: %s の扱銀行" % (label, name), bank, None if blank(bk) else num(bk))


def check_nenkan_total_row(ck, label, sh, lay, n, month_totals, total):
    """合計行・年間金額の行を確かめる。month_totals: 1～12 月の期待値（None = 空欄）"""
    rt = total_row(lay, n)
    extra = max(0, n - DETAIL_COUNT)
    ck.check(label + ": A%d は「【合計】」（明細が合計行を上書きしていない）" % rt, "【合計】", sh.value("A%d" % rt))
    rf = lay.first
    rl = rt - 1
    for i, exp in enumerate(month_totals):
        c = MONTH_COLS[i]
        addr = "%s%d" % (c, rt)
        ck.check(label + ": %s の月の合計の数式" % addr, '=IF(COUNT(%s%d:%s%d)=0,"",SUM(%s%d:%s%d))' % (c, rf, c, rl, c, rf, c, rl), sh.formula(addr), show=False)
        v = sh.value(addr)
        if exp is None:
            ck.check(label + ": %s の月の合計は空欄" % addr, True, blank(v), show=False)
        else:
            ck.check(label + ": %s の月の合計" % addr, exp, None if v is None else num(v), show=False)
    ck.check(label + ": N%d の合計の数式" % rt, "=SUM(N%d:N%d)" % (rf, rl), sh.formula("N%d" % rt))
    ck.check(label + ": N%d の合計" % rt, total, num(sh.value("N%d" % rt)))
    na = "%s%d" % (lay.nenkan_col, lay.nenkan_row + extra)
    ck.check(label + ": %s の年間金額の数式" % na, "=N%d" % rt, sh.formula(na))
    ck.check(label + ": %s の年間金額" % na, total, num(sh.value(na)))
    ck.check(label + ": 印刷範囲（行の追加 %d 行）" % extra, lay.print_area.replace(lay.print_area.split("$")[-1], str(int(lay.print_area.split("$")[-1]) + extra)), sh.print_area)
