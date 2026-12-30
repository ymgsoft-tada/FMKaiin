# G14-ixload: 負荷用の 2 回の iFAX データが同じで、DB と合うか。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
import fbck
from ix import main
o = os.path.join(sys.argv[1], "out"); n = 0
a = open(os.path.join(o, "L1.txt"), "rb").read(); b = open(os.path.join(o, "L2.txt"), "rb").read()
if a == b: print("ok 2 回の iFAX データが同じ（%d バイト、%d 行）" % (len(a), a.count(b"\r\n")))
else: print("NG 2 回の iFAX データ 期待 同じ / 実際 違う"); n += 1
n += fbck.run("iFAX 全体", main, o, os.path.join(o, "L1.txt"), [])
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
