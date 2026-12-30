# R011-known の QA-001 の PDF を確かめる。正しくは、見出しのとおり 2026/11 と 2026/12 の 2 か月分が出る（QA-001）
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], "demo")
for t in ("r011", "r012", "r013"):
    c.cond[t + "-k-qa001"]["iTaishoYM.Value"] = "2026/11/01"  # 期待は、画面に見えている年月から作る（QA-001 が起きると、値は 2026/11/30 になる）
    c.read(t + "-k-qa001")
c.finish()
