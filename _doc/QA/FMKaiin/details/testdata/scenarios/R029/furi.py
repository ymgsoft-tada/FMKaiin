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
        A = sorted((int(r["A"]), int(r["F"] or 0), int(r["I"]), int(r["J"])) for r in R)
        ck("期待値 CSV と行・金額・手数料", E, A)
        if E != A:
            # 違う行だけを並べる（上の NG の行は 400 字で切れるので）。形は (会費属性, 口座番号, 金額, 手数料)
            e, a = collections.Counter(E), collections.Counter(A)
            print("    期待だけにある行", sorted((e - a).elements()), "/ 実際だけにある行", sorted((a - e).elements()))
    return ng, sh, R
def row_heights(path, rows):
    """ファイルに記録してある行の高さ（決めていない行は、シートの既定の高さ）を、行ごとに返す: {行: pt}"""
    s = zipfile.ZipFile(path).read("xl/worksheets/sheet1.xml").decode("utf-8")
    base = float(re.search(r'<sheetFormatPr\b[^>]*\bdefaultRowHeight="([^"]+)"', s)[1])
    height = {int(m[1]): float(m[2]) for m in re.finditer(r'<row r="(\d+)"[^>]*?\sht="([^"]+)"', s)}
    return {r: height.get(r, base) for r in rows}
def left_lines(path, rows):
    """連番（B 列）の左の罫線があるか（B の左か、A の右に線）を、行ごとに返す: {行: True/False}。QA-144 の確かめ"""
    z = zipfile.ZipFile(path)
    s = z.read("xl/worksheets/sheet1.xml").decode("utf-8")
    st = z.read("xl/styles.xml").decode("utf-8")
    xfs = re.search(r"<cellXfs[^>]*>(.*?)</cellXfs>", st, re.S).group(1)
    border_of = [int((re.search(r'borderId="(\d+)"', x) or [0, 0])[1]) for x in re.findall(r"<xf\b[^>]*/>|<xf\b[^>]*>.*?</xf>", xfs, re.S)]
    borders = re.findall(r"<border\b[^>]*/>|<border\b[^>]*>.*?</border>", re.search(r"<borders[^>]*>(.*?)</borders>", st, re.S).group(1), re.S)
    def side(b, name):
        m = re.search(r"<%s\b([^>]*)/?>" % name, b)
        return bool(m and 'style="' in m.group(1) and 'style="none"' not in m.group(1))
    style = {m[1]: int(m[2] or 0) for m in re.finditer(r'<c r="([A-Z]+\d+)"(?:[^>]*?\ss="(\d+)")?', s)}
    def has(addr, name):
        x = style.get(addr, 0)
        return side(borders[border_of[x]], name) if x < len(border_of) and border_of[x] < len(borders) else False
    return {r: has("B%d" % r, "left") or has("A%d" % r, "right") for r in rows}
