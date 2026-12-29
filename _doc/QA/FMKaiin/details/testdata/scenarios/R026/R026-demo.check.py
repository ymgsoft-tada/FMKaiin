# R026-demo の出力を、expected/demo/shimin.csv と照らす。引数は作業フォルダー
import os, sys, zipfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r026lib
c = r026lib.Checker()
out = os.path.join(sys.argv[1], "out")
for y in (2025, 2026):
    for p in (1, 2, 3):
        for k in ("Ken", "Shi"):
            r026lib.check(c, os.path.join(out, f"demo-{y}-{p}-{k}.xlsx"), "demo", y, p, k)
# D4: 同じ条件で 2 回出して、シートの中身が同じ
def part(p):
    with zipfile.ZipFile(p) as z:
        return {n: z.read(n) for n in z.namelist() if n.startswith("xl/worksheets/")}
a, b = os.path.join(out, "demo-2026-3-Shi.xlsx"), os.path.join(out, "again-2026-3-Shi.xlsx")
c.ck("D4 2 回出したシートの中身が同じ", True, part(a) == part(b))
# QA-001 の打ち直し（3026 → 2026）の後に出したものも、同じ中身
c.ck("年を打ち間違えて打ち直した後も同じ中身", True, part(a) == part(os.path.join(out, "typo-2026-3-Shi.xlsx")))
# 上書きの「はい」で、市医の中身に替わった
c.ck("上書きの後は市医のシート", ["市医"], [s["name"] for s in r026lib.xraw.load(os.path.join(out, "over.xlsx"))])
c.ck(".xls と打つと .xlsx で保存される（中身は zip）", True, zipfile.is_zipfile(os.path.join(out, "ext.xlsx")))
# 2100 年度Ⅲ期（2101 年の月を含む。市医）: 2 人とも 4 か月とも会費設定の月額（調整は 2027/02 にしか無い）
r026lib.check(c, os.path.join(out, "y2100-3.xlsx"), "demo", 2026, 3, "Shi",
              override=lambda rows: [(cd, n, [4500 if cd == 10015 else 3500] * 4) for cd, n, v in rows],
              label="y2100-3", shown_year=2100)
log = open(os.path.join(sys.argv[1], "qa-open.log"), encoding="utf-8", errors="replace").read() if os.path.exists(os.path.join(sys.argv[1], "qa-open.log")) else ""
c.ck("出したファイルを開く処理が呼ばれた回数（出した数）", 12 + 1 + 1 + 1 + 2 + 2, len([l for l in log.splitlines() if l.strip()]))
sys.exit(1 if c.ng else 0)
