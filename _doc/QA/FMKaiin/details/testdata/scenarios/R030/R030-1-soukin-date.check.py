# R030-1-soukin-date の出力を照らす。引数は作業フォルダー
# 期待値: 送金通知（裏の Excel で開いて計算した値）の月が、出した月分になる（台帳 QA-147 の「正しくは」）
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "..", "..", "..", "..", "..", "Test", "scenarios")))
import xlsdump
out = os.path.join(sys.argv[1], "out")
bad = 0
for f, want in (("dup-202612.xlsx", "2026年12月分"), ("dup-202611.xlsx", "2026年11月分")):
    sh = xlsdump.load(os.path.join(out, f)).sheet("送金通知")
    got = sh.text("E22")
    print("info", f, "送金通知 K1", sh.text("K1"), "E22", got, "金額 E24", sh.text("E24"), "E26", sh.text("E26"), "G2", sh.text("G2"))
    if got == want:
        print("ok", f, "送金通知の月", got)
    else:
        bad += 1
        print("NG", f, "送金通知の月 期待", want, "/ 実際", got)
sys.exit(1 if bad else 0)
