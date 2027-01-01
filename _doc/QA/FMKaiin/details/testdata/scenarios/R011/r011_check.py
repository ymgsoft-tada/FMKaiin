"""R011 会員別引落明細表・R012 所属医会別引落明細表・R013 所属医会別引落集計表の PDF を、
DB の引落データ（t_hikiotoshi）と期待値の CSV に照らす部品。R011・R012・R013 のシナリオの check.py から使う。

使い方: python <シナリオ>.check.py <作業フォルダー>
  Python には PyMuPDF が要る（../../tools/pdf_rep.py の先頭）。
  DB は、作業フォルダーの Data.db を QaJet.exe（../F020/QaJet.cs）で読む。QaJet.exe は
  <作業フォルダー>/../_driver/QaJet.exe に無ければ、環境変数 CSC の csc.exe でコンパイルする。
  QaHidden.exe（<作業フォルダー>/../_driver）から動かす。

PDF ごとの出力条件は、シナリオの実行の記録（result/result.log）から読む。PDF を保存する前に、
条件の欄の値を show-value で出しておく（rdoFukusu.Checked・iTaishoYM.Value・iTaishoYMTo.Value・
iKaiinFrom.SelectedValue などと、repInfo.MaxPage）。

「正しい」とする動き（期待値の決め方）:
  ・対象年月: 単月は開始の月だけ。複数月は開始～終了の月（逆なら入れ替える）
  ・会員・医会の範囲: コードで比べる（逆なら入れ替える）。片側だけなら片側だけで絞る
  ・金額の範囲: 引落データの 1 行ごとの金額で絞る。空の欄は絞らない。0 も値として扱う
  ・会費マスターに無い会費: コードを空、名前を「＊会費不明＊」にして最後に並べ、合計に入れる（QA-118・QA-130）。
    会員マスターに無い会員も最後に並べる。範囲を指定したときは、どちらも出さない
"""
import csv
import functools
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
for p in (os.path.join(HERE, "..", "..", "tools"), os.environ.get("QA_TOOLS", ""), HERE):
    sys.path.insert(0, p)
import pdf_rep  # noqa: E402
# ほかの場所から動かすときは、環境変数 QA_TOOLS に testdata/tools の場所を入れる

PW = "ymg884"  # AppConst.AppDBPassword
FORMS = {"FormOutHikiotoshiKaiinMeisai2": "R011", "FormOutHikiotoshiIkaiMeisai2": "R012", "FormOutHikiotoshiIkaiShukei2": "R013"}
REPS = {"R011": "11_HikiotoshiKaiinMeisai", "R012": "12_HikiotoshiIkaiMeisai", "R013": "13_HikiotoshiIkaiShukei"}
TITLES = {"R011": "会員別引落明細表", "R012": "所属医会別引落明細表", "R013": "所属医会別引落集計表"}
NO_MASTER = 10 ** 9  # マスターに無い会員・会費の、照らしの中でのコード（最後に並ぶ値）
NO_KAIHI_NAME = "＊会費不明＊"
LINES = {"R011": 73, "R012": 50, "R013": 32}


def ym_text(ym):
    """見出しの対象年月の形（月は 2 桁）。"""
    return "%s年%s月" % (ym[:4], ym[5:7])


def find_qajet():
    cands = [os.path.join(HERE, "..", "F020", "QaJet.cs"), os.path.join(os.environ.get("QA_TOOLS", ""), "..", "scenarios", "F020", "QaJet.cs"), os.path.join(HERE, "QaJet.cs")]
    return [c for c in cands if os.path.exists(c)][0]


def name_diff(want, got):
    """名前の比べ。同じなら None。「…」で切れるのは切れとして分けて返す。期待値は、いまの PDF に出る形にして比べる（pdf_rep.as_pdf。QA-028）。"""
    w, g = pdf_rep.norm(pdf_rep.as_pdf(want)), pdf_rep.norm(got)
    if w == g:
        return None
    if g.endswith("…") and w.startswith(g[:-1]):
        return "切れ"
    return "違う"


