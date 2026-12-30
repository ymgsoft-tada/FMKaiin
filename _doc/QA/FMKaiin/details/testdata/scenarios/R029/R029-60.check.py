import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from furi import check, left_lines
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
sys.exit(1 if n else 0)
