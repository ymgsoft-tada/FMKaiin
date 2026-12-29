# R026-load の出力を expected/load/shimin.csv と照らす。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r026lib
c = r026lib.Checker(); out = os.path.join(sys.argv[1], "out")
for p, k in ((1, "Ken"), (1, "Shi"), (3, "Shi")):
    r026lib.check(c, os.path.join(out, f"load-2026-{p}-{k}.xlsx"), "load", 2026, p, k)
sys.exit(1 if c.ng else 0)
