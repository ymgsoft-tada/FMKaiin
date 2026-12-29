# 総合振込の xlsx を、Excel で計算し直した値・ファイルに保存された値・期待値 CSV と比べる
import sys, os, csv, re, zipfile, subprocess, collections
HERE = os.path.dirname(os.path.abspath(__file__)); TD = os.path.normpath(os.path.join(HERE, "..", ".."))
sys.path[:0] = [os.path.join(HERE, "..", "R036"), os.path.normpath(os.path.join(TD, *[".."] * 5, "Test", "scenarios"))]
import xlsdump
from fb import tsv, num
EXP = os.path.join(TD, "expected")
def raw(path):
    z = zipfile.ZipFile(path); s = z.read("xl/worksheets/sheet1.xml").decode("utf-8")
    return {m[1]: (m[2], (re.search(r"<v>(.*?)</v>", m[0]) or [None, None])[1]) for m in re.finditer(r'<c r="([A-Z]+\d+)"[^>]*><f[^>]*>(.*?)</f>.*?</c>', s)}
def rows(path):
    b = xlsdump.load(path); sh = b.sheets[0]; R = []
    r = 4
    while sh.value(f"B{r}") is not None: R.append({c: sh.value(f"{c}{r}") for c in "ABCDEFGHIJK"} | {"_F": sh.text(f"F{r}"), "_I": sh.text(f"I{r}"), "r": r}); r += 1
    return sh, R
def check(path, ym, sett=None):
    ng = 0
    def ck(l, e, a):
        nonlocal ng
        if e == a: print("ok ", l, a if len(str(a)) < 60 else "")
        else: ng += 1; print("NG ", l, "期待", str(e)[:400], "/ 実際", str(a)[:400])
    sh, R = rows(path)
    tot = [a for a, c in sh.cells.items() if str(c.get("f", "")).startswith("=SUM(I")][0]; t = int(tot[1:])
    print(os.path.basename(path), len(R), "行 合計の行", t, "処理日", sh.text("I1"), "印刷範囲", sh.print_area, "非表示の行", (sh.hidden_rows[:1], sh.hidden_rows[-1:]), "ファイルに保存された合計", raw(path))
    ck("合計の式が全明細を含む", True, sh.formula(f"I{t}").replace("$", "") == f"=SUM(I4:I{t-1})" and t > R[-1]["r"])
    ck("合計(Excel で計算) = 明細の和", sum(int(r["I"]) for r in R), int(sh.value(f"I{t}"))); ck("手数料の合計", sum(int(r["J"]) for r in R), int(sh.value(f"J{t}")))
    ck("連番", list(range(1, len(R)+1)), [int(r["B"]) for r in R])
    ck("明細の行が隠れていない", [], [r["r"] for r in R if r["r"] in sh.hidden_rows])
    ck("####", [], [a for a, c in sh.cells.items() if "##" in str(c.get("t", ""))])
    if sett:
        E = sorted((int(r["会費属性"]), int(r["口座番号"] or 0), int(r["金額"]), int(r["手数料"])) for r in csv.DictReader(open(f"{EXP}/{sett}/furikomi.csv", encoding="utf-8-sig")) if r["月度"] == ym)
        ck("期待値 CSV と行・金額・手数料", E, sorted((int(r["A"]), int(r["F"] or 0), int(r["I"]), int(r["J"])) for r in R))
    return ng, sh, R
