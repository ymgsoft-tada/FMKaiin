# R011-known の QA-001 の PDF を確かめる。正しくは、見出しのとおり 2026/11 と 2026/12 の 2 か月分が出る（いまは QA-001 で NG になる）
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], "demo")
for t in ("r011", "r012", "r013"):
    c.cond[t + "-k-qa001"]["iTaishoYM.Value"] = "2026/11/01"  # 画面に見えている年月（値は 2026/11/30 になっている）
    c.read(t + "-k-qa001")
c.finish()
