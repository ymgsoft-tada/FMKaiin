# R031-rows の出力（会費納付書）を照らす。引数は作業フォルダー。確かめることは nof.py の先頭
#   ほかに、会費設定に無い会費（ID_Kaihi 45。調整 500 円）の引落を 600 円に直した会員 1 を、2026/11 の市医の C の会員数に数えるか（QA-157。要確認なので今の動き）
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import nof
rc = nof.main(sys.argv[1])
ck = nof.Ck()
o, dn, z, wb = nof.rd(os.path.join(sys.argv[1], "out", "nof-202611-3.xlsx"))
c = list(o.values())[0][0]
rows = [int(m.group(1)) for a, (v, _) in c.items() for m in [re.match(r"A(\d+)$", a)] if m and str(v or "").strip() == "C"]
ck.check("市医 2026/11 C の会員数（QA-157。今の動き）", "2", c.get("C%d" % rows[0], (None, None))[0] if rows else "C の行が無い")
sys.exit(1 if rc or ck.ng else 0)
