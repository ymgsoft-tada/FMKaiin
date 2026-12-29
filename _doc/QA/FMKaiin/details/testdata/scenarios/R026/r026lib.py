# 市民病院会費請求（R026）の xlsx を、ファイルを直に読んで期待値 CSV（shimin.csv）と照らす。R026-*.check.py から使う
import csv, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import xraw

def _exp_dir():
    for d in (os.path.join(HERE, "..", "..", "expected"),
              r"d:\client\ymg_net4.6\Ishikai\FMKaiin\_doc\QA\FMKaiin\details\testdata\expected"):
        if os.path.isdir(d):
            return os.path.normpath(d)
    raise RuntimeError("expected が見つからない")

PERIOD = {1: ("Ⅰ期", [4, 5, 6, 7]), 2: ("Ⅱ期", [8, 9, 10, 11]), 3: ("Ⅲ期", [12, 1, 2, 3])}
IKAI = {"Ken": "県医", "Shi": "市医"}

class Checker:
    def __init__(self):
        self.ng = 0
    def ck(self, label, exp, act):
        if exp == act:
            print("ok ", label, act if len(str(act)) < 80 else "")
        else:
            self.ng += 1
            print("NG ", label, "期待", str(exp)[:600], "/ 実際", str(act)[:600])

def expected(sett, year, period, ikai, override=None):
    rows = []
    for r in csv.DictReader(open(os.path.join(_exp_dir(), sett, "shimin.csv"), encoding="utf-8-sig")):
        if int(r["年度"]) == year and int(r["期"]) == period and r["医会"] == ikai:
            v = [None if r[f"{i}か月目"] == "-" else int(r[f"{i}か月目"]) for i in range(1, 5)]
            rows.append((int(r["会員コード"]), r["氏名"], v))
    rows.sort()
    if override:
        rows = override(rows)
    return [(n, v) for _, n, v in rows]

def num(v):
    if v is None:
        return None
    try:
        f = float(v)
        return int(f) if f == int(f) else f
    except ValueError:
        return v

def check(c, path, sett, year, period, ikai_key, override=None, label=None, shown_year=None):
    label = label or os.path.basename(path)
    ikai = IKAI[ikai_key]
    sheets = xraw.load(path)
    c.ck(f"{label} シートは 1 枚で「{ikai}」", [ikai], [s["name"] for s in sheets])
    sh = sheets[0]; cells = sh["cells"]
    val = lambda a: None if a not in cells else cells[a]["v"]
    fml = lambda a: None if a not in cells else cells[a]["f"]
    pname, months = PERIOD[period]
    c.ck(f"{label} 年度 A3", f"{shown_year or year}年度", val("A3"))
    c.ck(f"{label} 見出し B4:F4", [f"{m}月" for m in months] + [f"{pname}計"], [val(f"{x}4") for x in "BCDEF"])
    c.ck(f"{label} 題名 A1 に医会の名前", True, (ikai == "県医" and "神奈川県医師会" in str(val("A1"))) or (ikai == "市医" and "藤沢市医師会" in str(val("A1"))))
    exp = expected(sett, year, period, ikai, override)
    act = []
    r = 5
    while val(f"A{r}") not in (None, "合計"):
        act.append((val(f"A{r}"), [None if val(f"{x}{r}") == "-" else num(val(f"{x}{r}")) for x in "BCDE"]))
        c.ck(f"{label} 行{r} 期計の式", f"SUM(B{r}:E{r})", fml(f"F{r}"))
        r += 1
    c.ck(f"{label} 明細（氏名と 4 か月）", exp, act)
    t = r
    c.ck(f"{label} 合計の行の位置", 5 + len(exp), t)
    c.ck(f"{label} 合計の見出し", "合計", val(f"A{t}"))
    last = t - 1
    for x in "BCDEF":
        want = f"SUM({x}5)" if last == 5 else f"SUM({x}5:{x}{last})"
        c.ck(f"{label} 合計 {x}{t} の式", want, fml(f"{x}{t}"))
    pa = [v for n, v in sh["defined"] if n == "_xlnm.Print_Area"]
    c.ck(f"{label} 印刷範囲が合計の行まで", [f"'{ikai}'!$A$1:$G${t}"], [p if p.startswith("'") else "'" + p.replace("!", "'!", 1) for p in pa])
    # 計算した値（手で）
    tot = [sum(v[i] or 0 for _, v in act) for i in range(4)]
    # ファイルに保存された式の値（計算しない見方で見える値）
    cached = [cells.get(f"{x}{t}", {}).get("v") for x in "BCDEF"]
    print("info", label, "明細", len(act), "人 月の合計", tot, "期計", sum(tot), "ファイルに保存された合計の値", cached)
    return act
