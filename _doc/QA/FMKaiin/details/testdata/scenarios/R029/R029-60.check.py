import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from furi import check, left_lines, row_heights
o=os.path.join(sys.argv[1],"out"); n=0
for f,ym,s in [('r60', '2026/10', None), ('r61', '2026/11', None)]:
    ng, sh, R = check(os.path.join(o,f+".xlsx"),ym,s); n += ng
    # QA-144: どの明細の行にも、連番の左の罫線がある
    lines = left_lines(os.path.join(o, f + ".xlsx"), [r["r"] for r in R])
    miss = [r for r, v in sorted(lines.items()) if not v]
    if miss:
        n += 1; print("NG ", f, "連番の左の罫線が無い行 期待 [] / 実際", miss[:20], "ほか" if len(miss) > 20 else "")
    else:
        print("ok ", f, "連番の左の罫線が全部の明細の行にある", len(lines), "行")
    # 合計の下の行（押印欄の所。ひな形では 66〜200 行め）の高さの記録が、1.0.1 と同じ 17.25
    total = [int(a[1:]) for a, c in sh.cells.items() if str(c.get("f", "")).startswith("=SUM(I")][0]
    diff = {r: h for r, h in row_heights(os.path.join(o, f + ".xlsx"), range(total + 1, total + 136)).items() if h != 17.25}
    if diff:
        n += 1; print("NG ", f, "合計の下の行の高さの記録が 17.25 期待 {} / 実際", dict(list(diff.items())[:5]), "ほか" if len(diff) > 5 else "")
    else:
        print("ok ", f, "合計の下の行の高さの記録が 17.25")
sys.exit(1 if n else 0)
