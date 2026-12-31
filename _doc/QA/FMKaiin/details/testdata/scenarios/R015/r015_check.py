"""R015・R016・R017 の PDF を、期待値（testdata/expected）と、流した後の作業フォルダーの DB に照らす。

使い方: python r015_check.py <作業フォルダー> <組: demo|boundary|load>  …シナリオごとの check.py から呼ぶ
DB は、作業フォルダーの Data.db を dbq.ps1 で読む（32 ビットの PowerShell。QaHidden.exe 経由）。
"""
import collections
import os
import re
import subprocess
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import r015_lib as g  # noqa: E402

KOZA_COLS = {1: "口座①", 2: "口座②", 3: "口座③", 9: "現金", 0: "支払方法なし"}


def dbq(work, name, sql):
    out = os.path.join(work, "r015-" + name + ".tsv")
    qh = os.path.join(os.path.dirname(work), "_driver", "QaHidden.exe")
    subprocess.run([qh, r"C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe", "-NoProfile", "-NonInteractive",
                    "-ExecutionPolicy", "Bypass", "-File", os.path.join(HERE, "dbq.ps1"), os.path.join(work, "Data.db"), out, sql],
                   check=True)
    return g.tsv(out)


class Ctx:
    def __init__(self, work, dataset):
        self.work, self.ds, self.ng = work, dataset, g.Ng()
        self.hiki = dbq(work, "hiki", "SELECT k.CD_Kaiin, h.Hiki_DateYM, h.ID_Kaihi, h.Hiki_Shiharai, h.Hiki_Cost, f.CD_Kaihi, f.Kaihi_Name"
                        " FROM (t_hikiotoshi h INNER JOIN t_kaiin k ON h.ID_Kaiin = k.ID_Kaiin) LEFT JOIN t_kaihi f ON h.ID_Kaihi = f.ID_Kaihi")
        self.kaihi = {r["ID_Kaihi"]: r for r in dbq(work, "kaihi", "SELECT f.ID_Kaihi, f.CD_Kaihi, f.Kaihi_Name, f.Kaihi_GunCode, f.Kaihi_BankCode, f.Kaihi_BankCodeShiten,"
                                                    " f.Kaihi_BankKozaNo, f.Kaihi_BankKozaNameKana, b.BCD_FullName, b.BCD_NameShiten FROM t_kaihi f LEFT JOIN t_bank_code b"
                                                    " ON (f.Kaihi_BankCode = b.BCD_Code AND f.Kaihi_BankCodeShiten = b.BCD_CodeShiten)")}
        self.kaiin = {int(r["CD_Kaiin"]): r for r in dbq(work, "kaiin", "SELECT k.CD_Kaiin, k.Kaiin_TypeZaiseki, k.Kaiin_DateNyukai, k.Kaiin_DateTaikai, i.IRK_Code,"
                                                          " k.Kaiin_BankCode1, k.Kaiin_BankShitenCode1, k.Kaiin_BankCode2, k.Kaiin_BankShitenCode2, k.Kaiin_BankCode3, k.Kaiin_BankShitenCode3,"
                                                          " b1.BCD_FullName AS B1, b1.BCD_NameShiten AS S1, b2.BCD_FullName AS B2, b2.BCD_NameShiten AS S2, b3.BCD_FullName AS B3, b3.BCD_NameShiten AS S3"
                                                          " FROM (((t_kaiin k LEFT JOIN t_iryokikan i ON k.ID_Iryokikan = i.ID_Iryokikan)"
                                                          " LEFT JOIN t_bank_code b1 ON (k.Kaiin_BankCode1 = b1.BCD_Code AND k.Kaiin_BankShitenCode1 = b1.BCD_CodeShiten))"
                                                          " LEFT JOIN t_bank_code b2 ON (k.Kaiin_BankCode2 = b2.BCD_Code AND k.Kaiin_BankShitenCode2 = b2.BCD_CodeShiten))"
                                                          " LEFT JOIN t_bank_code b3 ON (k.Kaiin_BankCode3 = b3.BCD_Code AND k.Kaiin_BankShitenCode3 = b3.BCD_CodeShiten)")}
        self.banks = {int(r["BCD_Code"]): r["BCD_FullName"] for r in dbq(work, "banks", "SELECT BCD_Code, BCD_FullName FROM t_bank_code")}
        self.cond = self.conditions()

    def bank_names(self, k, n):
        """会員の口座 n の銀行名・支店名。マスターに無いコードには印を出し、未登録は空（QA-009・QA-178）"""
        if k["B%d" % n]:
            return (k["B%d" % n], k["S%d" % n] or "")
        code, shiten = int(k["Kaiin_BankCode%d" % n] or 0), int(k["Kaiin_BankShitenCode%d" % n] or 0)
        if code == 0 and shiten == 0:
            return ("", "")
        name = self.banks.get(code) or ("＊銀行不明＊" if code else "")
        return (name, "" if shiten == 0 and code in self.banks else "＊支店不明＊")

    def check(self, *a):
        self.ng.check(*a)

    def pdf(self, name):
        return os.path.join(self.work, "out", name + ".pdf")

    def conditions(self):
        """result.log から、出力ごとのページ数と、選んだ会員・支払方法などを読む。"""
        cond, cur, last = {}, {}, None
        for line in open(os.path.join(self.work, "result", "result.log"), encoding="utf-8-sig"):
            m = re.match(r"ok \d+ (\S+) ?(.*?)(?:  \[(.*)\])?$", line.rstrip("\n"))
            if not m:
                continue
            cmd, arg, note = m.groups()
            note = (note or "").replace("値: ", "")
            if cmd == "set" and arg.startswith("rdo") and "checked:true" in arg:
                cur["fuku"] = arg.startswith("rdoFukusu")
            elif cmd == "set":
                k, _, v = arg.partition(" ")
                cur[k] = v
                if v == "index:-1":
                    cur[k] = None
                last = k
            elif cmd == "show-sql" and arg.startswith("SELECT MAX(CD_Kaiin)"):
                cur[last] = int(note)
            elif cmd == "show-value" and arg.endswith(".Text") and arg[:-5] in ("iShiharaiFrom", "iShiharaiTo", "iZaisekiFrom", "iZaisekiTo", "iIryoFrom", "iIryoTo"):
                cur[arg[:-5]] = int(note.split("：")[0])
            elif cmd == "show-value" and arg == "repInfo.MaxPage":
                cur["pages"] = int(note)
            elif cmd == "filedialog" and arg.endswith(".pdf"):
                cond[os.path.basename(arg.replace("\\", "/"))[:-4]] = dict(cur)
        return cond

    # ---- 範囲
    @staticmethod
    def rng(a, b):
        if a is not None and b is not None and a > b:
            a, b = b, a
        return lambda x: (a is None or x >= a) and (b is None or x <= b)

    # ================= R015
    def seikyu(self, name):
        c = self.cond[name]
        ym = c["iTaishoYM"][:7].replace("/", "/")
        pages = g.read_seikyu(self.pdf(name))
        self.check(name + ": ページ数がプレビューと同じ", c["pages"], len(pages))
        kin = self.rng(c.get("iKaiinFrom"), c.get("iKaiinTo"))
        sh = self.rng(c.get("iShiharaiFrom"), c.get("iShiharaiTo"))
        # DB の行（期待）
        want = {}
        for r in self.hiki:
            if r["Hiki_DateYM"][:7] == ym and kin(int(r["CD_Kaiin"])) and sh(int(r["Hiki_Shiharai"])):
                want.setdefault(int(r["CD_Kaiin"]), []).append((r["CD_Kaihi"], r["Kaihi_Name"], int(float(r["Hiki_Cost"]))))
        got, bad, order = {}, [], []
        y, m = int(ym[:4]), int(ym[5:])
        title = "令和%02d年%02d月分" % (y - 2018, m)
        for i, p in enumerate(pages, 1):
            cd = int(p.get("code") or 0)
            if not order or order[-1] != cd:
                order.append(cd)
            got.setdefault(cd, {"rows": [], "totals": set(), "pages": []})
            got[cd]["rows"] += p["rows"]
            got[cd]["totals"].add(p["total"])
            got[cd]["pages"].append(p["page"])
            if p.get("title") != title or p.get("head", "").split("月分")[0].strip() != str(m):
                bad.append((i, "題", p.get("title"), p.get("head")))
            for r in p["rows"]:
                if r[2] is None:
                    bad.append((i, "金額が読めない", r))
        self.check(name + ": 題と文面の月", [], bad)
        self.check(name + ": 会員コードの順・会員ごとにまとまる", sorted(set(order)), order)
        # 会員ごと
        diff, pg = [], []
        for cd in sorted(set(want) | set(got)):
            w = sorted((str(a), b, x) for a, b, x in want.get(cd, []))
            gg = got.get(cd)
            if gg is None:
                diff.append((cd, "出ていない", sum(x for _, _, x in w)))
                continue
            gr = sorted(gg["rows"])
            w = [(a, (gr[i][1] if i < len(gr) and gr[i][1].endswith("…") and b.startswith(gr[i][1][:-1]) else b), x) for i, (a, b, x) in enumerate(w)]
            if w != gr:
                diff.append((cd, "明細", w, gr))
            if gg["totals"] != {sum(x for _, _, x in w)}:
                diff.append((cd, "合計", sum(x for _, _, x in w), gg["totals"]))
            codes = [r[0] for r in gg["rows"]]
            if codes != sorted(codes, key=int):
                diff.append((cd, "会費コードの順", codes))
            n = len(gg["pages"])
            if gg["pages"] != ([""] if n == 1 else ["%d/%d" % (k, n) for k in range(1, n + 1)]):
                pg.append((cd, gg["pages"]))
            if n != -(-len(w) // 10):
                pg.append((cd, "ページ数", n, len(w)))
        self.check(name + ": 会員ごとの明細・合計 ＝ DB の引落データ（%d 人）" % len(want), [], diff)
        self.check(name + ": 会員ごとのページ数（10 行ごと）とページ番号", [], pg)
        self.seikyu_tables = getattr(self, "seikyu_tables", {})
        self.seikyu_tables[name] = {cd: (sorted(v["rows"]), tuple(sorted(v["totals"], key=str))) for cd, v in got.items()}
        return got

    def seikyu_expected(self, name):
        """期待値 hikiotoshi_kaiin・pages と比べる（支払方法の指定なしのときだけ）。"""
        c = self.cond[name]
        ym = c["iTaishoYM"][:7]
        kin = self.rng(c.get("iKaiinFrom"), c.get("iKaiinTo"))
        got = self.seikyu_tables[name]
        exp = {int(r["会員コード"]): int(r["合計"]) for r in g.expected(self.ds, "hikiotoshi_kaiin") if r["月度"] == ym and kin(int(r["会員コード"]))}
        self.check(name + ": 会員ごとの合計 ＝ 期待値 hikiotoshi_kaiin", exp, {cd: v[1][0] for cd, v in got.items()})
        pe = {int(r["会員コード"]): int(r["未入金者用請求書"]) for r in g.expected(self.ds, "pages") if r["月度"] == ym and kin(int(r["会員コード"]))}
        self.check(name + ": 会員ごとのページ数 ＝ 期待値 pages", pe, {cd: -(-len(v[0]) // 10) for cd, v in got.items()})

    def same(self, kind, a, b, what):
        t = getattr(self, kind + "_tables")
        self.check("%s ＝ %s（%s）" % (a, b, what), t[a], t[b])

    def union(self, kind, parts, whole, what):
        t = getattr(self, kind + "_tables")
        u = {}
        for p in parts:
            for k, v in t[p].items():
                self.check("%s: %s が重ならない" % (what, k), False, k in u) if k in u else None
                u[k] = v
        self.check("%s ＝ %s（%s）" % ("＋".join(parts), whole, what), t[whole], u)

    # ================= R016
    def choshu(self, name):
        c = self.cond[name]
        y = int(c["iTaishoYear"][:4])
        pages = g.read_choshu(self.pdf(name))
        self.check(name + ": ページ数がプレビューと同じ", c["pages"], len(pages))
        kin = self.rng(c.get("iKaiinFrom"), c.get("iKaiinTo"))
        zai = self.rng(c.get("iZaisekiFrom"), c.get("iZaisekiTo"))
        irk = c.get("iIryoFrom"), c.get("iIryoTo")
        irng = self.rng(irk[0], irk[1])  # 医療機関の欄の文字はコード
        # 期待（DB の行から。在籍期間の外の月は数えない＝いまの作り。⑦）
        want = {}
        for r in self.hiki:
            yy, mm = int(r["Hiki_DateYM"][:4]), int(r["Hiki_DateYM"][5:7])
            cd = int(r["CD_Kaiin"])
            k = self.kaiin[cd]
            if yy != y or not kin(cd) or not zai(int(k["Kaiin_TypeZaiseki"])):
                continue
            if (irk[0] is not None or irk[1] is not None) and not (k["IRK_Code"] and irng(int(k["IRK_Code"]))):
                continue
            key = (cd, int(r["Hiki_Shiharai"]))
            # 会費 ID ごと（名前が同じ別の会費がある。負荷用の「日医調整金」など）
            want.setdefault(key, {}).setdefault((r["ID_Kaihi"], r["Kaihi_Name"]), {}).setdefault(mm, []).append(int(float(r["Hiki_Cost"])))
        # 出力を、会員 × 支払方法の組に分ける（組ごとにページ番号が 1 から）
        groups, bad = [], []
        for i, p in enumerate(pages, 1):
            if p.get("year") != "%d年分" % y:
                bad.append((i, "年", p.get("year")))
            if p.get("collide"):
                bad.append((i, "同じ月の欄に 2 つの値（字があふれて重なった）", p["collide"]))
            if not groups or p["page"] in ("", ) or p["page"].startswith("1/") or groups[-1]["code"] != p.get("code"):
                groups.append({"code": p.get("code"), "pages": [], "rows": [], "col": [], "total": [], "disp": [], "bank": set()})
            gp = groups[-1]
            gp["pages"].append(p["page"])
            gp["rows"] += p["rows"]
            gp["col"].append(p.get("coltotal"))
            gp["disp"].append(p.get("totaldisp"))
            gp["bank"].add((p.get("bank", ""), p.get("shiten", "")))
        self.check(name + ": 年の表示・欄の重なり", [], bad)
        # 組ごとの中のつじつま（INV-42）
        inner = []
        for gp in groups:
            n = len(gp["pages"])
            if gp["pages"] != ([""] if n == 1 else ["%d/%d" % (k, n) for k in range(1, n + 1)]):
                inner.append((gp["code"], "ページ番号", gp["pages"]))
            for nm, cells, tot in gp["rows"]:
                if sum(x or 0 for x in cells) != tot:
                    inner.append((gp["code"], "行の 12 か月の和 ≠ 行の合計", nm, cells, tot))
            col = [sum((r[1][k] or 0) for r in gp["rows"]) for k in range(12)]
            tot = sum(r[2] or 0 for r in gp["rows"])
            for ct in gp["col"]:
                if ct is None or [x or 0 for x in ct[1]] != col or ct[2] != tot:
                    inner.append((gp["code"], "【合計】の行 ≠ 列の和", ct, col, tot))
            if set(gp["disp"]) != {tot}:
                inner.append((gp["code"], "年間徴収金額 ≠ 合計", gp["disp"], tot))
            if len(gp["rows"]) > 15 * n or (n > 1 and len(gp["rows"]) <= 15 * (n - 1)):
                inner.append((gp["code"], "15 行ごとの改ページ", n, len(gp["rows"])))
        self.check(name + ": 組ごとに、行の和・列の和・総額・ページ番号が合う（INV-42）", [], inner)
        # DB と比べる。組の並びは、会員コード、支払方法（0・1・2・3・9）の順
        keys = sorted(want)
        self.check(name + ": 組（会員 × 支払方法）の並びと数", [("%06d" % k[0]) for k in keys], [gp["code"] for gp in groups])
        diff, banks = [], []
        for key, gp in zip(keys, groups):
            cd, s = key
            k = self.kaiin[cd]
            ny = k["Kaiin_DateNyukai"]
            ta = k["Kaiin_DateTaikai"]
            lo = int(ny[5:7]) if ny and int(ny[:4]) == y else 0
            hi = int(ta[5:7]) if ta and k["Kaiin_TypeZaiseki"] == "3" and int(ta[:4]) == y else 13
            w = []
            for (_, nm), months in want[key].items():
                cells = [None] * 12
                for mm, xs in months.items():
                    if lo <= mm <= hi:
                        cells[mm - 1] = sum(xs)
                for mm in range(1, 13):
                    if cells[mm - 1] is None and lo <= mm <= hi:
                        cells[mm - 1] = 0
                    if not (lo <= mm <= hi):
                        cells[mm - 1] = None
                w.append((nm, tuple(cells), sum(x or 0 for x in cells)))
            gr = [(nm, tuple(cells), tot) for nm, cells, tot in gp["rows"]]
            short = [gn for gn, _, _ in gr if gn.endswith("…")]
            w = [(next((gn for gn in short if nm.startswith(gn[:-1])), nm), c_, t_) for nm, c_, t_ in w]
            cw, cg = collections.Counter(w), collections.Counter(gr)
            if cw != cg:
                diff.append((cd, s, {"DB だけ": sorted((cw - cg).elements(), key=str), "帳票だけ": sorted((cg - cw).elements(), key=str)}))
            bank = self.bank_names(k, s) if s in (1, 2, 3) else ("", "")
            if gp["bank"] != {(bank[0] or "", bank[1] or "")}:
                banks.append((cd, s, bank, gp["bank"]))
        self.check(name + ": 会費ごと・月ごとの金額 ＝ DB の引落データ（同じ会費・月の行は和。在籍期間の外の月は空欄）", [], diff)
        self.check(name + ": 銀行名・支店名 ＝ その支払方法の口座（現金と支払方法なしは空）", [], banks)
        self.choshu_tables = getattr(self, "choshu_tables", {})
        self.choshu_tables[name] = {("%s#%d" % (gp["code"], i)): (gp["rows"], gp["disp"][0]) for i, gp in enumerate(groups)}
        self.choshu_groups = getattr(self, "choshu_groups", {})
        self.choshu_groups[name] = dict(zip(keys, groups))
        return groups

    def iryo_codes(self):
        if not hasattr(self, "_iryo"):
            self._iryo = [int(r["IRK_Code"]) for r in dbq(self.work, "iryo", "SELECT IRK_Code FROM t_iryokikan")]
        return self._iryo

    def choshu_expected(self, name):
        """期待値 choshu_year（直接入れた月の実績）と比べる。合計は「うち在籍期間の中」（QA-039）。"""
        y = self.cond[name]["iTaishoYear"][:4]
        exp = {(int(r["会員コード"]), int(r["支払方法"])): (int(r["うち在籍期間の中"]), int(r["合計"])) for r in g.expected(self.ds, "choshu_year") if r["年"] == y}
        got = {k: gp["disp"][0] for k, gp in self.choshu_groups[name].items()}
        self.check(name + ": 会員 × 支払方法の総額 ＝ 期待値 choshu_year の「うち在籍期間の中」", {k: v[0] for k, v in exp.items()}, got)
        out = {k: v for k, v in exp.items() if v[0] != v[1]}
        print("info %s: 在籍期間の外の引落で、帳票が合計に入れない額（QA-039）: %s" % (name, {k: v[1] - v[0] for k, v in out.items()}))

    # ================= R017
    def koza(self, name, use_expected=True):
        # use_expected=False: 期待値の表が期間の一部の月しか持たないとき（負荷用の長い期間）は DB とだけ照らす
        c = self.cond[name]
        a = c["iTaishoYM"][:7]
        b = c["iTaishoYMTo"][:7] if c.get("fuku") else a
        a, b = min(a, b), max(a, b)
        rows, heads = g.read_koza(self.pdf(name))
        self.check(name + ": ページ数がプレビューと同じ", c["pages"], len(heads))
        t = lambda ym: "%s年%s月" % (ym[:4], ym[5:])
        self.check(name + ": 見出しの対象年月", ["対象年月：" + t(a) + ("" if a == b else "～" + t(b))] * len(heads), [h.get("ym", "").replace(" ", "") for h in heads])
        n = len(heads)
        self.check(name + ": ページ番号", [("" if n == 1 else "%d/%d" % (i, n)) for i in range(1, n + 1)], [h.get("foot", "").split(" ")[-1] if "/" in h.get("foot", "").split(" ")[-1] else "" for h in heads])
        # DB から: 期間の会費ごとの和
        want = {}
        for r in self.hiki:
            if a <= r["Hiki_DateYM"][:7] <= b and r["ID_Kaihi"] in self.kaihi:
                want[r["ID_Kaihi"]] = want.get(r["ID_Kaihi"], 0) + int(float(r["Hiki_Cost"]))
        kh = self.kaihi
        order = sorted(want, key=lambda i: (int(kh[i]["Kaihi_GunCode"] or 0), int(kh[i]["CD_Kaihi"])))
        gun = [i for i in order if int(kh[i]["Kaihi_GunCode"] or 0) > 0]
        etc = [i for i in order if int(kh[i]["Kaihi_GunCode"] or 0) <= 0]

        def line(i):
            # 振込先の銀行が未登録の会費は、銀行コード・支店コードも空が正しい。口座番号だけが未登録のときも、口座番号は空が正しい（QA-012）
            k = kh[i]
            ok = bool(k["BCD_FullName"])
            return ("row", k["Kaihi_GunCode"] if int(k["Kaihi_GunCode"] or 0) > 0 else "", k["Kaihi_Name"],
                    k["Kaihi_BankCode"].zfill(4) if ok else "", k["BCD_FullName"] if ok else "",
                    k["Kaihi_BankCodeShiten"].zfill(3) if ok else "", k["BCD_NameShiten"] if ok else "",
                    k["Kaihi_BankKozaNo"].strip().zfill(7) if ok and k["Kaihi_BankKozaNo"].strip() else "", k["Kaihi_BankKozaNameKana"] if ok else "", want[i])
        exp, g_ = [], None
        for i in gun:
            if g_ is not None and kh[i]["Kaihi_GunCode"] != g_:
                exp.append(("sub",) + ("",) * 8 + (sum(want[j] for j in gun if kh[j]["Kaihi_GunCode"] == g_),))
            g_ = kh[i]["Kaihi_GunCode"]
            exp.append(line(i))
        if gun:
            exp.append(("sub",) + ("",) * 8 + (sum(want[j] for j in gun if kh[j]["Kaihi_GunCode"] == g_),))
        for i in etc:
            exp.append(line(i))
        if etc:
            exp.append(("sub",) + ("",) * 8 + (sum(want[j] for j in etc),))
        exp.append(("total",) + ("",) * 8 + (sum(want.values()),))
        got = [tuple(x if not isinstance(x, str) else x.replace(" ", "") for x in r[1:]) for r in rows]
        exp = [tuple(x if not isinstance(x, str) else x.replace(" ", "").replace("\u3000", "\u3000") for x in r) for r in exp]
        got = [tuple(x.replace("\u3000", "") if isinstance(x, str) else x for x in r) for r in got]
        exp = [tuple(x.replace("\u3000", "") if isinstance(x, str) else x for x in r) for r in exp]
        diff = [(i, e, gg) for i, (e, gg) in enumerate(zip(exp, got)) if e != gg]
        self.check(name + ": 行の並び・会費群・名称・口座・金額・小計・総合計 ＝ DB（%d 行）" % len(exp), (len(exp), []), (len(got), diff[:8]))
        # 期待値（hikiotoshi_kaihi・hikiotoshi_month）
        ek = {}
        for r in g.expected(self.ds, "hikiotoshi_kaihi"):
            if a <= r["月度"] <= b:
                ek[r["会費名"]] = ek.get(r["会費名"], 0) + int(r["金額"])
        months = [r for r in g.expected(self.ds, "hikiotoshi_month") if a <= r["月度"] <= b]
        if months and use_expected:
            gk = {}
            for r in rows:
                if r[1] == "row":
                    gk[r[3]] = gk.get(r[3], 0) + r[10]
            self.check(name + ": 会費ごとの金額 ＝ 期待値 hikiotoshi_kaihi（INV-22）", {k.replace(" ", ""): v for k, v in ek.items()}, {k.replace(" ", ""): v for k, v in gk.items()})
            self.check(name + ": 総合計 ＝ 期待値 hikiotoshi_month の合計（INV-20）", sum(int(r["合計"]) for r in months), [r[10] for r in rows if r[1] == "total"][0])
        self.koza_tables = getattr(self, "koza_tables", {})
        self.koza_tables[name] = {r[3]: r[10] for r in rows if r[1] == "row"}
        self.koza_tables[name]["【総合計】"] = [r[10] for r in rows if r[1] == "total"][0]
        return rows

    def koza_months(self, parts, whole):
        t = self.koza_tables
        add = {}
        for p in parts:
            for k, v in t[p].items():
                add[k] = add.get(k, 0) + v
        self.check("%s ＝ %s の和（INV-26）" % (whole, "・".join(parts)), add, t[whole])

    def finish(self):
        return self.ng.finish()
