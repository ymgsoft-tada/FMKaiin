# G11（年間の Excel R027・R028、宛名ラベル R018〜R020・R035）の照合の部品。
# 期待値は、シナリオの先頭で dump-sql が書いた表（out/t_*.tsv）から、仕様（product-model と AppExcelNenkanChoshu2 の注記）に沿って
# ここで計算する。アプリのコードは呼ばない。
import calendar
import csv
import datetime
import os
import re
import sys

# QA は details のフォルダー（この部品は details/testdata/scenarios/R027 にある）。
# 検査するツリー（FMKaiin の根。Test と FMKaiin/bin/Debug がある所）は、環境変数 G11_SRC_ROOT で渡す。無ければ、この文書の入ったリポジトリの根
_HERE = os.path.dirname(os.path.abspath(__file__))
QA = os.path.abspath(os.path.join(_HERE, "..", "..", ".."))
SRC_ROOT = os.environ.get("G11_SRC_ROOT") or os.path.abspath(os.path.join(QA, "..", "..", "..", ".."))
SRC_TEST = os.path.join(SRC_ROOT, "Test", "scenarios")


class Ck:
    def __init__(self, quiet=False):
        self.ng = 0
        self.ok = 0
        self.quiet = quiet
        self.ngs = []

    def check(self, label, exp, act):
        if exp == act:
            self.ok += 1
            if not self.quiet:
                print("ok " + label)
        else:
            self.ng += 1
            s = "NG " + label + " : 期待 " + repr(exp)[:300] + " / 実際 " + repr(act)[:300]
            self.ngs.append(s)
            print(s)

    def info(self, s):
        print("   " + s)

    def finish(self):
        print("照合 ok %d 件、NG %d 件" % (self.ok, self.ng))
        return 1 if self.ng else 0


def tsv(path):
    with open(path, encoding="utf-8") as f:
        lines = f.read().split("\n")
    head = lines[0].split("\t")
    out = []
    for ln in lines[1:]:
        if ln == "":
            continue
        out.append(dict(zip(head, ln.split("\t"))))
    return out


def num(s):
    if s is None or s == "":
        return 0
    return int(round(float(s)))


def date(s):
    if not s:
        return None
    y, m, d = s.split("/")
    return datetime.date(int(y), int(m), int(d))


