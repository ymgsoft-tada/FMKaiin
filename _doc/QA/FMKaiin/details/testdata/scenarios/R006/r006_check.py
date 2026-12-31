"""R006 会費月別内訳・R007 年会費内訳書・R008/R009 会費種別一覧表・R010 年間会費徴収予定通知書の PDF を、
DB（会員・会費設定・調整・引落・会費・医療機関・銀行）と期待値の CSV に照らす部品。シナリオの check.py から使う。

使い方: python <シナリオ>.check.py <作業フォルダー>
  Python には PyMuPDF が要る（../../tools/pdf_rep.py の先頭）。ほかの場所から動かすときは、環境変数 QA_TOOLS に testdata/tools の場所を入れる。
  DB は、作業フォルダーの Data.db を QaJet.exe（../F020/QaJet.cs）で読む。QaJet.exe は <作業フォルダー>/../_driver に無ければ、
  環境変数 CSC の csc.exe でコンパイルする。

PDF ごとの出力条件は、シナリオの実行の記録（result/result.log）から読む。PDF を保存する前に、条件の欄の値を show-value で出しておく
（F013: iTaishoYM.Value・iKaiinFrom.SelectedValue・iKaiinTo.SelectedValue・iZaisekiFrom.SelectedIndex・iZaisekiTo.SelectedIndex・
iUchiwakeFrom.SelectedIndex。F014 は iTaishoYear.Value。F015: iTypeKaihiFrom.SelectedIndex・iTypeKaihiTo.SelectedIndex・
iKaihiFrom.SelectedValue・iKaihiTo.SelectedValue・iFlgBankList.Checked・iFlgHidden.Checked。F016 は F013 の月別会費内訳の代わりに
iIryoFrom.SelectedValue・iIryoTo.SelectedValue。どれも repInfo.MaxPage）。

「正しい」とする動き（期待値の決め方）:
  ・会員・会費・医療機関の範囲: コードで比べる（逆なら入れ替える）。片側だけなら片側だけで絞る。空の欄は絞らない
  ・在籍区分・会費区分: 一覧の位置 = 値（0 は空の行）。空の行は絞らない。逆なら入れ替える
  ・R006: その月の引落データの行を、会員ごと・会費コードの順に出す。合計 = 行の和。行の無い会員は出さない
  ・R007・R010: 会費設定の会費ごとに、調整のある月は調整の金額（会費の最初の行だけ）、無い月は在籍の月だけ月額。
    在籍の月 = 入会年月以後、かつ（在籍区分が退会で退会日があるとき）退会年月以前。会費設定に無い会費の調整は 1 行にまとめて足す
    （product-model.md の「会費の計算の決まり」の表。同じ会費を 2 行持つ会員は要確認 ①）。R010 は基準の月から後だけを出す
  ・R008・R009: 会費区分ごと・会費コードの順。月額 0 と空は空欄（帳票の作り）。検索時表示区分が「表示しない」の会費は、指定したときだけ
  ・宛先: 文書送付先が自宅なら会員の住所、施設なら医療機関の住所。郵便番号は会員のもの（QA-033 の動き。要確認）
"""
import csv
import math
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.join(HERE, "..", "..", "tools"), os.environ.get("QA_TOOLS", ""), HERE):
    sys.path.insert(0, p)
import pdf_rep  # noqa: E402

PW = "ymg884"  # AppConst.AppDBPassword
FORMS = {"FormOutKaihiUchiwakeMonth2": "R006", "FormOutKaihiUchiwakeYear2": "R007", "FormOutKaihiList2": "R008", "FormOutKaihiYoteiYear2": "R010"}
REPS = {"R006": "04_KaihiUchiwakeMonth", "R007": "05_KaihiUchiwakeYear", "R008": "06_KaihiList", "R009": "07_KaihiListBank", "R010": "10_KaihiYoteiYear"}
LINES = {"R006": 17, "R007": 17, "R008": 14, "R009": 14, "R010": 15}
KOZA = {0: "", 1: "普通", 2: "当座"}
KTYPE = {0: "", 1: "医師会会費", 2: "医会等会費", 3: "グループ会費"}
WAREKI = [((2019, 5, 1), "令和", 2018), ((1989, 1, 8), "平成", 1988), ((1926, 12, 25), "昭和", 1925), ((1912, 7, 30), "大正", 1911), ((1868, 1, 1), "明治", 1867)]


def nz(s):
    return "" if s in (None, "NULL") else s


def i0(s):
    s = nz(s)
    return int(float(s)) if s != "" else 0


def money(v, zero=True):
    """帳票の金額の形。zero=False は「#,###」（0 は空）。"""
    if v is None:
        return ""
    if v == 0 and not zero:
        return ""
    return "{:,}".format(int(v))


def ymi(d):
    """'yyyy/MM/dd ...' → yyyy*100+MM。空は None。"""
    d = nz(d)
    return int(d[:4]) * 100 + int(d[5:7]) if d else None


def wareki_ym(y, m):
    for (a, b, c), name, base in WAREKI:
        if (y, m, 1) >= (a, b, c) or (y, m) == (a, b):
            return "%s%02d年%02d月" % (name, y - base, m)
    return "%d年%02d月" % (y, m)