class Checker:
    def __init__(self, work, dataset=None, expected_dir=None):
        self.work, self.ng, self.oks = work, 0, 0
        self.dataset = dataset
        self.rep = os.path.join(work, "system", "report", "Hikiotoshi.rep")
        self.load_db()
        self.exp_kaiin, self.exp_kaihi, self.exp_month = {}, {}, {}
        if dataset:
            exp = expected_dir or os.path.join(HERE, "..", "..", "expected", dataset)
            if not os.path.isdir(exp):
                exp = os.path.join(os.environ.get("QA_TOOLS", ""), "..", "expected", dataset)
            for r in csv.DictReader(open(os.path.join(exp, "hikiotoshi_kaiin.csv"), encoding="utf-8-sig")):
                self.exp_kaiin.setdefault(r["月度"], {})[int(r["会員コード"])] = int(r["合計"])
            for r in csv.DictReader(open(os.path.join(exp, "hikiotoshi_kaihi.csv"), encoding="utf-8-sig")):
                self.exp_kaihi.setdefault(r["月度"], {})[int(r["会費コード"])] = (int(r["件数"]), int(r["金額"]))
            for r in csv.DictReader(open(os.path.join(exp, "hikiotoshi_month.csv"), encoding="utf-8-sig")):
                self.exp_month[r["月度"]] = (int(r["行数"]), int(r["合計"]))
        self.cond = self.conditions()
        self.parsed = {}
        self.names = {}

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
        self.bank = {(int(r["BCD_Code"]), int(r["BCD_CodeShiten"])): r for r in self.dump("t_bank_code") if r["BCD_Code"] != "NULL" and r["BCD_CodeShiten"] != "NULL"}
        self.basic = self.dump("t_basic")[0]
        self.hiki = []
        for r in self.dump("t_hikiotoshi"):
            k, h = self.kaiin.get(int(r["ID_Kaiin"])), self.kaihi.get(int(r["ID_Kaihi"]))
            self.hiki.append({
                "id_kaiin": int(r["ID_Kaiin"]), "id_kaihi": int(r["ID_Kaihi"]),
                "kaiin": int(k["CD_Kaiin"]) if k else NO_MASTER, "name": k["Kaiin_Name"] if k else "",
                "kaihi": int(h["CD_Kaihi"]) if h else NO_MASTER, "kname": h["Kaihi_Name"] if h else "",
                "ym": r["Hiki_DateYM"][:7], "day": r["Hiki_DateYM"][8:10], "cost": int(float(r["Hiki_Cost"]))})

    def check(self, label, expected, actual):
        if expected == actual:
            self.oks += 1
            print("ok " + label)
        else:
            self.ng += 1
            print("NG " + label + " 期待 " + repr(expected)[:900] + " / 実際 " + repr(actual)[:900])

    # ---- 実行の記録から、PDF ごとの条件を読む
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
                cond[os.path.basename(arg.replace("\\", "/"))[:-4]] = c
        return cond

    def months(self, c):
        a = c["iTaishoYM.Value"][:7]
        b = c.get("iTaishoYMTo.Value", "")[:7] if c.get("rdoFukusu.Checked") == "true" else a
        return min(a, b), max(a, b)

    def want_rows(self, c):
        a, b = self.months(c)
        rep = c["rep"]
        rows = [h for h in self.hiki if a <= h["ym"] <= b]
        if rep == "R011":
            f, t = [self.kaiin[int(c[k])]["CD_Kaiin"] if c.get(k) else None for k in ("iKaiinFrom.SelectedValue", "iKaiinTo.SelectedValue")]
            key = "kaiin"
        else:
            f, t = [self.kaihi[int(c[k])]["CD_Kaihi"] if c.get(k) else None for k in ("iIkaiFrom.SelectedValue", "iIkaiTo.SelectedValue")]
            key = "kaihi"
        f, t = [int(x) if x is not None else None for x in (f, t)]
        if f is not None and t is not None and f > t:
            f, t = t, f
        if f is not None or t is not None:
            rows = [h for h in rows if h[key] != NO_MASTER]
        rows = [h for h in rows if (f is None or (h[key] is not None and h[key] >= f)) and (t is None or (h[key] is not None and h[key] <= t))]
        cf, ct = [int(c[k]) if c.get(k, "") not in ("", None) else None for k in ("iCostFrom.Value", "iCostTo.Value")]
        if cf is not None and ct is not None and cf > ct:
            cf, ct = ct, cf
        rows = [h for h in rows if (cf is None or h["cost"] >= cf) and (ct is None or h["cost"] <= ct)]
        return rows, (a, b), (f, t), (cf, ct)

    # ---- 見出し・ページ番号・はみ出し（3 つの帳票で同じ）
    def heads(self, name, rep, pages, c):
        a, b = self.months(c)
        title = "対象年月：" + ym_text(a) + ("" if a == b else "～" + ym_text(b))
        bad, outside = [], []
        for no, p in enumerate(pages, 1):
            f = {k: pdf_rep.norm(v) for k, v in p.fields.items()}
            if (f.get("FldTitle"), f.get("FldDateYear")) != (TITLES[rep], title):
                bad.append((no, "見出し", f.get("FldTitle"), f.get("FldDateYear")))
            if f.get("FldPage", "") != ("" if len(pages) == 1 else "%d/%d" % (no, len(pages))):
                bad.append((no, "ページ番号", f.get("FldPage")))
            if not re.fullmatch(r"\d{4}/\d\d/\d\d\d\d:\d\d作成", f.get("FldDate", "")):
                bad.append((no, "作成日時", f.get("FldDate")))
            if f.get("FldCompanyName") != pdf_rep.norm(self.basic.get("BAS_Name", "")):
                bad.append((no, "会社名", f.get("FldCompanyName")))
            outside += [(no,) + tuple(o) for o in p.outside if not (rep == "R013" and o[0] == "FldBankName") and not str(o[1]).startswith("【")]
        self.check(name + ": 見出し・対象年月・ページ番号・作成日時・会社名", [], bad)
        self.check(name + ": 欄の幅からはみ出した文字が無い", [], outside)
        if "repInfo.MaxPage" in c:
            self.check(name + ": ページ数が、プレビューと同じ", int(c["repInfo.MaxPage"]), len(pages))

    def read(self, name):
        c = self.cond[name]
        rep = c["rep"]
        pages = pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), self.rep, REPS[rep])
        self.heads(name, rep, pages, c)
        want, months, rng, cost = self.want_rows(c)
        got = getattr(self, "read_" + rep)(name, pages, want)
        self.parsed[name] = got
        # 期待値の CSV との突き合わせ（金額で絞らないときだけ）
        if self.dataset and cost == (None, None):
            self.expected_csv(name, rep, got, months, rng)
        return got

    # ---- R011 会員別引落明細表
    def read_R011(self, name, pages, want):
        det, bad, code, ym = [], [], None, None
        self.names = getattr(self, "names", {})
        names = self.names.setdefault(name, set())
        sums = {"month": 0, "kaiin": 0, "all": 0}
        tot = None
        for no, p in enumerate(pages, 1):
            seen_code = seen_ym = False
            for i, r in enumerate(p.rows):
                v = {k: pdf_rep.norm(x) for k, x in r.items()}
                for t in ("【月計】", "【会員計】", "【総合計】"):
                    if v["FldCost"].startswith(t):  # 金額が長いと、見出しの字と 1 語でつながって取れる
                        v["FldNameIkai"], v["FldCost"] = t, v["FldCost"][len(t):]
                kind = v["FldNameIkai"]
                if v["FldCodeKaiin"]:
                    code, seen_code = int(v["FldCodeKaiin"]), True
                    if v["FldNameKaiin"] == "" and kind not in ("【月計】", "【会員計】", "【総合計】"):
                        bad.append((no, i + 1, "会員コードはあるが氏名が無い"))
                elif v["FldNameKaiin"]:
                    code, seen_code = NO_MASTER, True  # 会員マスターに無い会員は、コードが空
                if v["FldHikiotoshiDate"]:
                    ym, seen_ym = v["FldHikiotoshiDate"], True
                if kind == "【月計】":
                    if pdf_rep.num(v["FldCost"]) != sums["month"]:
                        bad.append((no, i + 1, "月計", code, ym, v["FldCost"], sums["month"]))
                    sums["month"] = 0
                elif kind == "【会員計】":
                    if pdf_rep.num(v["FldCost"]) != sums["kaiin"]:
                        bad.append((no, i + 1, "会員計", code, v["FldCost"], sums["kaiin"]))
                    sums["kaiin"] = 0
                elif kind == "【総合計】":
                    tot = pdf_rep.num(v["FldCost"])
                    if tot != sums["all"]:
                        bad.append((no, i + 1, "総合計", v["FldCost"], sums["all"]))
                elif any(v.values()):
                    if tot is not None:
                        bad.append((no, i + 1, "総合計の後ろに行がある"))
                    if not seen_code:
                        bad.append((no, i + 1, "ページの中で、会員コードより先に明細がある", code))
                    if not seen_ym:
                        bad.append((no, i + 1, "ページの中で、引落年月より先に明細がある", code))
                    if not re.fullmatch(r"-?\d{1,3}(,\d{3})*", v["FldCost"]) or not re.fullmatch(r"\d{5}|", v["FldCodeIkai"]):
                        bad.append((no, i + 1, "金額か会費コードの形", v["FldCost"], v["FldCodeIkai"]))
                    cost = pdf_rep.num(v["FldCost"])
                    kcd = int(v["FldCodeIkai"]) if v["FldCodeIkai"] else NO_MASTER  # 会費マスターに無い会費は、コードが空
                    m = re.fullmatch(r"(\d{4})年(\d{2})月", ym or "")  # 月は 2 桁（QA-129）
                    det.append((code, "%s/%02d" % (m.group(1), int(m.group(2))) if m else ym, kcd, cost))
                    nd = name_diff(self.cd2kname.get(kcd, ""), v["FldNameIkai"])
                    if nd:
                        names.add(("会費名", kcd, nd, v["FldNameIkai"]))
                    for k in sums:
                        sums[k] += cost or 0
                    if v["FldNameKaiin"]:
                        nd = name_diff(self.cd2name.get(code, ""), v["FldNameKaiin"])
                        if nd:
                            names.add(("氏名", code, nd, v["FldNameKaiin"]))
        self.check(name + ": 月計・会員計・総合計 ＝ 明細の和。見出しの欄がページごとに出る", [], bad)
        self.check(name + ": 総合計がある", True, tot is not None)
        w = sorted((h["kaiin"], h["ym"], h["kaihi"], h["cost"]) for h in want)
        self.check(name + ": 明細の行（会員・年月・会費・金額）＝ DB（%d 行）" % len(w), w, sorted(det))
        self.check_names(name)
        order = [(d[0], d[1], d[2]) for d in det]
        self.check(name + ": 並び（会員コード → 年月 → 会費コード）", sorted(order), order)
        self.check(name + ": 総合計 ＝ DB の和", sum(h["cost"] for h in want), tot)
        return {"rows": det, "total": tot, "count": len(det)}

    # cd2name・cd2kname は、明細の 1 行ごとに引くので、初めて引いたときに 1 回だけ作る。
    # もとにする kaiin・kaihi・hiki は load_db（__init__ の中）でだけ作り、後で変えない
    @functools.cached_property
    def cd2name(self):
        # 会員マスターに無い会員は、ID を名前に出す（シナリオで入れるのは 1 人だけ）
        d = {NO_MASTER: "（会員マスタなし ID:%d）" % h["id_kaiin"] for h in self.hiki if h["kaiin"] == NO_MASTER}
        d.update({int(k["CD_Kaiin"]): k["Kaiin_Name"] for k in self.kaiin.values()})
        return d

    @functools.cached_property
    def cd2kname(self):
        d = {int(k["CD_Kaihi"]): k["Kaihi_Name"] for k in self.kaihi.values()}
        d[NO_MASTER] = NO_KAIHI_NAME
        return d

    # ---- R012 所属医会別引落明細表
    def read_R012(self, name, pages, want):
        det, bad, kcd, kin = [], [], None, None
        group, groups, tot = [], {}, None
        for no, p in enumerate(pages, 1):
            first = True
            for i, r in enumerate(p.rows):
                v = {k: pdf_rep.norm(x) for k, x in r.items()}
                if not any(v.values()):
                    continue
                if "【総合計】" in v["FldKaiinName"]:
                    tot = (pdf_rep.num(v["FldHikiDateYM"]), pdf_rep.num(v["FldCostTotal"]))
                    continue
                if "【合計】" in v["FldKaiinName"]:
                    got = (pdf_rep.num(v["FldHikiDateYM"]), pdf_rep.num(v["FldCostTotal"]))
                    if got != (len(group), sum(g[3] for g in group)):
                        bad.append((no, i + 1, "合計", kcd, got, (len(group), sum(g[3] for g in group))))
                    if not v["FldHikiDateYM"].endswith("件"):
                        bad.append((no, i + 1, "合計の件数の形", v["FldHikiDateYM"]))
                    groups[kcd] = got
                    group = []
                    continue
                if tot is not None:
                    bad.append((no, i + 1, "総合計の後ろに行がある"))
                if v["FldIkaiCode"] or v["FldIkaiName"]:
                    cd = int(v["FldIkaiCode"]) if v["FldIkaiCode"] else NO_MASTER  # 会費マスターに無い会費は、コードが空
                    if group and cd != kcd:
                        bad.append((no, i + 1, "合計の無いまま医会が変わった", kcd))
                    kcd = cd
                    nd = name_diff(self.cd2kname.get(kcd, ""), v["FldIkaiName"])
                    if nd:
                        self.names.setdefault(name, set()).add(("会費名", kcd, nd, v["FldIkaiName"]))
                elif first:
                    bad.append((no, i + 1, "ページの先頭の明細に、医会コードが無い"))
                if v["FldKaiinCode"] or v["FldKaiinName"]:
                    kin = int(v["FldKaiinCode"]) if v["FldKaiinCode"] else NO_MASTER
                    if not re.fullmatch(r"\d{6}|", v["FldKaiinCode"]):
                        bad.append((no, i + 1, "会員コードの形", v["FldKaiinCode"]))
                    nd = name_diff(self.cd2name.get(kin, ""), v["FldKaiinName"])
                    if nd:
                        self.names.setdefault(name, set()).add(("氏名", kin, nd, v["FldKaiinName"]))
                elif first:
                    bad.append((no, i + 1, "ページの先頭の明細に、会員コードが無い"))
                first = False
                m = re.fullmatch(r"(\d{4})年(\d{1,2})月", v["FldHikiDateYM"])
                if not m or not re.fullmatch(r"-?\d{1,3}(,\d{3})*", v["FldCostTotal"]):
                    bad.append((no, i + 1, "年月か金額の形", v["FldHikiDateYM"], v["FldCostTotal"]))
                    continue
                d = (kcd, kin, "%s/%02d" % (m.group(1), int(m.group(2))), pdf_rep.num(v["FldCostTotal"]))
                det.append(d)
                group.append(d)
        self.check(name + ": 医会ごとの合計（件数・金額）＝ 明細。見出しの欄がページごとに出る", [], bad)
        self.check_names(name)
        w = sorted((h["kaihi"], h["kaiin"], h["ym"], h["cost"]) for h in want)
        self.check(name + ": 明細の行（医会・会員・年月・金額）＝ DB（%d 行）" % len(w), w, sorted(det))
        order = [(d[0], d[1], d[2]) for d in det]
        self.check(name + ": 並び（医会コード → 会員コード → 年月）", sorted(order), order)
        self.check(name + ": 総合計（件数・金額）＝ DB", (len(w), sum(x[3] for x in w)), tot)
        self.check(name + ": 総合計 ＝ 医会ごとの合計の和", (sum(g[0] for g in groups.values()), sum(g[1] for g in groups.values())), tot)
        return {"rows": det, "total": tot[1] if tot else None, "count": tot[0] if tot else None, "groups": groups}

    # ---- R013 所属医会別引落集計表
    def bank_text(self, kcd):
        if kcd == NO_MASTER:
            return ""
        h = [k for k in self.kaihi.values() if int(k["CD_Kaihi"]) == kcd][0]
        n = lambda s: "" if s in (None, "NULL") else s
        # 未入力のコードは、NULL のほかに 0 でも入っている。どちらも登録なしとして扱う（QA-012 の正しくは: 未登録は空にする）
        code, scode = int(n(h["Kaihi_BankCode"]) or 0), int(n(h["Kaihi_BankCodeShiten"]) or 0)
        kozano, kana = n(h["Kaihi_BankKozaNo"]).strip(), n(h["Kaihi_BankKozaNameKana"])
        if code == 0 and scode == 0 and kozano == "" and kana == "":
            return ""  # 口座の登録が無い
        b = self.bank.get((code, scode))
        if b is None:
            # 正しくは: 登録のある番号は出し、引けない名称には印を出す（QA-009）。支店だけが無いときは、銀行名と支店の印
            name = next((r["BCD_FullName"] for (c, s), r in sorted(self.bank.items()) if c == code), "＊銀行不明＊" if code != 0 else "")
            shiten = "＊支店不明＊" if scode != 0 or name == "＊銀行不明＊" else ""
            # 支店コードの 000 は、その銀行の支店としてマスターにあるときだけ出す（QA-012）
            parts = [str(code).zfill(4) if code != 0 else "", name, str(scode).zfill(3) if scode != 0 else "", shiten,
                     kozano.zfill(7) if kozano else "", kana]
        else:
            parts = [str(code).zfill(4) if code != 0 else "", b["BCD_FullName"], str(scode).zfill(3), b["BCD_NameShiten"],
                     kozano.zfill(7) if kozano else "", kana]
        return pdf_rep.norm("".join(parts))

    def read_R013(self, name, pages, want):
        det, bad, kcd, tot, sums = [], [], None, None, {}
        banks = {}
        BK = ["FldBankCode", "FldBankName", "FldBankCodeShiten", "FldBankNameShiten", "FldBankKozaNo", "FldBankKozaName"]
        for no, p in enumerate(pages, 1):
            first = True
            for i, r in enumerate(p.rows):
                v = {k: pdf_rep.norm(x) for k, x in r.items()}
                if not any(v.values()):
                    continue
                if v["FldHikiDateYM"] == "【総合計】":
                    tot = pdf_rep.num(v["FldCostTotal"])
                    continue
                if tot is not None:
                    bad.append((no, i + 1, "総合計の後ろに行がある"))
                if v["FldIkaiCode"] or v["FldIkaiName"]:
                    kcd = int(v["FldIkaiCode"]) if v["FldIkaiCode"] else NO_MASTER  # 会費マスターに無い会費は、コードが空
                    nd = name_diff(self.cd2kname.get(kcd, ""), v["FldIkaiName"])
                    if nd:
                        self.names.setdefault(name, set()).add(("会費名", kcd, nd, v["FldIkaiName"]))
                elif first:
                    bad.append((no, i + 1, "ページの先頭の行に、医会コードが無い"))
                first = False
                bt = "".join(v[k] for k in BK)
                if v["FldHikiDateYM"] == "【合計】":
                    got = pdf_rep.num(v["FldCostTotal"])
                    s = sum(d[2] for d in det if d[0] == kcd)
                    if got != s:
                        bad.append((no, i + 1, "医会の合計", kcd, got, s))
                    sums[kcd] = got
                    if bt:
                        bad.append((no, i + 1, "合計の行に口座が出ている", kcd))
                    continue
                m = re.fullmatch(r"(\d{4})年(\d{1,2})月", v["FldHikiDateYM"])
                if not m or not re.fullmatch(r"-?\d{1,3}(,\d{3})*", v["FldCostTotal"]):
                    bad.append((no, i + 1, "年月か金額の形", v["FldHikiDateYM"], v["FldCostTotal"]))
                    continue
                if bt:
                    banks.setdefault(kcd, set()).add(bt)
                elif v["FldIkaiCode"] or v["FldIkaiName"]:
                    banks.setdefault(kcd, set()).add("")
                det.append((kcd, "%s/%02d" % (m.group(1), int(m.group(2))), pdf_rep.num(v["FldCostTotal"])))
        self.check(name + ": 医会の合計 ＝ 明細の和。見出しの欄がページごとに出る", [], bad)
        self.check_names(name)
        w = {}
        for h in want:
            k = (h["kaihi"], h["ym"])
            w[k] = w.get(k, 0) + h["cost"]
        self.check(name + ": 医会 × 年月ごとの金額 ＝ DB（%d 行）" % len(w), sorted((k[0], k[1], v) for k, v in w.items()), sorted(det))
        order = [(d[0], d[1]) for d in det]
        self.check(name + ": 並び（医会コード → 年月）", sorted(order), order)
        self.check(name + ": 総合計 ＝ DB の和", sum(w.values()), tot)
        self.check(name + ": 総合計 ＝ 明細の和", sum(d[2] for d in det), tot)
        badbank = [(k, sorted(b), self.bank_text(k)) for k, b in sorted(banks.items()) if b != {self.bank_text(k)}]
        self.check(name + ": 医会の口座（銀行・支店・番号・名義）＝ 会費マスター（違う医会: 出た字, マスター）", [], badbank)
        return {"rows": det, "total": tot, "sums": sums}

    def check_names(self, name):
        got = sorted(getattr(self, "names", {}).get(name, set()))
        for kind in ("違う", "切れ"):
            self.check(name + ": 氏名・会費名がマスターと同じ（%s）" % kind, [], [g for g in got if g[2] == kind])

    # ---- 期待値の CSV（testdata/expected）
    def expected_csv(self, name, rep, got, months, rng):
        a, b = months
        ms = [m for m in sorted(self.exp_month) if a <= m <= b]
        f, t = rng
        if rep == "R011":
            e = {}
            for m in ms:
                for cd, v in self.exp_kaiin.get(m, {}).items():
                    if (f is None or cd >= f) and (t is None or cd <= t):
                        e[(cd, m)] = v
            g = {}
            for d in got["rows"]:
                g[(d[0], d[1])] = g.get((d[0], d[1]), 0) + d[3]
            self.check(name + ": 会員 × 月の合計 ＝ 期待値の CSV", sorted(e.items()), sorted(g.items()))
        else:
            e = {}
            for m in ms:
                for cd, v in self.exp_kaihi.get(m, {}).items():
                    if (f is None or cd >= f) and (t is None or cd <= t):
                        x = e.get(cd, (0, 0))
                        e[cd] = (x[0] + v[0], x[1] + v[1])
            g = {}
            if rep == "R012":
                for d in got["rows"]:
                    x = g.get(d[0], (0, 0))
                    g[d[0]] = (x[0] + 1, x[1] + d[3])
            else:
                for d in got["rows"]:
                    g[d[0]] = g.get(d[0], 0) + d[2]
                e = {k: v[1] for k, v in e.items()}
            self.check(name + ": 医会ごとの%s ＝ 期待値の CSV" % ("件数・金額" if rep == "R012" else "金額"), sorted(e.items()), sorted(g.items()))
        if f is None and t is None and all(m in self.exp_month for m in ms) and ms:
            self.check(name + ": 総合計 ＝ 期待値の月の合計", sum(self.exp_month[m][1] for m in ms), got["total"])

    # ---- 帳票どうし
    def same(self, a, b, what):
        self.check("%s ＝ %s（%s）" % (a, b, what), self.parsed[a]["rows"], self.parsed[b]["rows"])

    def split(self, parts, whole, what="INV-27"):
        rows = [r for p in parts for r in self.parsed[p]["rows"]]
        self.check("%s の和 ＝ %s（%s）" % ("・".join(parts), whole, what), sorted(self.parsed[whole]["rows"]), sorted(rows))

    def sum_months(self, parts, whole):
        s = sum(self.parsed[p]["total"] for p in parts)
        self.check("%s の総合計 ＝ %s の総合計の和（INV-26）" % (whole, "・".join(parts)), s, self.parsed[whole]["total"])

    def inv20(self, names):
        self.check("総合計がそろう（INV-20）: " + "・".join(names), [self.parsed[names[0]]["total"]] * len(names), [self.parsed[n]["total"] for n in names])

    def inv22(self, r12, r13):
        g12 = {k: v[1] for k, v in self.parsed[r12]["groups"].items()}
        g13 = {}
        for d in self.parsed[r13]["rows"]:
            g13[d[0]] = g13.get(d[0], 0) + d[2]
        self.check("%s の医会ごとの合計 ＝ %s の医会ごとの金額（INV-22）" % (r12, r13), sorted(g12.items()), sorted(g13.items()))

    def inv23(self, r11, r12):
        a = sorted((d[0], d[2], d[1], d[3]) for d in self.parsed[r11]["rows"])
        b = sorted((d[1], d[0], d[2], d[3]) for d in self.parsed[r12]["rows"])
        self.check("%s と %s の行の集まりが同じ（INV-23）" % (r11, r12), a, b)

    def all_pdfs(self):
        for n in self.cond:
            self.read(n)

    def finish(self):
        print("ok の数 %d、NG の数 %d" % (self.oks, self.ng))
        if self.ng == 0:
            print("ALL PASSED")
        sys.exit(0 if self.ng == 0 else 1)
