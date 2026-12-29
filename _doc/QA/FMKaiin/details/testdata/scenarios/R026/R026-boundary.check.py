# R026-boundary の出力を expected/boundary/shimin.csv と照らす（シナリオで替えた氏名を読み替える）。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r026lib
NAMES = {4006: "会員氏名十五文字例例例例例例例", 4007: "𠮷野　𩸽髙﨑"}
ren = lambda rows: [(cd, NAMES.get(cd, n), v) for cd, n, v in rows]
c = r026lib.Checker(); out = os.path.join(sys.argv[1], "out")
for p in (1, 2, 3):
    for k in ("Ken", "Shi"):
        r026lib.check(c, os.path.join(out, f"bnd-2026-{p}-{k}.xlsx"), "boundary", 2026, p, k, override=ren)
sys.exit(1 if c.ng else 0)
