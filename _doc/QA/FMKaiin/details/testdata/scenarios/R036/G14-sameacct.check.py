# G14-sameacct: FB データが DB と合い、会員 10001 の同じ実口座が 2 件で出るか（今の動き。QA-040）。名義の字種の NG（QA-159）は数だけ。引数は作業フォルダー
import os, sys, io, contextlib
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbck, fb
o = os.path.join(sys.argv[1], "out"); f = os.path.join(o, "S.TXT"); n = 0
moji = [0]
def keep(x):
    if "字種" in x and "名義" in x:
        moji[0] += 1; return False
    return True
n += fbck.run("FB 2026/11", fb.check, o, f, "2026/11", "1125", keep=keep)
L = open(f, "rb").read().split(b"\r\n")
rows = [l for l in L if l[:1] == b"2" and int(l[91:111]) == 10001]
acc = [(r[1:5], r[20:23], r[42:43], r[43:50]) for r in rows]
print("   会員 10001 の件:", len(rows), "口座", [tuple(x.decode() for x in a) for a in acc], "金額", [int(r[80:90]) for r in rows])
if len(rows) == 2 and acc[0] == acc[1]: print("ok 同じ実口座が 2 件で出る（今の動き。QA-040）")
else: print("NG 同じ実口座の件 期待 2 件で同じ口座 / 実際 %d 件" % len(rows)); n += 1
print("   名義の字種の NG（QA-159）: %d 件" % moji[0])
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
