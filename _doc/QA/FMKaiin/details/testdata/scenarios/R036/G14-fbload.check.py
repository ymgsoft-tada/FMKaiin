# G14-fbload: 負荷用の 2 回の FB データが同じで、DB と 1 バイトずつ合うか。名義の字種（QA-159）の NG は数だけ出す。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbck, fb
o = os.path.join(sys.argv[1], "out"); n = 0
a = open(os.path.join(o, "L1.TXT"), "rb").read(); b = open(os.path.join(o, "L2.TXT"), "rb").read()
if a == b: print("ok 2 回の FB データが同じ（%d バイト）" % len(a))
else: print("NG 2 回の FB データ 期待 同じ / 実際 違う"); n += 1
moji = [0]
def keep(x):
    if "字種" in x and "名義" in x:
        moji[0] += 1; return False
    return True
n += fbck.run("FB 2026/11", fb.check, o, os.path.join(o, "L1.TXT"), "2026/11", "1125", keep=keep)
print("   名義の字種の NG（QA-159）: %d 件" % moji[0])
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