class Db:
    def __init__(self, out, hiki_file="t_hikiotoshi.tsv"):
        self.kaiin = tsv(os.path.join(out, "t_kaiin.tsv"))
        self.kk = tsv(os.path.join(out, "t_kaiin_kaihi.tsv"))
        self.kaihi = {int(r["ID_Kaihi"]): r for r in tsv(os.path.join(out, "t_kaihi.tsv"))}
        self.chosei = tsv(os.path.join(out, "t_kaiin_chosei.tsv"))
        self.irk = {int(r["ID_Iryokikan"]): r for r in tsv(os.path.join(out, "t_iryokikan.tsv"))}
        self.bank = {}
        for r in tsv(os.path.join(out, "t_bank_code.tsv")):
            self.bank.setdefault((r["BCD_Code"], r["BCD_CodeShiten"]), r)
        hp = os.path.join(out, hiki_file)
        self.hiki = tsv(hp) if os.path.exists(hp) else []
        self.by_id = {int(r["ID_Kaiin"]): r for r in self.kaiin}
        self.by_cd = {}
        for r in self.kaiin:
            self.by_cd.setdefault(int(r["CD_Kaiin"]), r)

    def code(self, k):
        return "%06d" % int(k["CD_Kaiin"])

    # ---- 年間の Excel ----
    def period(self, k, year):
        """各月が入会期間の中か（入会月と退会月は中。退会日だけを見る。在籍区分は見ない）"""
        ny = date(k["Kaiin_DateNyukai"])
        ty = date(k["Kaiin_DateTaikai"])
        p = []
        for m in range(1, 13):
            first = datetime.date(year, m, 1)
            last = datetime.date(year, m, calendar.monthrange(year, m)[1])
            p.append(not ((ny is not None and ny > last) or (ty is not None and ty < first)))
        return p

    def kaihi_name(self, idk):
        r = self.kaihi.get(idk)
        return r["Kaihi_Name"] if r else ""

    def atesaki(self, k):
        """宛先 5 行（郵便番号・住所 1・住所 2・医療機関名・氏名）。文書送付先が施設で、医療機関があれば医療機関の郵便番号と住所"""
        post, a1, a2, kikan = k["Kaiin_Post"], k["Kaiin_Addr1"], k["Kaiin_Addr2"], ""
        ik = self.irk.get(num(k["ID_Iryokikan"]))
        if ik is not None:
            kikan = ik["IRK_Name"]
            if k["Kaiin_BunshoSofusaki"] == "True":
                post, a1, a2 = ik["IRK_Post"], ik["IRK_Addr1"], ik["IRK_Addr2"]
        return [post, a1, a2, kikan, k["Kaiin_Name"] + "　様"]

    def koza(self, k, n):
        b = self.bank.get((str(num(k["Kaiin_BankCode%d" % n])) if k["Kaiin_BankCode%d" % n] != "" else "", str(num(k["Kaiin_BankShitenCode%d" % n])) if k["Kaiin_BankShitenCode%d" % n] != "" else ""))
        kt = {1: "普通", 2: "当座"}.get(num(k["Kaiin_BankKozaType%d" % n]), "")
        # 登録されている銀行・支店がマスターに無いときは、印が出る（QA-009）。銀行がマスターに無ければ、支店は未登録でも不明
        cd, cs = num(k["Kaiin_BankCode%d" % n]), num(k["Kaiin_BankShitenCode%d" % n])
        known = next((r["BCD_FullName"] for (c, _), r in self.bank.items() if c == str(cd)), None)
        name = b["BCD_FullName"] if b else known or ("＊銀行不明＊" if cd else "")
        shiten = b["BCD_NameShiten"] if b else "＊支店不明＊" if cs or (cd and known is None) else ""
        return (name, shiten, kt, k["Kaiin_BankKozaNo%d" % n])

    def yotei(self, k, year):
        """予定通知書の明細 [(会費 ID, 名称, 支払方法, [12 か月。None は空欄])]。無ければ None"""
        idk = int(k["ID_Kaiin"])
        p = self.period(k, year)
        rows_kk = [r for r in self.kk if int(r["ID_Kaiin"]) == idk and int(r["ID_Kaihi"]) in self.kaihi]
        ch = [c for c in self.chosei if int(c["ID_Kaiin"]) == idk]
        def has_ch(kid, m):
            return any(int(c["ID_Kaihi"]) == kid and date(c["KCS_DateYM"]).year == year and date(c["KCS_DateYM"]).month == m for c in ch)
        det = []
        if any(p):
            for r in rows_kk:
                kid = int(r["ID_Kaihi"])
                kh = self.kaihi[kid]
                vals = []
                for m in range(1, 13):
                    if not p[m - 1]:
                        vals.append(None)
                    elif has_ch(kid, m):
                        vals.append(0)
                    else:
                        vals.append(num(kh["Kaihi_GetsugakuCost%d" % m]))
                # 支払方法は行ごとのもの（アプリは会費ごとに最初の行のものを使う。QA-002）
                det.append([kid, kh["Kaihi_Name"], int(r["KaihiShiharai"]), vals])
        # 調整額は、日付ごと（登録の順に最初に現れた日付の順）にまとめて、同じ会費の最初の行へ足す
        order = []
        for c in ch:
            d = date(c["KCS_DateYM"])
            if d not in order:
                order.append(d)
        for d in order:
            if d.year != year:
                continue
            for c in [c for c in ch if date(c["KCS_DateYM"]) == d]:
                kid = int(c["ID_Kaihi"])
                row = next((x for x in det if x[0] == kid), None)
                if row is None:
                    row = [kid, self.kaihi_name(kid), int(c["KCS_Shiharai"]), [0 if q else None for q in p]]
                    det.append(row)
                v = row[3][d.month - 1]
                row[3][d.month - 1] = (v or 0) + num(c["KCS_Cost"])
        return det or None

    def meisai(self, k, year):
        """徴収明細書のシート {支払方法: [(会費 ID, 名称, [12 か月])]}（並びは支払方法の番号順）"""
        idk = int(k["ID_Kaiin"])
        p = self.period(k, year)
        sheets = {}
        for h in sorted(self.hiki, key=lambda r: int(r["ID_Hikiotoshi"])):
            if int(h["ID_Kaiin"]) != idk:
                continue
            d = date(h["Hiki_DateYM"])
            if d is None or d.year != year:
                continue
            s = int(h["Hiki_Shiharai"])
            if s not in (1, 2, 3, 9):
                continue
            det = sheets.setdefault(s, [])
            kid = int(h["ID_Kaihi"])
            row = next((x for x in det if x[0] == kid), None)
            if row is None:
                row = [kid, self.kaihi_name(kid), [0 if q else None for q in p]]
                det.append(row)
            v = row[2][d.month - 1]
            row[2][d.month - 1] = (v or 0) + num(h["Hiki_Cost"])
        return dict(sorted(sheets.items()))


# ---- Excel を読む ----
def xls_load(path):
    sys.path.insert(0, SRC_TEST)
    import xlsdump
    return xlsdump.load(path)


MONTH_COLS = "BCDEFGHIJKLM"


def blank(v):
    return v is None or (isinstance(v, str) and v.strip(" 　") == "")


