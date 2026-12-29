import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
from fb import check
o = os.path.join(sys.argv[1], "out"); ok = True
for f, ym, d in [('c_moji.TXT', '2026/12', '1225')]:
    ok = check(o, os.path.join(o, f), ym, d) and ok
sys.exit(0 if ok else 1)
