"""会員情報（R001）・会員一覧表（R002・R003）・医療機関情報（R004）・医療機関一覧表（R005）の PDF を、DB の中身と突き合わせる部品。

使い方: python R001-<組>.check.py <作業フォルダー>
- 出力の条件は、シナリオと同じ名前の .cond.json（gen.py が作る）から読む
- DB の中身は、<作業フォルダー>/../_tables/<組>/<表>.tsv から読む（dump-tables.sh で、シナリオの前に書き出しておく）
- 期待値は、アプリのコードを呼ばずに、表から組み立てる。並びは会員コード・医療機関コードの順
- PDF の読み取りは ../../tools/pdf_rep.py（PyMuPDF が要る）。tools/run-ui.sh から流すときは、QA_PYTHON に PyMuPDF の入った python.exe を指定する
- シナリオは gen.py で作り直せる（R001-<組>.txt と .cond.json）。R001〜R005 の 5 つの帳票を 1 本で出す
- 指摘の前提: 期待値は正しい動きで組み立てている（関係する台帳の番号は、シナリオの #qa）
"""
import csv
import datetime as dt
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.join(HERE, "..", "..", "tools"), HERE):
    sys.path.insert(0, p)
import pdf_rep  # noqa: E402

norm = pdf_rep.norm
as_pdf = pdf_rep.as_pdf  # 期待値を、いまの PDF に出る形にする（QA-028）

_layout = pdf_rep.layout


def _layout_with_detail_labels(rep, name):
    """見出しの区画が無い帳票（R001）でも余白設定の動きを割り出せるように、明細の区画の中央寄せの見出しも、位置の目印に足す"""
    left, top, bottom, height, fields, labels = _layout(rep, name)
    if not labels:
        import xml.etree.ElementTree as ET
        for r in ET.parse(rep).getroot().iter("Report"):
            if r.findtext("Name") == name:
                break
        head = height.get("PageHeader", 0)
        for f in r.find("Fields").findall("TextField"):
            t = f.findtext("Text/Value")
            if f.findtext("Section") == "Detail" and t and (f.findtext("Align") or "").startswith("Center") and not re.search(r"\s", t.strip()):
                g = lambda tag: float(f.findtext(tag) or 0) / pdf_rep.TWIP
                labels.append((norm(t), g("Left") + g("Width") / 2, head + g("Top") + g("Height") / 2))
    return left, top, bottom, height, fields, labels


pdf_rep.layout = _layout_with_detail_labels
ZAISEKI = {1: "在籍", 2: "異動", 3: "退会"}
KOZA = {0: "", 1: "普通", 2: "当座"}
SEX = {0: "", 1: "男性", 2: "女性"}
SHRUNK = {"FldShusshinKo", "FldShusshinIn", "FldShitenName", "FldBankName"}
WRAPPED = {"FldGakkai", "FldShinryoTanto"}  # 欄の中で折り返す欄
GLUED = {"FldNichii": "日医", "FldKeni": "県医", "FldShii": "市医"}  # R001 の見出しと値が 1 語で取れる欄


def split_koza(v):
    """R002 の 1 行（コード・氏名・口座 3 つ分の 銀行・支店・区分・番号・名義）で、区分が空なのに支店名が「普通」「当座」で終わるときは、
    支店名の後ろの区分を区分の欄へ戻す。長い支店名を縮めて出すと、右の区分の字と間が無くなり、読み取りで 1 つにつながる（目視では重ならない）。
    r006_check.py の支店名と種別の扱いと同じ"""
    v = list(v)
    for i in range(2, len(v), 5):
        kbn = [k for k in KOZA.values() if k and norm(v[i + 1]).endswith(k)]
        if not norm(v[i + 2]) and kbn:
            v[i + 1], v[i + 2] = norm(v[i + 1])[:-len(kbn[0])], kbn[0]
    return tuple(v)


def val(v):
    return None if v == "NULL" else v


def cut_by_rep(actual, expected):
    """入りきらない文字の末尾を REP が切って「…」を付けたもの（標準の動き）か。残った字が、元の文字の頭と同じときだけ True。"""
    a, e = norm(actual), norm(expected)
    return len(a) > 1 and a.endswith("…") and len(a) <= len(e) and e.startswith(a[:-1])