def cellnum(v):
    if blank(v):
        return None
    return int(round(float(v)))


def check_nenkan(ck, label, sh, kind, k, db, year, det, today, shiharai=None):
    """1 シートを照らす。kind は yotei / meisai。det は Db.yotei / Db.meisai の 1 シート分"""
    first = 12 if kind == "yotei" else 16
    ind = "　" if kind == "yotei" else "　　　"
    exp_at = [ind + x for x in db.atesaki(k)]
    act_at = [sh.value("A%d" % r) or "" for r in range(2, 7)]
    ck.check(label + " 宛先 5 行", [x.rstrip() for x in exp_at], [str(x).rstrip() for x in act_at])
    ck.check(label + " 会員コード N5", "　" + db.code(k), sh.value("N5"))
    dt = today.strftime("%Y年%m月%d日") + ("発行" if kind == "yotei" else "")
    ck.check(label + " 発行日 M6", dt, sh.value("M6"))
    ytxt = ("%d年分" % year) if kind == "yotei" else ("明細書作成対象期間　　　　%d年分" % year)
    ck.check(label + " 対象年", ytxt, sh.value("A10" if kind == "yotei" else "A13"))
    n = len(det)
    extra = max(0, n - 23)
    rt = first + 23 + extra
    ck.check(label + " 【合計】の位置", "【合計】", sh.value("A%d" % rt))
    act_rows = []
    for r in range(first, rt):
        nm = sh.value("A%d" % r)
        if blank(nm) and all(blank(sh.value("%s%d" % (c, r))) for c in MONTH_COLS):
            continue
        act_rows.append((nm, [cellnum(sh.value("%s%d" % (c, r))) for c in MONTH_COLS], cellnum(sh.value("N%d" % r)),
                         cellnum(sh.value("O%d" % r)) if kind == "yotei" else None))
    exp_rows = []
    for d in det:
        vals = d[3] if kind == "yotei" else d[2]
        bank = None
        if kind == "yotei" and d[2] in (1, 2, 3, 9):
            bank = d[2]
        exp_rows.append((d[1], vals, sum(v for v in vals if v is not None), bank))
    ck.check(label + " 明細（会費名・12 か月・合計・扱銀行）", exp_rows, act_rows)
    # 合計の行
    mt = []
    for i in range(12):
        vs = [r[1][i] for r in exp_rows if r[1][i] is not None]
        mt.append(sum(vs) if vs else None)
    ck.check(label + " 【合計】の 12 か月", mt, [cellnum(sh.value("%s%d" % (c, rt))) for c in MONTH_COLS])
    total = sum(r[2] for r in exp_rows)
    ck.check(label + " 【合計】の合計 N", total, cellnum(sh.value("N%d" % rt)))
    nen = ("M%d" % (39 + extra)) if kind == "yotei" else ("L%d" % (43 + extra))
    ck.check(label + " 年間金額 " + nen, total, cellnum(sh.value(nen)))
    ck.check(label + " 年間金額の式", "=N%d" % rt, sh.formula(nen))
    ck.check(label + " 合計の式", "=SUM(N%d:N%d)" % (first, rt - 1), sh.formula("N%d" % rt))
    pa = ("$A$1:$O$%d" % (48 + extra)) if kind == "yotei" else ("$A$1:$N$%d" % (52 + extra))
    ck.check(label + " 印刷範囲", pa, sh.print_area)
    ck.check(label + " #### や誤りの値", [], [a for a, c in sh.cells.items() if "##" in str(c.get("t", "")) or str(c.get("t", "")).startswith("#")])
    ck.check(label + " 明細の行が隠れていない", [], [r for r in range(first, rt + 1) if r in sh.hidden_rows])
    # 銀行
    if kind == "yotei":
        lines = []
        for s in (1, 2, 3):
            if any(d[2] == s for d in det):
                b = db.koza(k, s)
                lines.append("扱銀行　%d. %s 　　 　%s　　%s　%s" % (s, b[0], b[1], b[2], b[3]))
        if any(d[2] == 9 for d in det):
            lines.append("扱銀行　9. 現金")
        act = [sh.value("A%d" % (37 + extra + i)) for i in range(len(lines) + 1)]
        ck.check(label + " 扱銀行の行", lines + [None], [None if blank(x) else x for x in act])
    else:
        if shiharai in (1, 2, 3):
            b = db.koza(k, shiharai)
            ck.check(label + " 引落銀行・支店 J8・J9", ["　" + b[0], "　" + b[1]], [sh.value("J8"), sh.value("J9")])
        else:
            ck.check(label + " 現金のシートの銀行は空", [True, True], [blank(sh.value("J8")), blank(sh.value("J9"))])
    return total


def expected_csv(sett, name):
    with open(os.path.join(QA, "testdata", "expected", sett, name), encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))
