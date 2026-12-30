# R037-number: iFAX データ（out\num.txt）を、流した後の DB と 1 行ずつ照らす（ix.py）。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
import fbck
from ix import main
o = os.path.join(sys.argv[1], "out")
n = fbck.run("iFAX", main, o, os.path.join(o, "num.txt"), [])
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