def find_qajet():
    cands = [os.path.join(HERE, "..", "F020", "QaJet.cs"), os.path.join(os.environ.get("QA_TOOLS", ""), "..", "scenarios", "F020", "QaJet.cs"), os.path.join(HERE, "QaJet.cs")]
    return [c for c in cands if os.path.exists(c)][0]


def name_diff(want, got):
    w, g = pdf_rep.norm(want), pdf_rep.norm(got)
    if w == g:
        return None
    if w.replace("\U00020bb7", "") == g:
        return "QA-028"
    if g.endswith("…") and w.startswith(g[:-1]):
        return "切れ"
    return "違う"


class Checker:
    def __init__(self, work, dataset=None, expected_dir=None):
        self.work, self.ng, self.oks, self.notes = work, 0, 0, []
        self.dataset = dataset
        self.rep = os.path.join(work, "system", "report", "Kaihi.rep")
        self.load_db()
        self.exp_kaiin, self.exp_pages, self.exp_yotei, self.exp_pyear = {}, {}, {}, {}
        if dataset:
            exp = expected_dir or os.path.join(HERE, "..", "..", "expected", dataset)
            if not os.path.isdir(exp):
                exp = os.path.join(os.environ.get("QA_TOOLS", ""), "..", "expected", dataset)
            rd = lambda n: csv.DictReader(open(os.path.join(exp, n), encoding="utf-8-sig"))
            for r in rd("hikiotoshi_kaiin.csv"):
                self.exp_kaiin.setdefault(r["月度"], {})[int(r["会員コード"])] = int(r["合計"])
            for r in rd("pages.csv"):
                self.exp_pages.setdefault(r["月度"], {})[int(r["会員コード"])] = int(r["会費月別内訳"])
            for r in rd("yotei_year.csv"):
                self.exp_yotei.setdefault(int(r["年"]), {})[int(r["会員コード"])] = ([int(r["%d月" % m]) for m in range(1, 13)], int(r["帳票の年額"]), int(r["Excelの年額"]))
            for r in rd("pages_year.csv"):
                self.exp_pyear.setdefault(int(r["年"]), {})[int(r["会員コード"])] = (int(r["年会費内訳書"]), int(r["年間会費徴収予定表"]))
        self.cond = self.conditions()
        self.parsed = {}

    # ---- DB
    def dump(self, table, sql=None):
        drv = os.path.join(self.work, "..", "_driver")
        jet = os.path.join(drv, "QaJet.exe")
        if not os.path.exists(jet):
            csc = os.environ.get("CSC", r"C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe")
            subprocess.run([csc, "-nologo", "-nowarn:8012", "-platform:x86", "-target:exe", "-out:" + jet, "-r:System.Data.dll", find_qajet()], check=True)
        out = os.path.join(self.work, "_db", table + ".tsv")
        os.makedirs(os.path.dirname(out), exist_ok=True)
        subprocess.run([os.path.join(drv, "QaHidden.exe"), jet, "dump", os.path.join(self.work, "Data.db"), PW, out,
                        sql or "SELECT * FROM %s ORDER BY ID_Auto" % table], check=True)
        with open(out, encoding="utf-8") as f:
            rows = [line.rstrip("\n").split("\t") for line in f]
        return [dict(zip(rows[0], r)) for r in rows[1:]]

    def load_db(self):
        self.kaiin = {int(r["ID_Kaiin"]): r for r in self.dump("t_kaiin")}
        self.kaihi = {int(r["ID_Kaihi"]): r for r in self.dump("t_kaihi")}
        self.kk = self.dump("t_kaiin_kaihi")
        self.chosei = self.dump("t_kaiin_chosei")
        self.iryo = {int(r["ID_Iryokikan"]): r for r in self.dump("t_iryokikan")}
        self.bank = {(int(r["BCD_Code"]), int(r["BCD_CodeShiten"])): r for r in self.dump("t_bank_code") if r["BCD_Code"] != "NULL" and r["BCD_CodeShiten"] != "NULL"}
        self.basic = self.dump("t_basic")[0]
        self.hiki = self.dump("t_hikiotoshi")
        self.cd2id = {int(r["CD_Kaiin"]): i for i, r in self.kaiin.items()}

    def check(self, label, expected, actual):
        if expected == actual:
            self.oks += 1
            print("ok " + label)
        else:
            self.ng += 1
            print("NG " + label + " 期待 " + repr(expected)[:1500] + " / 実際 " + repr(actual)[:1500])

    def note(self, label, items):
        """合否に数えない控え（要確認や、既知の番号の動き）。"""
        if items:
            print("note " + label + " : " + repr(items)[:1500])

    # ---- 条件
    def conditions(self):
        cond, cur, form = {}, {}, None
        for line in open(os.path.join(self.work, "result", "result.log"), encoding="utf-8-sig"):
            m = re.match(r"ok \d+ (\S+) ?(.*?)(?:  \[(.*)\])?$", line.rstrip("\n"))
            if not m:
                continue
            cmd, arg, note = m.groups()
            if cmd == "wait" and arg in FORMS:
                if arg != form:
                    cur = {}
                form = arg
            elif cmd == "show-value":
                cur[arg] = (note or "").replace("値: ", "", 1)
            elif cmd == "filedialog" and arg.endswith(".pdf") and form:
                c = dict(cur)
                c["rep"] = FORMS[form]
                if c["rep"] == "R008" and c.get("iFlgBankList.Checked") == "true":
                    c["rep"] = "R009"
                cond[os.path.basename(arg.replace("\\", "/"))[:-4]] = c
        return cond

    # ---- 範囲
    def rng(self, c, a, b, table, codecol):
        f, t = [int(table[int(c[k])][codecol]) if c.get(k) else None for k in (a, b)]
        if f is not None and t is not None and f > t:
            f, t = t, f
        return f, t

    def idx_rng(self, c, a, b):
        f, t = [int(c.get(k) or -1) for k in (a, b)]
        f, t = [x if x > 0 else None for x in (f, t)]
        if f is not None and t is not None and f > t:
            f, t = t, f
        return f, t

    @staticmethod
    def inr(v, r):
        return (r[0] is None or v >= r[0]) and (r[1] is None or v <= r[1])

    def members(self, c, rep):
        kr = self.rng(c, "iKaiinFrom.SelectedValue", "iKaiinTo.SelectedValue", self.kaiin, "CD_Kaiin")
        zr = self.idx_rng(c, "iZaisekiFrom.SelectedIndex", "iZaisekiTo.SelectedIndex")
        out = []
        for k in self.kaiin.values():
            if not self.inr(int(k["CD_Kaiin"]), kr) or not self.inr(i0(k["Kaiin_TypeZaiseki"]), zr):
                continue
            if rep in ("R006", "R007"):
                u = int(c.get("iUchiwakeFrom.SelectedIndex") or -1)
                if u in (1, 2) and (k["Kaiin_KaihiUchiwake"] == "True") != (u == 1):
                    continue
            if rep == "R010":
                ir = self.rng(c, "iIryoFrom.SelectedValue", "iIryoTo.SelectedValue", self.iryo, "IRK_Code")
                if ir != (None, None):
                    ik = self.iryo.get(i0(k["ID_Iryokikan"]))
                    if ik is None or not self.inr(int(ik["IRK_Code"]), ir):
                        continue
            out.append(k)
        return sorted(out, key=lambda k: int(k["CD_Kaiin"]))

    # ---- 会費の計算（R007・R010）
    def kaihi_rows(self, k, year):
        """会員の年間の行: [(会費名, [12 か月の額 or None], 支払方法, 備考)]。None は在籍の外（R010 では 0 と出る）。"""
        kid = int(k["ID_Kaiin"])
        nyu, tai = ymi(k["Kaiin_DateNyukai"]), ymi(k["Kaiin_DateTaikai"])
        taikai = i0(k["Kaiin_TypeZaiseki"]) == 3 and tai is not None
        inper = lambda m: (nyu is None or year * 100 + m >= nyu) and (not taikai or year * 100 + m <= tai)
        ch = {}
        first_pay = {}
        chs = [r for r in self.chosei if int(r["ID_Kaiin"]) == kid and r["KCS_DateYM"][:4] == str(year)]
        chs.sort(key=lambda r: (int(self.kaihi[int(r["ID_Kaihi"])]["CD_Kaihi"]) if int(r["ID_Kaihi"]) in self.kaihi else 10 ** 9, r["KCS_DateYM"]))
        for r in chs:
            key = (int(r["ID_Kaihi"]), int(r["KCS_DateYM"][5:7]))
            ch[key] = ch.get(key, 0) + int(float(r["KCS_Cost"]))
        sets = [r for r in self.kk if int(r["ID_Kaiin"]) == kid and int(r["ID_Kaihi"]) in self.kaihi]
        pay = {}
        for r in sets:
            pay.setdefault(int(r["ID_Kaihi"]), i0(r["KaihiShiharai"]))
        sets.sort(key=lambda r: int(self.kaihi[int(r["ID_Kaihi"])]["CD_Kaihi"]))
        rows, seen = [], set()
        for r in sets:
            hid = int(r["ID_Kaihi"])
            h = self.kaihi[hid]
            first = hid not in seen
            seen.add(hid)
            ms = []
            for m in range(1, 13):
                if (hid, m) in ch:
                    ms.append(ch[(hid, m)] if first else 0)
                elif inper(m):
                    ms.append(i0(h["Kaihi_GetsugakuCost%d" % m]))
                else:
                    ms.append(None)
            rows.append((nz(h["Kaihi_Name"]), ms, pay[hid], nz(h["Kaihi_Biko"]), True))
        extra = {}
        for r in chs:
            hid = int(r["ID_Kaihi"])
            if hid in seen:
                continue
            if hid not in extra:
                h = self.kaihi.get(hid)
                extra[hid] = [nz(h["Kaihi_Name"]) if h else "＊会費不明＊", [0] * 12, i0(r["KCS_Shiharai"]), "", False]
                rows.append(extra[hid])
            extra[hid][1][int(r["KCS_DateYM"][5:7]) - 1] += int(float(r["KCS_Cost"]))
        return [tuple(x) for x in rows]

    # ---- 宛先と口座（R006・R007・R010 で同じ）
    def address(self, k):
        ik = self.iryo.get(i0(k["ID_Iryokikan"]))
        kikan = nz(ik["IRK_Name"]) if ik else ""
        if k["Kaiin_BunshoSofusaki"] == "False":
            a1, a2 = nz(k["Kaiin_Addr1"]), nz(k["Kaiin_Addr2"])
        else:
            a1, a2 = (nz(ik["IRK_Addr1"]), nz(ik["IRK_Addr2"])) if ik else ("", "")
        return {"FldPost": "〒" + nz(k["Kaiin_Post"]), "FldAddr1": a1, "FldAddr2": a2, "FldNameKikan": kikan,
                "FldName": nz(k["Kaiin_Name"]) + "　様", "FldCode": "%06d" % int(k["CD_Kaiin"])}

    def bank_names(self, code, shiten):
        """マスターに無い銀行・支店の名称（QA-009）。支店だけが無いときは銀行名と印、銀行が無いときは両方に印。未登録（空か 0）は空"""
        code, shiten = i0(code), i0(shiten)
        name = next((r["BCD_FullName"] for (c, s), r in sorted(self.bank.items()) if c == code), None)
        if name is None and code:
            return "＊銀行不明＊", "＊支店不明＊"
        return name or "", "＊支店不明＊" if shiten else ""

    def banks(self, k, pays):
        want, qa009 = {}, []
        for n in (1, 2, 3):
            vals = ["", "", "", ""]
            if n in pays:
                b = self.bank.get((i0(k["Kaiin_BankCode%d" % n]), i0(k["Kaiin_BankShitenCode%d" % n])))
                if b:
                    no = nz(k["Kaiin_BankKozaNo%d" % n])
                    vals = [b["BCD_FullName"], b["BCD_NameShiten"], KOZA.get(i0(k["Kaiin_BankKozaType%d" % n]), ""), no.zfill(7) if no else ""]
                elif nz(k["Kaiin_BankCode%d" % n]) or nz(k["Kaiin_BankKozaNo%d" % n]):
                    no = nz(k["Kaiin_BankKozaNo%d" % n])
                    vals = [*self.bank_names(k["Kaiin_BankCode%d" % n], k["Kaiin_BankShitenCode%d" % n]), KOZA.get(i0(k["Kaiin_BankKozaType%d" % n]), ""), no.zfill(7) if no else ""]
            want.update({"FldBankName%d" % n: vals[0], "FldBankShitenName%d" % n: vals[1], "FldBankType%d" % n: vals[2], "FldBankNo%d" % n: vals[3]})
        want["FldBankName4"] = "現金" if 9 in pays else ""
        return want, qa009

    # ---- 会員ごとの帳票（R006・R007・R010）の読み取り
    def by_member(self, name, pages, rep):
        mem, order, bad = {}, [], []
        for no, p in enumerate(pages, 1):
            f = {kk: pdf_rep.norm(v) for kk, v in p.fields.items()}
            code = f.get("FldCode", "")
            if code not in mem:
                mem[code] = {"pages": [], "rows": []}
                order.append(code)
            mem[code]["pages"].append((no, f, p))
            for r in p.rows:
                if any(v.strip() for v in r.values()):
                    mem[code]["rows"].append({kk: pdf_rep.norm(v) for kk, v in r.items()})
        return mem, order

    def common_member(self, name, rep, k, mm, want_rows_n, pays, title, exp_pages=None):
        bad, notes = [], []
        n_pages = math.ceil(want_rows_n / LINES[rep]) if want_rows_n else 0
        cd = int(k["CD_Kaiin"])
        if len(mm["pages"]) != n_pages:
            bad.append((cd, "ページ数", len(mm["pages"]), n_pages))
        if exp_pages is not None and exp_pages != n_pages:
            bad.append((cd, "ページ数が期待値の CSV と違う", n_pages, exp_pages))
        addr = self.address(k)
        bk, qa009 = self.banks(k, pays)
        for i, (no, f, p) in enumerate(mm["pages"], 1):
            want_page = "" if len(mm["pages"]) == 1 else "%d/%d" % (i, len(mm["pages"]))
            if f.get("FldPage", "") != want_page:
                bad.append((cd, no, "ページ番号", f.get("FldPage"), want_page))
            if f.get("FldTitle", "") != pdf_rep.norm(title):
                bad.append((cd, no, "題", f.get("FldTitle"), title))
            for kk, v in addr.items():
                nd = name_diff(v, f.get(kk, ""))
                if nd:
                    (notes if nd != "違う" else bad).append((cd, no, kk, nd, f.get(kk, ""), v))
            for kk, v in bk.items():
                if f.get(kk, "") != pdf_rep.norm(v):
                    if kk.startswith("FldBankShitenName") and f.get(kk, "") == pdf_rep.norm(v) + f.get(kk.replace("ShitenName", "Type") + "_raw", pdf_rep.norm(bk.get(kk.replace("ShitenName", "Type"), ""))):
                        # 長い支店名を縮めて出すと、右の種別の字と間が無くなり、読み取りで 1 つにつながる（目視では重ならない）
                        notes.append((cd, no, kk, "種別とつながって読める"))
                    elif kk.startswith("FldBankType") and f.get(kk, "") == "" and f.get(kk.replace("Type", "ShitenName"), "").endswith(pdf_rep.norm(v)) and v:
                        pass
                    else:
                        bad.append((cd, no, kk, f.get(kk, ""), v))
            if f.get("FldCompanyName") != pdf_rep.norm(self.basic.get("BAS_Name", "")):
                bad.append((cd, no, "会社名", f.get("FldCompanyName")))
            for o in p.outside:
                notes.append((cd, no, "はみ出し") + tuple(o))
        return bad, notes, qa009

    # ---- R006
    def read_R006(self, name, c):
        pages = pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), self.rep, REPS["R006"])
        ymd = c["iTaishoYM.Value"][:7]
        y, m = int(ymd[:4]), int(ymd[5:7])
        mem, order = self.by_member(name, pages, "R006")
        want_codes, bad, notes, qa009, totals = [], [], [], [], {}
        title = wareki_ym(y, m) + "　会費内訳"
        for k in self.members(c, "R006"):
            kid = int(k["ID_Kaiin"])
            hs = [h for h in self.hiki if int(h["ID_Kaiin"]) == kid and h["Hiki_DateYM"][:7] == ymd]
            if not hs:
                continue
            code = "%06d" % int(k["CD_Kaiin"])
            want_codes.append(code)
            if code not in mem:
                continue
            hs.sort(key=lambda h: (int(self.kaihi[int(h["ID_Kaihi"])]["CD_Kaihi"]) if int(h["ID_Kaihi"]) in self.kaihi else 10 ** 9))
            # 会費マスターに無い会費は、名前を「＊会費不明＊」にして最後に出す（QA-118）
            want = [(pdf_rep.norm(nz(self.kaihi[int(h["ID_Kaihi"])]["Kaihi_Name"])) if int(h["ID_Kaihi"]) in self.kaihi else pdf_rep.norm("＊会費不明＊"),
                     money(int(float(h["Hiki_Cost"]))), str(i0(h["Hiki_Shiharai"])), pdf_rep.norm(nz(self.kaihi.get(int(h["ID_Kaihi"]), {}).get("Kaihi_Biko", "")))) for h in hs]
            got = [(r["FldKaihiName"], r["FldCost"], r["FldBankIdx"], r["FldBiko"]) for r in mem[code]["rows"]]
            self.cmp_rows(name, code, want, got, bad, notes)
            tot = sum(int(float(h["Hiki_Cost"])) for h in hs)
            totals[int(k["CD_Kaiin"])] = tot
            for no, f, p in mem[code]["pages"]:
                if f.get("FldCostTotal") != money(tot):
                    bad.append((code, no, "当月会費合計", f.get("FldCostTotal"), money(tot)))
            ep = self.exp_pages.get(ymd, {}).get(int(k["CD_Kaiin"])) if self.dataset else None
            b, n, q = self.common_member(name, "R006", k, mem[code], len(hs), {i0(h["Hiki_Shiharai"]) for h in hs}, title, ep)
            bad += b
            notes += n
            qa009 += q
            if self.dataset and ymd in self.exp_kaiin:
                e = self.exp_kaiin[ymd].get(int(k["CD_Kaiin"]))
                if e != tot:
                    bad.append((code, "会員の合計が期待値の CSV と違う", tot, e))
        self.check(name + ": 会員の並び（コード順）・出る会員 ＝ 条件に合い、その月の引落がある会員", want_codes, order)
        self.check(name + ": 明細・合計・宛先・口座・ページ番号 ＝ DB", [], bad)
        self.note(name + ": 名前の切れ・QA-028・はみ出し", notes)
        self.note(name + ": QA-009（口座の銀行がマスターに無く、口座の欄が空）", qa009)
        if "repInfo.MaxPage" in c:
            self.check(name + ": ページ数がプレビューと同じ", int(c["repInfo.MaxPage"]), len(pages))
        self.parsed[name] = {"totals": totals, "pages": len(pages)}

    def cmp_rows(self, name, code, want, got, bad, notes):
        if len(want) != len(got):
            bad.append((code, "行の数", len(got), len(want), got[:3]))
            return
        for w, g in zip(want, got):
            nd = name_diff(w[0], g[0])
            if nd == "違う" or w[1:] != g[1:] and not (len(w) > 3 and w[1:-1] == g[1:-1] and name_diff(w[-1], g[-1]) in ("切れ", "QA-028")):
                bad.append((code, "行", g, w))
            elif nd:
                notes.append((code, "会費名", nd, g[0]))
            if len(w) > 3 and name_diff(w[-1], g[-1]) in ("切れ", "QA-028"):
                notes.append((code, "備考", name_diff(w[-1], g[-1]), g[-1]))

    # ---- R007
    def read_R007(self, name, c):
        pages = pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), self.rep, REPS["R007"])
        y = int(c["iTaishoYear.Value"][:4])
        mem, order = self.by_member(name, pages, "R007")
        want_codes, bad, notes, qa009, totals, noname = [], [], [], [], {}, []
        title = wareki_ym(y, 12)[:-3] + "分　会費内訳"
        for k in self.members(c, "R007"):
            rows = self.kaihi_rows(k, y)
            if not rows:
                continue
            code = "%06d" % int(k["CD_Kaiin"])
            want_codes.append(code)
            if code not in mem:
                continue
            want = [(pdf_rep.norm(r[0]), money(sum(x or 0 for x in r[1])), str(r[2]), pdf_rep.norm(r[3])) for r in rows]
            got = [(g["FldKaihiName"], g["FldCost"], g["FldBankIdx"], g["FldBiko"]) for g in mem[code]["rows"]]
            self.cmp_rows(name, code, want, got, bad, notes)
            noname += [(code,) + g for g in got if g[0] == "" and any(g[1:])]
            tot = sum(sum(x or 0 for x in r[1]) for r in rows)
            totals[int(k["CD_Kaiin"])] = tot
            for no, f, p in mem[code]["pages"]:
                if f.get("FldCostTotal") != money(tot):
                    bad.append((code, no, "会費年間合計", f.get("FldCostTotal"), money(tot)))
            ep = self.exp_pyear.get(y, {}).get(int(k["CD_Kaiin"]), (None,))[0] if self.dataset else None
            b, n, q = self.common_member(name, "R007", k, mem[code], len(rows), {r[2] for r in rows}, title, ep)
            bad += b
            notes += n
            qa009 += q
            if self.dataset and y in self.exp_yotei:
                e = self.exp_yotei[y].get(int(k["CD_Kaiin"]))
                if e is None or e[1] != tot:
                    bad.append((code, "年額が期待値の CSV（帳票の年額）と違う", tot, e and e[1]))
        self.check(name + ": 会員の並び（コード順）・出る会員 ＝ 条件に合い、会費設定か対象年の調整がある会員", want_codes, order)
        self.check(name + ": 明細・年間合計・宛先・口座・ページ番号 ＝ DB と期待値", [], bad)
        self.check(name + ": 会費名の無い行が無い（あれば QA-121）", [], noname)
        self.note(name + ": 名前の切れ・QA-028・はみ出し", notes)
        self.note(name + ": QA-009", qa009)
        if "repInfo.MaxPage" in c:
            self.check(name + ": ページ数がプレビューと同じ", int(c["repInfo.MaxPage"]), len(pages))
        self.parsed[name] = {"totals": totals, "pages": len(pages)}

    # ---- R010
    def read_R010(self, name, c):
        pages = pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), self.rep, REPS["R010"])
        ymd = c["iTaishoYM.Value"][:7]
        y, base = int(ymd[:4]), int(ymd[5:7])
        mem, order = self.by_member(name, pages, "R010")
        want_codes, bad, notes, blank0, qa009, totals, noname = [], [], [], [], [], {}, []
        for k in self.members(c, "R010"):
            rows = self.kaihi_rows(k, y)
            if not rows:
                continue
            code = "%06d" % int(k["CD_Kaiin"])
            want_codes.append(code)
            if code not in mem:
                continue
            want, colsum = [], [0] * 12
            for r in rows:
                ms = []
                for m in range(1, 13):
                    v = r[1][m - 1]
                    if m < base:
                        ms.append(money(v, zero=False) if False else "")
                    else:
                        ms.append(money(v or 0))
                        colsum[m - 1] += v or 0
                want.append((pdf_rep.norm(r[0]),) + tuple(ms) + (money(sum((r[1][m - 1] or 0) for m in range(base, 13))), str(r[2])))
            got = [(g["FldKaihiName"],) + tuple(g["FldCost%d" % m] for m in range(1, 13)) + (g["FldCostRowTotal"], g["FldBankIdx"]) for g in mem[code]["rows"]]
            self.cmp_rows(name, code, want, got, bad, notes)
            noname += [(code,) + g for g in got if g[0] == "" and any(g[1:])]
            tot = sum(colsum)
            totals[int(k["CD_Kaiin"])] = (tot, colsum)
            for no, f, p in mem[code]["pages"]:
                for m in range(1, 13):
                    g = f.get("FldCostColTotal%d" % m, "")
                    w = "" if m < base else money(colsum[m - 1])
                    if g != w:
                        if g == "" and w == "0":
                            blank0.append((code, no, "%d月" % m))
                        else:
                            bad.append((code, no, "%d月の合計" % m, g, w))
                if f.get("FldCostTotal") != money(tot) or f.get("FldCostTotalDisp") != money(tot) + "円":
                    bad.append((code, no, "年間合計", f.get("FldCostTotal"), f.get("FldCostTotalDisp"), money(tot)))
                if f.get("FldDateYear") != "%d年分" % y:
                    bad.append((code, no, "年", f.get("FldDateYear")))
            ep = self.exp_pyear.get(y, {}).get(int(k["CD_Kaiin"]), (None, None))[1] if self.dataset else None
            b, n, q = self.common_member(name, "R010", k, mem[code], len(rows), {r[2] for r in rows}, "年間会費徴収予定通知書", ep)
            bad += [x for x in b if x[2:3] != ("題",)]
            notes += n
            qa009 += q
            if self.dataset and y in self.exp_yotei:
                e = self.exp_yotei[y].get(int(k["CD_Kaiin"]))
                if e is None or [e[0][m - 1] for m in range(base, 13)] != colsum[base - 1:]:
                    bad.append((code, "月の額が期待値の CSV と違う", colsum[base - 1:], e and e[0][base - 1:]))
        self.check(name + ": 会員の並び（コード順）・出る会員 ＝ 条件に合い、会費設定か対象年の調整がある会員", want_codes, order)
        self.check(name + ": 明細（月・行の合計）・月の合計・年間合計・宛先・口座・ページ番号 ＝ DB と期待値", [], bad)
        self.note(name + ": 名前の切れ・QA-028・はみ出し", notes)
        self.check(name + ": 月の合計は、行の和が 0 の月も「0」と出る（空欄なら QA-124）", [], blank0[:20])
        self.check(name + ": 会費名の無い行が無い（あれば QA-121）", [], noname)
        self.note(name + ": QA-009", qa009)
        if "repInfo.MaxPage" in c:
            self.check(name + ": ページ数がプレビューと同じ", int(c["repInfo.MaxPage"]), len(pages))
        self.parsed[name] = {"totals": totals, "pages": len(pages)}

    # ---- R008・R009
    def read_list(self, name, c, rep):
        pages = pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), self.rep, REPS[rep])
        tr = self.idx_rng(c, "iTypeKaihiFrom.SelectedIndex", "iTypeKaihiTo.SelectedIndex")
        cr = self.rng(c, "iKaihiFrom.SelectedValue", "iKaihiTo.SelectedValue", self.kaihi, "CD_Kaihi")
        hidden = c.get("iFlgHidden.Checked") == "true"
        ks = [h for h in self.kaihi.values() if self.inr(i0(h["Kaihi_KaihiType"]), tr) and self.inr(int(h["CD_Kaihi"]), cr) and (hidden or h["Kaihi_SearchUsed"] == "True")]
        lost = [(int(h["CD_Kaihi"]), i0(h["Kaihi_KaihiType"])) for h in ks if i0(h["Kaihi_KaihiType"]) not in KTYPE]
        self.check(name + ": 会費区分が 0～3 の外の会費が無い（あれば帳票に出ない）", [], lost)
        want, wtype = [], []
        for t in sorted(KTYPE):
            g = sorted([h for h in ks if i0(h["Kaihi_KaihiType"]) == t], key=lambda h: int(h["CD_Kaihi"]))
            for i, h in enumerate(g):
                cd = int(h["CD_Kaihi"])
                costs = [i0(h["Kaihi_GetsugakuCost%d" % m]) for m in range(1, 13)]
                row = [pdf_rep.norm("%05d %s" % (cd, nz(h["Kaihi_Name"])))] + [money(x, zero=False) for x in costs] + [money(sum(costs), zero=False), "%02d" % i0(h["Kaihi_BankIfax"]) if i0(h["Kaihi_BankIfax"]) else ""]
                if rep == "R009":
                    b = self.bank.get((i0(h["Kaihi_BankCode"]), i0(h["Kaihi_BankCodeShiten"])))
                    if b:
                        row += [pdf_rep.norm("%04d %s" % (i0(h["Kaihi_BankCode"]), b["BCD_FullName"])) if i0(h["Kaihi_BankCode"]) else "",
                                pdf_rep.norm("%03d %s" % (i0(h["Kaihi_BankCodeShiten"]), b["BCD_NameShiten"])) if i0(h["Kaihi_BankCodeShiten"]) else "",
                                pdf_rep.norm("%d %s" % (i0(h["Kaihi_BankKozaType"]), KOZA.get(i0(h["Kaihi_BankKozaType"]), ""))) if i0(h["Kaihi_BankKozaType"]) else "",
                                nz(h["Kaihi_BankKozaNo"]).zfill(7) if nz(h["Kaihi_BankKozaNo"]) else "", pdf_rep.norm(nz(h["Kaihi_BankKozaNameKana"]))]
                    else:
                        bname, sname = self.bank_names(h["Kaihi_BankCode"], h["Kaihi_BankCodeShiten"])
                        row += [pdf_rep.norm("%04d %s" % (i0(h["Kaihi_BankCode"]), bname)) if i0(h["Kaihi_BankCode"]) else "",
                                pdf_rep.norm("%03d %s" % (i0(h["Kaihi_BankCodeShiten"]), sname)) if i0(h["Kaihi_BankCodeShiten"]) else pdf_rep.norm(sname),
                                pdf_rep.norm("%d %s" % (i0(h["Kaihi_BankKozaType"]), KOZA.get(i0(h["Kaihi_BankKozaType"]), ""))) if i0(h["Kaihi_BankKozaType"]) else "",
                                nz(h["Kaihi_BankKozaNo"]).zfill(7) if nz(h["Kaihi_BankKozaNo"]) else "", pdf_rep.norm(nz(h["Kaihi_BankKozaNameKana"]))]
                want.append((cd, t, tuple(row)))
            n = len(g)
            if n:
                wtype += [t] * math.ceil(n / LINES[rep])
        got, gtype, bad, notes = [], [], [], []
        cols = ["FldKaihiName"] + ["FldCost%d" % m for m in range(1, 13)] + ["FldCostTotal", "FldBankIfax"]
        if rep == "R009":
            cols += ["FldBankName", "FldBankNameShiten", "FldBankKozaType", "FldBankKozaNo", "FldBankKozaName"]
        for no, p in enumerate(pages, 1):
            f = {kk: pdf_rep.norm(v) for kk, v in p.fields.items()}
            if f.get("FldPage", "") != ("%d/%d" % (no, len(pages)) if len(pages) > 1 else f.get("FldPage", "")):
                bad.append((no, "ページ番号", f.get("FldPage")))
            t = int(f.get("FldKaihiKbnCode") or -1)
            gtype.append(t)
            if f.get("FldKaihiKbnName", "") != KTYPE.get(t, "?"):
                bad.append((no, "会費区分名", f.get("FldKaihiKbnName")))
            if f.get("FldTitle") != ("会費種別一覧表" if rep == "R008" else "会費種別一覧表（銀行有）"):
                bad.append((no, "題", f.get("FldTitle")))
            if f.get("FldCompanyName") != pdf_rep.norm(self.basic.get("BAS_Name", "")):
                bad.append((no, "会社名", f.get("FldCompanyName")))
            if not re.fullmatch(r"\d{4}/\d\d/\d\d\d\d:\d\d作成", f.get("FldDate", "")):
                bad.append((no, "作成日時", f.get("FldDate")))
            for r in p.rows:
                v = tuple(pdf_rep.norm(r.get(k, "")) for k in cols)
                if any(v):
                    got.append((t, v))
            for o in p.outside:
                notes.append((no, "はみ出し") + tuple(o))
        self.check(name + ": ページごとの会費区分（区分ごとに改ページ、14 行ごと）", wtype, gtype)
        w = [(t, r) for cd, t, r in want]
        cut = []
        if len(w) == len(got):
            for (wt, wr), (gt, gr) in zip(w, got):
                if wt != gt or wr != gr:
                    if wt == gt and name_diff(wr[0], gr[0]) in ("切れ", "QA-028") and wr[1:] == gr[1:]:
                        cut.append(gr[0])
                    elif rep == "R009" and wt == gt and wr[:15] == gr[:15] and all(name_diff(a, b) in (None, "切れ") or sorted(pdf_rep.norm(a)) == sorted(pdf_rep.norm(b)) for a, b in zip(wr[15:], gr[15:])):
                        # 長い銀行名・支店名は 2 行に折り返して出る。読み取りでは字の並びが入れ替わるので、字の集まりで比べる
                        cut.append(gr[15:])
                    else:
                        bad.append(("行", gr, wr))
        else:
            bad.append(("行の数", len(got), len(w)))
        self.check(name + ": 明細（会費名・12 か月・合計・iFAX%s）＝ 会費マスター（%d 件）" % ("・口座" if rep == "R009" else "", len(w)), [], bad[:40])
        self.note(name + ": 名前の切れ", cut)
        self.note(name + ": はみ出し", notes)
        if "repInfo.MaxPage" in c:
            self.check(name + ": ページ数がプレビューと同じ", int(c["repInfo.MaxPage"]), len(pages))
        self.parsed[name] = {"rows": got, "pages": len(pages)}

    def read(self, name):
        c = self.cond[name]
        rep = c["rep"]
        if rep in ("R008", "R009"):
            self.read_list(name, c, rep)
        else:
            getattr(self, "read_" + rep)(name, c)
        self.check_wrap(name)

    def check_wrap(self, name):
        """金額が欄の中で 2 行に折り返していないか。欄ごとの読み取りは行をつなぐので、PDF の語の形で見る
        （「9,999,」「119,999,9」のように、桁区切りの途中で切れた語があれば折り返し）。"""
        import pymupdf
        bad = []
        with pymupdf.open(os.path.join(self.work, "out", name + ".pdf")) as d:
            for no, p in enumerate(d, 1):
                for w in p.get_text("words"):
                    t = w[4]
                    if re.fullmatch(r"-?[\d,]+", t) and "," in t and not re.fullmatch(r"-?\d{1,3}(,\d{3})*", t):
                        bad.append((no, t))
        self.check(name + ": 金額が欄の中で折り返さない（1 行に収まる）", [], bad[:20])

    def all_pdfs(self, only=None):
        for n in self.cond:
            if only is None or n.startswith(only):
                self.read(n)

    # ---- 帳票どうし
    def same(self, a, b, what):
        pa, pb = dict(self.parsed[a]), dict(self.parsed[b])
        self.check("%s ＝ %s（%s）" % (a, b, what), pa, pb)

    def split(self, parts, whole, what="INV-27"):
        t = {}
        for p in parts:
            t.update(self.parsed[p]["totals"])
        self.check("%s の和 ＝ %s（%s）" % ("・".join(parts), whole, what), self.parsed[whole]["totals"], t)

    def inv43(self, r007, r010):
        a = self.parsed[r007]["totals"]
        b = {k: v[0] for k, v in self.parsed[r010]["totals"].items()}
        self.check("%s の年額 ＝ %s（1 月から）の年間合計（INV-43）" % (r007, r010), a, b)

    def finish(self):
        for n in self.notes:
            print("note", n)
        print("ok の数 %d、NG の数 %d" % (self.oks, self.ng))
        if self.ng == 0:
            print("ALL PASSED")
        sys.exit(0 if self.ng == 0 else 1)
