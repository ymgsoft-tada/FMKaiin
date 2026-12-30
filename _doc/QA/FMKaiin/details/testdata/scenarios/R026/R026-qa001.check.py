# R026-qa001: 調整の年月が 2027/02/28 の行があるときの、2027 年 2 月の欄。引数は作業フォルダー
# 拾うべきかは決まっていない（#spec-open QA-001）ので、今の動き（会員 10015 の 2 月は 0 円）を期待値にする。拾うように直したら、override を外す
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r026lib
c = r026lib.Checker(); out = os.path.join(sys.argv[1], "out")
def now(rows):
    return [(cd, n, (v[:2] + [0] + v[3:]) if cd == 10015 else v) for cd, n, v in rows]
r026lib.check(c, os.path.join(out, "qa001-2026-3-Shi.xlsx"), "demo", 2026, 3, "Shi", override=now)
sys.exit(1 if c.ng else 0)