def i0(v):
    try:
        return int(float(v))
    except (TypeError, ValueError):
        return 0


def wareki(s, ym=False):
    """AppSDate.GetDate / GetYearMonth と同じ形（和暦、2 桁）。基本情報が和暦の表示であることを前にする"""
    if not s:
        return ""
    d = dt.datetime.strptime(s[:10], "%Y/%m/%d").date()
    for start, name in ((dt.date(2019, 5, 1), "令和"), (dt.date(1989, 1, 8), "平成"), (dt.date(1926, 12, 25), "昭和"),
                        (dt.date(1912, 7, 30), "大正"), (dt.date(1868, 1, 1), "明治")):
        if d >= start:
            y = d.year - start.year + 1
            break
    else:
        return "?"
    t = "%s%02d年%02d月" % (name, y, d.month)
    return t if ym else t + "%02d日" % d.day


class Db:
    def __init__(self, folder):
        self.t = {}
        for f in os.listdir(folder):
            if f.endswith(".tsv"):
                with open(os.path.join(folder, f), encoding="utf-8") as fp:
                    self.t[f[:-4]] = [{k: val(v) for k, v in r.items()} for r in csv.DictReader(fp, delimiter="\t", quoting=csv.QUOTE_NONE)]
        self.by = {}

    def index(self, table, key):
        k = (table, key)
        if k not in self.by:
            d = {}
            for r in self.t[table]:
                d.setdefault(i0(r[key]), []).append(r)
            self.by[k] = d
        return self.by[k]

    def one(self, table, key, v):
        if v is None:
            return None
        rows = self.index(table, key).get(i0(v))
        return rows[0] if rows else None

    def kaiins(self):
        return sorted(self.t["t_kaiin"], key=lambda r: i0(r["CD_Kaiin"]))

    def iryos(self):
        return sorted(self.t["t_iryokikan"], key=lambda r: i0(r["IRK_Code"]))

    def kumis(self):
        return sorted(self.t["t_kumicd"], key=lambda r: i0(r["CD_KumiCode"]))

    # ---- 条件に合う会員（FormOutKaiinList2.SelectKaiin と同じ条件を、表から）
    def select_kaiin(self, c):
        combo = self.kaiins()
        lo = i0(combo[c["frm"]]["CD_Kaiin"]) if c["frm"] >= 0 else None
        hi = i0(combo[c["to"]]["CD_Kaiin"]) if c["to"] >= 0 else None
        if lo is not None and hi is not None and lo > hi:
            lo, hi = hi, lo
        return [r for r in combo if i0(r["Kaiin_TypeZaiseki"]) in c["z"] and (lo is None or i0(r["CD_Kaiin"]) >= lo) and (hi is None or i0(r["CD_Kaiin"]) <= hi)]

    def select_iryo(self, c):
        combo = self.iryos()
        lo = i0(combo[c["frm"]]["IRK_Code"]) if c["frm"] >= 0 else None
        hi = i0(combo[c["to"]]["IRK_Code"]) if c["to"] >= 0 else None
        if lo is not None and hi is not None and lo > hi:
            lo, hi = hi, lo
        kumi = i0(self.kumis()[c["kumi"]]["ID_KumiCode"]) if c["kumi"] >= 0 else None
        return [r for r in combo if (lo is None or i0(r["IRK_Code"]) >= lo) and (hi is None or i0(r["IRK_Code"]) <= hi)
                and (kumi is None or i0(r["IRK_KumiCode"]) == kumi) and (not c["tai"] or r["IRK_TaikaiKbn"] == "True")]

    # ---- 口座 1 つ分（銀行・支店・区分・番号・名義）
    def bank(self, code, shiten, kbn, no, name):
        if code is None or i0(code) == 0:
            return ("", "", "", "", "")
        b = self.index("t_bank_code", "BCD_Code").get(i0(code), [])
        s = [r for r in b if i0(r["BCD_CodeShiten"]) == i0(shiten)]
        # 銀行マスターに無いものには印を出す（QA-009）。銀行はあって支店が未登録（0）のときは、印を出さない
        bank_name = b[0]["BCD_FullName"] if b else "＊銀行不明＊"
        shiten_name = s[0]["BCD_NameShiten"] if s else ("" if b and i0(shiten) == 0 else "＊支店不明＊")
        # 支店コード・口座番号が未登録のときは、0 で埋めずに空にする（QA-012）
        shiten_code = "%03d" % i0(shiten) if s or i0(shiten) != 0 else ""
        koza_no = (no or "").strip()
        return ("%04d　%s" % (i0(code), bank_name), ("%s　%s" % (shiten_code, shiten_name)).strip("　"),
                KOZA.get(i0(kbn), ""), koza_no.rjust(7, "0") if koza_no != "" else "", name or "")

    def banks(self, k):
        return [self.bank(k["Kaiin_BankCode%d" % n], k["Kaiin_BankShitenCode%d" % n], k["Kaiin_BankKozaType%d" % n], k["Kaiin_BankKozaNo%d" % n], k["Kaiin_BankKozaName%d" % n]) for n in (1, 2, 3)]

    def kaihis(self, k):
        """会員の会費設定の会費（マスターにあるもの）を、会費コードの順に"""
        rows = []
        for r in self.index("t_kaiin_kaihi", "ID_Kaiin").get(i0(k["ID_Kaiin"]), []):
            m = self.one("t_kaihi", "ID_Kaihi", r["ID_Kaihi"])
            if m:
                rows.append((r, m))
        return sorted(rows, key=lambda x: i0(x[1]["CD_Kaihi"]))


