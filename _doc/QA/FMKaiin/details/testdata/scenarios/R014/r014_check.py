"""R014 引落金額確認表の出力（PDF・FB データ・総合振込の Excel）を、期待値と不変条件に照らす部品。
R014-demo・R014-boundary・R014-load の check.py から使う。PDF を読むので、Python には PyMuPDF が要る
（QA_PYTHON に、../../tools/pdf_rep.py の先頭に書いた一時の環境の python.exe を指定する）。

PDF ごとの出力条件は、シナリオの実行の記録（result/result.log）から読む。シナリオを直せば、そのまま追いかける。
"""
import csv
import os
import re
import sys
import zipfile
import xml.etree.ElementTree as ET

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
import pdf_rep  # noqa: E402

LINES = 32
KOZA = {"口座①": 1, "口座②": 2, "口座③": 3, "現金": 9, "支払方法なし": 0}


class Checker:
    def __init__(self, work, dataset):
        self.work, self.ng = work, 0
        self.rep = os.path.join(work, "system", "report", "Hikiotoshi.rep")
        exp = os.path.join(HERE, "..", "..", "expected", dataset)
        self.kaiin, self.month, self.furikomi = {}, {}, {}
        for r in csv.DictReader(open(os.path.join(exp, "hikiotoshi_kaiin.csv"), encoding="utf-8-sig")):
            self.kaiin.setdefault(r["月度"], {})[int(r["会員コード"])] = r
        for r in csv.DictReader(open(os.path.join(exp, "hikiotoshi_month.csv"), encoding="utf-8-sig")):
            self.month[r["月度"]] = r
        for r in csv.DictReader(open(os.path.join(exp, "furikomi.csv"), encoding="utf-8-sig")):
            self.furikomi.setdefault(r["月度"], []).append(r)
        self.table, self.cond = {}, self.conditions()

    def check(self, label, expected, actual):
        if expected == actual:
            print("ok " + label)
        else:
            self.ng += 1
            print("NG " + label + " 期待 " + repr(expected)[:700] + " / 実際 " + repr(actual)[:700])

    # ---- 実行の記録から、PDF ごとの条件を読む
    def conditions(self):
        cond, cur = {}, {}
        for line in open(os.path.join(self.work, "result", "result.log"), encoding="utf-8-sig"):
            m = re.match(r"ok \d+ (\S+) ?(.*?)(?:  \[(.*)\])?$", line.rstrip("\n"))
            if not m:
                continue
            cmd, arg, note = m.groups()
            if cmd == "wait":
                cur["form"] = arg if arg.startswith("FormOut") else cur.get("form")
            elif cmd == "set" and arg.startswith("rdo") and "checked:true" in arg:
                cur["fukusu"] = arg.startswith("rdoFukusu")
            elif cmd == "set":
                k, _, v = arg.partition(" ")
                cur[k] = v
            elif cmd == "show-value" and arg.endswith(".Text"):
                cur[arg[:-5]] = (note or "").replace("値: ", "")
            elif cmd == "expect-value-sql" and arg.startswith("iKaiin"):
                field = arg.split(".")[0]
            elif cmd == "show-sql" and arg.startswith("SELECT MAX(CD_Kaiin)"):
                cur[field] = note.replace("値: ", "")  # 会員の範囲は、コンボの何番目かで選び、その会員コードを SQL で引く
            elif cmd == "show-value" and arg == "repInfo.MaxPage":
                cur["pages"] = int(note.replace("値: ", ""))
            elif cmd == "filedialog" and arg.endswith(".pdf") and cur.get("form") == "FormOutHikiotoshiKakunin2":
                cond[os.path.basename(arg.replace("\\", "/"))[:-4]] = dict(cur)
        return cond

    # ---- 確認表の PDF 1 つを読み、体裁と合計を確かめて、(会員コード, 銀行, 支店, 区分, 番号, 名義, 金額) の並びを返す
    def kakunin(self, name):
        c = self.cond[name]
        pages = pdf_rep.read(os.path.join(self.work, "out", name + ".pdf"), self.rep, "14_HikiotoshiKakunin")
        self.check(name + ": ページ数が、プレビューと同じ", c["pages"], len(pages))
        a = c["iTaishoYM"][:7]
        b = c["iTaishoYMTo"][:7] if c.get("fukusu") else a
        a, b = min(a, b), max(a, b)
        text = lambda ym: "%s年%s月" % (ym[:4], ym[5:])
        title = "対象年月：" + text(a) + ("" if a == b else "～" + text(b))
        rows, code, person, total, bad, outside = [], None, None, None, [], []
        for no, p in enumerate(pages, 1):
            f = {k: pdf_rep.norm(v) for k, v in p.fields.items()}
            if (f.get("FldTitle"), f.get("FldDateYear"), f.get("lbl3")) != ("引落金額確認表", title, "引落金額"):
                bad.append((no, "見出し", f.get("FldTitle"), f.get("FldDateYear"), f.get("lbl3")))
            if f.get("FldPage", "") != ("" if len(pages) == 1 else "%d/%d" % (no, len(pages))):
                bad.append((no, "ページ番号", f.get("FldPage")))
            if not re.fullmatch(r"\d{4}/\d\d/\d\d\d\d:\d\d作成", f.get("FldDate", "")) or not f.get("FldCompanyName"):
                bad.append((no, "作成日時・名称", f.get("FldDate"), f.get("FldCompanyName")))
            outside += [(no,) + tuple(o) for o in p.outside]
            for i, r in enumerate(p.rows):
                v = {k[3:]: pdf_rep.norm(x) for k, x in r.items()}
                if not any(v.values()):
                    continue
                if v["BankKozaType"] == "【総合計】":
                    if total is not None:
                        bad.append((no, i + 1, "総合計が 2 つ"))
                    total = (pdf_rep.num(v["BankKozaNo"]), pdf_rep.num(v["CostTotal"]))
                    continue
                if total is not None:
                    bad.append((no, i + 1, "総合計の後ろに行がある"))
                if v["KaiinCode"]:
                    if code is not None and int(v["KaiinCode"]) == code and i != 0:
                        bad.append((no, i + 1, "同じ会員のコードが、ページの途中でまた出ている"))
                    code, person = int(v["KaiinCode"]), v["KaiinName"]
                elif i == 0:
                    bad.append((no, i + 1, "ページの先頭の行に、会員コードが無い"))
                if not re.fullmatch(r"-?\d{1,3}(,\d{3})*", v["CostTotal"]):
                    bad.append((no, i + 1, "金額の形", v["CostTotal"]))
                # 登録の無い欄は空で出す（QA-009・QA-012 の正しくは）。登録のある欄は桁をそろえる
                if not (re.fullmatch(r"(\d{4})?", v["BankCode"]) and re.fullmatch(r"(\d{3})?", v["BankCodeShiten"]) and re.fullmatch(r"(\d{7})?", v["BankKozaNo"])):
                    bad.append((no, i + 1, "口座の形", code, v["BankCode"], v["BankCodeShiten"], v["BankKozaNo"]))
                rows.append((code, v["BankCode"], v["BankCodeShiten"], v["BankKozaType"], v["BankKozaNo"], v["BankKozaName"], pdf_rep.num(v["CostTotal"]), person))
        # 支払方法が未設定の行は、口座の欄がすべて空になる
        self.check(name + ": 見出し・ページ番号・行の形", [], [x for x in bad if not (x[2] == "口座の形" and x[4:] == ("", "", ""))])
        self.check(name + ": 欄の幅からはみ出した文字が無い", [], outside)
        self.check(name + ": 総合計 ＝ 明細の件数と和", (len(rows), sum(r[6] for r in rows)), total)
        self.check(name + ": 会員コードの順", sorted(r[0] for r in rows), [r[0] for r in rows])
        self.table[name] = rows

        # 期待値（会員ごと・支払方法ごと）
        months = [m for m in self.month if a <= m <= b]
        kf, kt = [int(c[k].split()[0]) if c.get(k, "").strip()[:1].isdigit() else None for k in ("iKaiinFrom", "iKaiinTo")]
        if kf and kt and kf > kt:
            kf, kt = kt, kf
        sf, st = [int(c[k].split("：")[0]) if c.get(k, "")[:1].isdigit() else None for k in ("iShiharaiFrom", "iShiharaiTo")]
        if sf and st and sf > st:
            sf, st = st, sf
        names = [n for n, s in sorted(KOZA.items(), key=lambda x: x[1]) if (sf is None or s >= sf) and (st is None or s <= st)]
        if all(m in self.kaiin for m in months):
            want = {}
            for m in months:
                for cd, r in self.kaiin[m].items():
                    if (kf is None or cd >= kf) and (kt is None or cd <= kt):
                        w = want.setdefault(cd, dict.fromkeys(names, 0))
                        for n in names:
                            w[n] += int(r[n])
            got = {}
            for r in rows:
                got.setdefault(r[0], []).append(r[6])
            # 0 円は、期待値の表では「行が無い」と区別が付かないので、外して比べる。並びは支払方法の順
            z = lambda xs: [x for x in xs if x != 0]
            diff = [(cd, z(want.get(cd, {}).values()), z(got.get(cd, []))) for cd in sorted(set(want) | set(got)) if z(want.get(cd, {}).values()) != z(got.get(cd, []))]
            self.check(name + ": 会員ごと・支払方法ごとの金額（期待値 %d 人）" % len(want), [], diff)
            if len(names) == 5:
                self.check(name + ": 出ている会員", sorted(want), sorted(got))
        if kf is None and kt is None:
            self.check(name + ": 総合計の金額が、期待値の月の合計と同じ", sum(int(self.month[m][n]) for m in months for n in names), total[1])
        return rows

    def same(self, a, b, what):
        self.check("%s ＝ %s（%s）" % (a, b, what), self.table[a], self.table[b])

    def split(self, a, b, whole):
        self.check("%s ＋ %s ＝ %s（INV-27）" % (a, b, whole), self.table[whole], self.table[a] + self.table[b])

    def months(self, parts, whole):
        s = lambda n: sum(r[6] for r in self.table[n])
        self.check("%s ＝ %s の和（INV-26）" % (whole, "・".join(parts)), sum(s(n) for n in parts), s(whole))
        add = {}
        for n in parts:
            for r in self.table[n]:
                k = (r[0],) + r[1:6]
                add[k] = add.get(k, 0) + r[6]
        self.check("%s の会員 × 口座ごとの金額 ＝ 1 か月ずつの和" % whole, add, {(r[0],) + r[1:6]: r[6] for r in self.table[whole]})

    # ---- FB データ（INV-10・11・13・14・16）。確認表は、支払方法を口座①〜③に絞った、その月だけのもの
    def fb(self, ym, name):
        t = ym.replace("/", "")
        data = open(os.path.join(self.work, "out", "fb-%s.txt" % t), "rb").read()
        recs = [x for x in data.split(b"\r\n") if x]
        self.check("FB %s: 120 バイト" % ym, set([120]), set(len(x) for x in recs))
        d = [x.decode("cp932") for x in recs]  # 半角カナだけなので、1 文字 1 バイト
        rows = [(int(x[91:111]), x[1:5], x[20:23], {"1": "普通", "2": "当座"}.get(x[42]), x[43:50], pdf_rep.norm(x[50:80]), int(x[80:90])) for x in d if x[0] == "2"]
        kaku = [r[:7] for r in self.table[name] if r[6] > 0]
        self.check("FB %s ＝ %s の 0 円より大きい行（会員・金額・並び・件数。INV-13・16）" % (ym, name), [(r[0], r[6]) for r in kaku], [(r[0], r[6]) for r in rows])
        self.check("FB %s ＝ %s の口座（銀行・支店・区分・番号・名義。INV-14。違う行だけ: 確認表, FB）" % (ym, name), [], [(x, y) for x, y in zip(kaku, rows) if x != y])
        trail = [x for x in d if x[0] == "8"][0]
        self.check("FB %s: トレーラーの件数と金額（INV-10）" % ym, (len(rows), sum(r[6] for r in rows)), (int(trail[1:7]), int(trail[7:19])))
        e = self.month[ym]
        self.check("FB %s: 期待値の件数と金額" % ym, (int(e["FBの件数"]), int(e["FBの金額"])), (len(rows), sum(r[6] for r in rows)))
        self.fbsum = sum(r[6] for r in rows)

    # ---- 総合振込（INV-30）
    def souhuri(self, ym, name):
        path = os.path.join(self.work, "out", "furikomi-%s.xlsx" % ym.replace("/", ""))
        ns = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}
        z = zipfile.ZipFile(path)
        strs = ["".join(t.text or "" for t in si.iter("{%s}t" % ns["m"])) for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall("m:si", ns)]
        cell, formula = {}, {}
        for c in ET.fromstring(z.read("xl/worksheets/sheet1.xml")).iter("{%s}c" % ns["m"]):
            v = c.findtext("m:v", None, ns)
            if v is not None:
                cell[c.get("r")] = strs[int(v)] if c.get("t") == "s" else v
            if c.find("m:f", ns) is not None:
                formula[c.get("r")] = c.findtext("m:f", None, ns)
        i, costs, fees = 4, [], []
        while "B%d" % i in cell:
            costs.append((int(cell["A%d" % i]), int(float(cell["I%d" % i])), int(float(cell["J%d" % i]))))
            i += 1
        total = [f for k, f in formula.items() if k[0] == "I" and f.startswith("SUM(I4:I")]
        self.check("総合振込 %s: 合計の式が、全部の明細を含む" % ym, True, len(total) == 1 and int(total[0][8:-1]) >= i - 1)
        s = sum(c[1] for c in costs)
        self.check("総合振込 %s の合計 ＝ %s の総合計（INV-30）" % (ym, name), sum(r[6] for r in self.table[name]), s)
        self.check("総合振込 %s: 属性ごとの金額・手数料が期待値と同じ" % ym, sorted((int(r["会費属性"]), int(r["金額"]), int(r["手数料"])) for r in self.furikomi[ym]), sorted(costs))
        minus = int(self.month[ym]["マイナスの合計"])
        self.check("総合振込 %s ＝ FB ＋ マイナスの件の合計（INV-31。D-10）" % ym, self.fbsum + minus, s)

    # ---- ほかの引落の帳票の総合計（INV-20）と、会員ごとの合計（INV-21）
    def others(self, prefix, name, tags):
        rows = self.table[name]
        for tag, rep in tags:
            pages = pdf_rep.read(os.path.join(self.work, "out", "%s-%s.pdf" % (prefix, tag)), self.rep, rep)
            want = sum(r[6] for r in rows)
            hit = [v for p in pages for r in p.rows if any("総合計" in pdf_rep.norm(x) for x in r.values()) for v in r.values() if re.fullmatch(r"-?[\d,]+", pdf_rep.norm(v))]
            self.check("%s-%s の総合計 ＝ %s の総合計（INV-20）" % (prefix, tag, name), True, want in [pdf_rep.num(v) for v in hit])
            if tag.startswith("kaiinmeisai"):
                per, code = {}, None
                for p in pages:
                    for r in p.rows:
                        v = {k: pdf_rep.norm(x) for k, x in r.items()}
                        cd = v.get("FldCodeKaiin", "")
                        if re.fullmatch(r"\d{6}", cd):
                            code = int(cd)
                        if any("会員計" in x for x in v.values()):
                            per[code] = [pdf_rep.num(x) for x in v.values() if re.fullmatch(r"-?[\d,]+", x)][-1]
                self.check("%s-%s の会員計 ＝ %s の会員ごとの和（INV-21）" % (prefix, tag, name), self.per_kaiin(name), per)

    def per_kaiin(self, name):
        d = {}
        for r in self.table[name]:
            d[r[0]] = d.get(r[0], 0) + r[6]
        return d

    def grid(self, ym, name):
        """引落データの画面の一覧の、会員ごとの金額（INV-20・21）。"""
        with open(os.path.join(self.work, "out", "grid-%s.tsv" % ym.replace("/", "")), encoding="utf-8") as f:
            data = [line.rstrip("\n").split("\t") for line in f]
        cd, cost = data[0].index("CD_Kaiin"), data[0].index("F_Hiki_CostTotal")
        self.check("引落データの画面 %s の一覧 ＝ %s の会員ごとの和（INV-20・21）" % (ym, name), self.per_kaiin(name), {int(r[cd]): int(float(r[cost])) for r in data[1:]})

    def seikyu(self, pdf, name):
        """未入金者用請求書の、会員ごとの合計（INV-21）。会員コードは、宛名の近くの 6 桁の数字。"""
        path = os.path.join(self.work, "out", pdf + ".pdf")
        got = {}
        for (h, ws), p in zip(pdf_rep.words(path), pdf_rep.read(path, self.rep, "15_SeikyuMinyukin")):
            code = [int(w[4]) for w in ws if re.fullmatch(r"\d{6}", w[4])][0]
            total = pdf_rep.num(p.fields.get("FldCostTotal", ""))
            if total is not None:
                got[code] = total  # 2 ページ以上の会員は、どのページにも同じ合計が出る
        # 0 円の会員の請求書を出すかどうかは、この帳票の検査では見ない（未入金者用請求書の検査で見る）
        z = lambda d: {k: v for k, v in d.items() if v != 0}
        self.check("%s の合計 ＝ %s の会員ごとの和（INV-21）" % (pdf, name), z(self.per_kaiin(name)), z(got))

    def finish(self):
        if self.ng == 0:
            print("ALL PASSED")
        sys.exit(0 if self.ng == 0 else 1)
