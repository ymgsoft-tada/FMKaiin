# R036-boundary: 4 か月の FB データを、流した後の DB と 1 バイトずつ照らす（fb.py）。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbck, fb
o = os.path.join(sys.argv[1], "out"); n = 0
for f, ym, d in [("b202610.TXT", "2026/10", "1027"), ("b202611.TXT", "2026/11", "1125"), ("b202612.TXT", "2026/12", "1225"), ("b202701.TXT", "2027/01", "0104")]:
    n += fbck.run("FB " + ym, fb.check, o, os.path.join(o, f), ym, d)
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