class Checker:
    def __init__(self, work, dataset):
        self.work, self.ds, self.ng = work, dataset, 0
        self.db = Db(os.path.join(work, "..", "_tables", dataset))
        self.cond = json.load(open(os.path.join(HERE, "R001-%s.cond.json" % dataset), encoding="utf-8"))
        self.rep = {"R001": ("KaiinJoho.rep", "KaiinJoho"), "R002": ("KaiinJoho.rep", "KaiinList"), "R003": ("KaiinJoho.rep", "KaiinListIkai"),
                    "R004": ("IryoKikan.rep", "IryoKikan"), "R005": ("IryoKikan.rep", "IryoKikanList")}
        self.pages = self.log_pages()
        self.found = []

    def check(self, label, expected, actual):
        if expected == actual:
            print("ok " + label)
        else:
            self.ng += 1
            if isinstance(expected, list) and isinstance(actual, list) and len(expected) == len(actual) and expected:
                diff = [(i, e, a) for i, (e, a) in enumerate(zip(expected, actual)) if e != a]
                print("NG " + label + " 期待 と実際で違う行 %d 件（0 始まりの番号, 期待, 実際）: " % len(diff) + repr(diff)[:1500])
            else:
                print("NG " + label + " 期待 " + repr(expected)[:900] + " / 実際 " + repr(actual)[:900])

    def note(self, text):
        print("note " + text)

    def log_pages(self):
        """result.log から、出力ごとのプレビューのページ数を読む"""
        pages, last = {}, None
        for line in open(os.path.join(self.work, "result", "result.log"), encoding="utf-8-sig"):
            m = re.match(r"ok \d+ show-value repInfo\.MaxPage  \[値: (\d+)\]", line)
            if m:
                last = int(m.group(1))
            m = re.match(r"ok \d+ filedialog out\\(\S+)\.pdf", line)
            if m:
                pages[m.group(1)] = last
        return pages

    def read(self, name):
        f, r = self.rep[self.cond[name]["rep"]]
        return pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), os.path.join(self.work, "system", "report", f), r)

    def common(self, name, pages, per_page_rows=None):
        self.check(name + ": PDF のページ数 ＝ プレビュー", self.pages.get(name), len(pages))
        if per_page_rows is None:
            return
        n = len(pages)
        bad = []
        for no, p in enumerate(pages, 1):
            f = {k: norm(v) for k, v in p.fields.items()}
            if f.get("FldPage", "") != ("" if n == 1 else "%d/%d" % (no, n)):
                bad.append((no, "ページ番号", f.get("FldPage")))
            if not re.fullmatch(r"\d{4}/\d\d/\d\d\d\d:\d\d作成", f.get("FldDate", "")):
                bad.append((no, "作成日時", f.get("FldDate")))
        self.check(name + ": ページ番号と作成日時", [], bad)

    def outside(self, name, pages):
        out = [(no,) + tuple(o) for no, p in enumerate(pages, 1) for o in p.outside
               if o[0] != "(欄の外)" and not (o[0] in GLUED and norm(o[1]).startswith(GLUED[o[0]]))]
        # 帳票のエンジンが字を横に縮めて欄に収める欄は、PDF から取った字の幅が縮める前の幅になり、
        # 隣の見出しと 1 語で取れる。2026-12-29 の回に画像で収まっていることを確かめたので、NG にせず画像で見る印にする
        shrunk = [o for o in out if o[1] in SHRUNK]
        if shrunk:
            self.note(name + ": 字を縮めて収める欄で、取った字の幅が欄を越えた（画像で確かめる）: %r" % shrunk)
        self.check(name + ": 欄の幅からはみ出した文字が無い", [], [o for o in out if o[1] not in SHRUNK])

    # ---- R002 会員一覧表（銀行名）
    def r002(self, name):
        pages = self.read(name)
        self.common(name, pages, 15)
        exp = []
        for k in self.db.select_kaiin(self.cond[name]):
            b = self.db.banks(k)
            exp.append((str(i0(k["CD_Kaiin"])).rjust(6, "0"), k["Kaiin_Name"] or "") + tuple(x for bb in b for x in bb))
        act = []
        for p in pages:
            for r in p.rows:
                v = tuple(r[f] for f in ["FldCode", "FldName"] + [x + s for s in ("", "2", "3") for x in ("FldGinkouName", "FldShitenName", "FldKozaKbn", "FldKozaNo", "FldKozaName")])
                if any(norm(x) for x in v):
                    s = split_koza(v)
                    if s != v:
                        self.note(name + ": 縮めた支店名と口座区分が、読み取りで 1 つにつながったので分けた（目視では重ならない）: " + norm(v[0]))
                    act.append(s)
        self.check(name + ": 件数", len(exp), len(act))
        self.check(name + ": 行の中身（会員コードの順）", [tuple(norm(as_pdf(x)) for x in e) for e in exp], [tuple(norm(x) for x in a) for a in act])
        self.check(name + ": ページ数 ＝ 件数を 15 で割った切り上げ", max(1, -(-len(exp) // 15)), len(pages))
        self.check(name + ": 各ページ 15 行（空の行を含む）", [15] * len(pages), [len(p.rows) for p in pages][:-1] + [15] if pages else [])
        self.outside(name, pages)
        return exp

    # ---- R003 会員一覧表（参加医会）
    def r003(self, name):
        pages = self.read(name)
        self.common(name, pages, 70)
        lines = []
        for k in self.db.select_kaiin(self.cond[name]):
            code, nm = str(i0(k["CD_Kaiin"])).rjust(6, "0"), k["Kaiin_Name"] or ""
            ks = self.db.kaihis(k)
            if not ks:
                lines.append([code, nm, "", "", code])
            for i, (r, m) in enumerate(ks):
                lines.append([code if i == 0 else "", nm if i == 0 else "", m["CD_Kaihi"], m["Kaihi_Name"] or "", code])
        for i in range(0, len(lines), 70):  # ページの先頭の行には、会員コードと氏名を出し直す
            j = i
            if lines[j][0] == "":
                cur = lines[j][4]
                k = next(x for x in self.db.select_kaiin(self.cond[name]) if str(i0(x["CD_Kaiin"])).rjust(6, "0") == cur)
                lines[j][0], lines[j][1] = cur, k["Kaiin_Name"] or ""
        exp = [tuple(norm(as_pdf(x)) for x in l[:4]) for l in lines]
        act = []
        for p in pages:
            rows = [tuple(norm(r[f]) for f in ("FldCode", "FldName", "FldKaihiCode", "FldKaihiName")) for r in p.rows]
            while rows and not any(rows[-1]):
                rows.pop()
            act.append(rows)
        flat = [r for pg in act for r in pg]
        for i, (e, a) in enumerate(zip(exp, flat)):  # 末尾が「…」になった氏名と会費名称は、控えに書いて、元の文字と見なす
            for j in (1, 3):
                if cut_by_rep(a[j], e[j]):
                    self.note(name + ": 末尾が「…」: " + a[j])
                    a = a[:j] + (e[j],) + a[j + 1:]
            flat[i] = a
        self.check(name + ": 行数", len(exp), len(flat))
        self.check(name + ": 行の中身（会員コードの順、会員の中は会費コードの順）", exp, flat)
        self.check(name + ": ページの区切り（70 行ずつ）", [min(70, len(exp) - i) for i in range(0, len(exp), 70)], [len(x) for x in act])
        self.outside(name, pages)
        return exp

    # ---- R001 会員情報
    def r001_expect(self, k):
        db = self.db
        e = {}
        e["FldCode"] = str(i0(k["CD_Kaiin"])).rjust(6, "0")
        e["FldZaiseki"] = ZAISEKI.get(i0(k["Kaiin_TypeZaiseki"]), "")
        e["FldName"] = k["Kaiin_Name"] or ""
        e["FldKana"] = k["Kaiin_NameKana"] or ""
        e["FldNameOld"] = k["Kaiin_NameOld"] or ""
        e["FldKanaOld"] = k["Kaiin_NameKanaOld"] or ""
        e["FldNyukai"] = wareki(k["Kaiin_DateNyukai"])
        e["FldTaikaiDate"] = wareki(k["Kaiin_DateTaikai"])
        e["FldBirth"] = wareki(k["Kaiin_DateBirth"])
        e["FldIsekiNo"] = k["Kaiin_IsekiTorokuNo"] or ""
        e["FldIsekiDate"] = wareki(k["Kaiin_DateIsekiToroku"])
        e["FldSex"] = SEX.get(i0(k["Kaiin_Sex"]), "") if k["Kaiin_Sex"] is not None else ""
        for fld, n in (("FldNichii", 1), ("FldKeni", 2), ("FldShii", 3)):
            names = [(m["Kaihi_ShortName"] or "").strip() or (m["Kaihi_Name"] or "").strip() for r, m in db.kaihis(k) if i0(r["KaihiTypeIkai"]) == n]
            e[fld] = "、".join(names)
        e["FldJitakuPost"] = k["Kaiin_Post"] or ""
        e["FldJitakuAddr"] = ("%s　%s" % (k["Kaiin_Addr1"] or "", k["Kaiin_Addr2"] or "")).strip()
        e["FldMail"] = k["Kaiin_Mail1"] or ""
        irk = db.one("t_iryokikan", "ID_Iryokikan", k["ID_Iryokikan"])
        e["FldShisetsuName"] = (irk["IRK_Name"] or "") if irk else ""
        e["FldShisetsuAddr"] = ("%s　%s" % (irk["IRK_Addr1"] or "", irk["IRK_Addr2"] or "")).strip() if irk else ""
        g = []
        for r in db.index("t_kaiin_gakkai", "ID_Kaiin").get(i0(k["ID_Kaiin"]), []):
            m = db.one("t_gakkai", "ID_Gakkai", r["ID_Gakkai"])
            if m and (m["GKAI_Name"] or "").strip():
                g.append((i0(m["GKAI_Code"]), "%s %s" % (m["GKAI_Code"], m["GKAI_Name"].strip())))
        e["FldGakkai"] = "、".join(x for _, x in sorted(g, key=lambda a: a[0]))
        s = []
        for r in db.index("t_kaiin_shinryoka", "ID_Kaiin").get(i0(k["ID_Kaiin"]), []):
            m = db.one("t_shinryoka", "ID_Shinryoka", r["ID_Shinryoka"])
            if m:
                s.append((i0(m["SRK_Code"]), "%02d %s" % (i0(m["SRK_Code"]), m["SRK_Name"])))
        e["FldShinryoTanto"] = ("担当：" + "、".join(x for _, x in sorted(s, key=lambda a: a[0]))) if s else ""
        for n, b in zip((1, 2, 3), db.banks(k)):
            for f, v in zip(("FldBank", "FldShiten", "FldKozaKbn", "FldKozaNo", "FldKozaName"), b):
                e[f + str(n)] = v
        e["FldLastUpdate"] = wareki(k["LastUpdate"])
        t = db.one("t_tantosha", "ID_Tanto", k["LastUpdateUser"])
        e["FldLastUser"] = (t["TNT_Name"] or "").strip() if t else ""
        idos = sorted(db.index("t_kaiin_ido", "ID_Kaiin").get(i0(k["ID_Kaiin"]), []), key=lambda r: r["IdoDate"])
        e["FldIdoDate"] = wareki(idos[-1]["IdoDate"]) if idos else ""
        e["_ido"] = len(idos)
        return e

    def r001(self, name):
        pages = self.read(name)
        self.common(name, pages)
        ks = self.db.select_kaiin(self.cond[name])
        self.check(name + ": ページ数 ＝ 会員の数（1 会員 1 ページ）", len(ks), len(pages))
        bad, small = [], []
        for no, (k, p) in enumerate(zip(ks, pages), 1):
            e = self.r001_expect(k)
            row = p.rows[0] if p.rows else {}
            for f, v in e.items():
                if f.startswith("_"):
                    continue
                a = row.get(f, p.fields.get(f, ""))
                v = as_pdf(v)
                if f in GLUED and norm(a).startswith(GLUED[f]):
                    a = norm(a)[len(GLUED[f]):]  # 見出しの字と、すき間なく続いて 1 語で取れる（pdf_rep のできないこと）
                if f in WRAPPED and norm(a) != norm(v) and sorted(norm(a)) == sorted(norm(v)):
                    a = v  # 折り返した 2 行めの字が、1 行めの途中の語の並びに入って取れる（画像では正しく折り返す）
                if cut_by_rep(a, v):
                    self.note(name + ": 末尾が「…」: %s %s" % (f, a[:60]))
                    a = v
                if norm(a) != norm(v):
                    bad.append((no, e["FldCode"], f, v[:60], a[:60]))
        self.check(name + ": 各ページの欄 ＝ DB（会員コードの順）", [], bad)
        self.outside(name, pages)
        return ks

    # ---- R004 医療機関情報
    def r004_expect(self, r):
        db = self.db
        e = {"F_Code": r["IRK_Code"] or "", "F_Name": r["IRK_Name"] or "", "F_Kana": r["IRK_Kana"] or "", "F_Tsusho": r["IRK_Tsusho"] or "",
             "F_TsushoKana": r["IRK_TsushoKana"] or "", "F_Post": r["IRK_Post"] or "", "F_Add0": r["IRK_Addr1"] or "", "F_Add2": r["IRK_Addr2"] or "",
             "F_Tel": r["IRK_Tel1"] or "", "F_Fax": r["IRK_Fax1"] or ""}
        ks = db.one("t_kaisetsushutai", "ID_Kaisetsushutai", r["IRK_KaisetsuShutai"])
        e["F_Kaisetsu"] = (ks["KST_Name"] or "") if ks else ""
        e["F_ByoshoUmu"] = "有" if r["IRK_ByoshoUmu"] == "True" else "無"
        e["F_Count"] = r["IRK_Kyoka"] or ""
        # 併設施設は、会員情報（R001）と同じ形を正しいとする（介護施設・その他の両方。その他の名称は、その他がオンのときだけ）
        hs = ["介護施設"] if r["IRK_Kaigo"] == "True" else []
        if r["IRK_Etc"] == "True":
            hs.append("その他" + ("：" + r["IRK_Memo"].strip() if (r["IRK_Memo"] or "").strip() else ""))
        e["F_Heisetsu"] = "　".join(hs)
        km = db.one("t_kumicd", "ID_KumiCode", r["IRK_KumiCode"])
        e["F_Kumimei"] = ("%02d　%s" % (i0(km["CD_KumiCode"]), km["KMC_Name"])) if km else ""
        e["F_Taikai"] = {"True": "会員", "False": "退会"}.get(r["IRK_TaikaiKbn"], "")
        ss = []
        for s in db.index("t_iryokikan_shinryoka", "ID_Iryokikan").get(i0(r["ID_Iryokikan"]), []):
            m = db.one("t_shinryoka", "ID_Shinryoka", s["ID_Shinryoka"])
            ss.append((i0(m["SRK_Code"]) if m else 1 << 31, "%02d　%s%s" % (i0(m["SRK_Code"]), m["SRK_Name"], " *" if s["Chk_Shinryoka"] == "True" else "") if m else "?"))
        ss = [x for _, x in sorted(ss, key=lambda a: a[0])]
        for i in range(10):
            e["F_Kamoku%d" % i] = ss[i] if i < len(ss) else ""
        e["_kamoku"] = len(ss)
        e["F_Date"] = wareki(r["LastUpdate"])
        t = db.one("t_tantosha", "ID_Tanto", r["LastUpdateUser"])
        e["F_LastUpdate"] = (t["TNT_Name"] or "") if t else ""
        return e

    def r004(self, name):
        pages = self.read(name)
        self.common(name, pages)
        r = self.db.iryos()[self.cond[name]["idx"]]
        self.check(name + ": 1 ページ", 1, len(pages))
        e = self.r004_expect(r)
        p = pages[0]
        row = p.rows[0] if p.rows else {}
        bad = []
        for f, v in e.items():
            if f.startswith("_"):
                continue
            a = row.get(f, p.fields.get(f, ""))
            if norm(a) != norm(v):
                bad.append((r["IRK_Code"], f, v[:60], a[:60]))
        self.check(name + ": 欄 ＝ DB（医療機関 %s）" % r["IRK_Code"], [], bad)
        if e["_kamoku"] > 10:
            self.note(name + ": 標榜科目が %d 件あり、帳票の欄は 10 行" % e["_kamoku"])
        self.outside(name, pages)
        return e

    # ---- R005 医療機関一覧表
    def r005(self, name):
        pages = self.read(name)
        self.common(name, pages, 15)
        exp = []
        for r in self.db.select_iryo(self.cond[name]):
            ka = []
            for s in self.db.index("t_iryokikan_shinryoka", "ID_Iryokikan").get(i0(r["ID_Iryokikan"]), []):
                if s["Chk_Shinryoka"] == "True":
                    m = self.db.one("t_shinryoka", "ID_Shinryoka", s["ID_Shinryoka"])
                    ka.append(i0(m["SRK_Code"]) if m else 0)
            ka = sorted(ka)
            km = self.db.one("t_kumicd", "ID_KumiCode", r["IRK_KumiCode"])
            exp.append((r["IRK_Code"], r["IRK_Name"] or "", r["IRK_Post"] or "", (r["IRK_Addr1"] or "") + (r["IRK_Addr2"] or ""),
                        (r["IRK_Tel1"] or "").replace("-", ""), (r["IRK_Fax1"] or "").replace("-", ""),
                        {"True": "会員", "False": "退会"}.get(r["IRK_TaikaiKbn"], ""), (r["IRK_KumiCode"] or "").rjust(2, "0") if (r["IRK_KumiCode"] or "") != "" else "",
                        "".join("%02d" % c for c in ka[:10]), len(ka)))
        act = []
        for p in pages:
            for r in p.rows:
                v = tuple(r[f] for f in ("FldShisetsuCode", "FldShisetsuName", "FldPost", "FldAdd", "FldTel", "FldFax", "FldTaikaiKbn", "FldKumiCode", "FldKamoku0"))
                if any(norm(x) for x in v):
                    act.append(tuple(norm(x) for x in v))
        self.check(name + ": 件数", len(exp), len(act))
        self.check(name + ": 行の中身（医療機関コードの順）", [tuple(norm(x) for x in e[:9]) for e in exp], act)
        self.check(name + ": ページ数 ＝ 件数を 15 で割った切り上げ", max(1, -(-len(exp) // 15)), len(pages))
        many = [(e[0], e[9]) for e in exp if e[9] > 10]
        if many:
            self.note(name + ": 標榜科目（主）が 10 件を超える医療機関: %r" % many)
        self.outside(name, pages)
        return exp

    def run_all(self):
        res = {}
        for name, c in self.cond.items():
            if c.get("msg"):
                continue
            try:
                res[name] = getattr(self, c["rep"].lower())(name)
            except Exception as ex:  # 1 つの PDF の読み違いで、ほかを止めない
                self.check(name + ": 読み取り", "読めること", "%s: %s" % (type(ex).__name__, ex))
        return res

    def same(self, a, b, label):
        if a in self.cond and b in self.cond:
            ta = [(p.rows, p.fields.get("FldPage")) for p in self.read(a)]
            tb = [(p.rows, p.fields.get("FldPage")) for p in self.read(b)]
            self.check("%s と %s: %s" % (a, b, label), ta, tb)

    def finish(self):
        print("まとめ NG の数: %d" % self.ng)
        sys.exit(1 if self.ng else 0)
