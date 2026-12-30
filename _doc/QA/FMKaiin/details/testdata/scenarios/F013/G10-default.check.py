# G10-default の照らし。引数は作業フォルダー。開いたときの値のまま出した表と、打って出した表が同じか（F013・F014・F016）
import os, sys
o = os.path.join(sys.argv[1], "out")
ng = 0
for rep, name in (("r007", "R007（F014）"), ("r006", "R006（F013）"), ("r010", "R010（F016）")):
    a, b = os.path.join(o, rep + "-open.tsv"), os.path.join(o, rep + "-typed.tsv")
    if not (os.path.exists(a) and os.path.exists(b)):
        print("NG %s の表が同じ 期待 2 つの表がある / 実際 無い" % name); ng += 1; continue
    x = open(a, "rb").read(); y = open(b, "rb").read()
    if x == y:
        print("ok %s の表が同じ（%d 行）" % (name, x.count(b"\n")))
    else:
        print("NG %s の表が同じ 期待 同じ / 実際 違う（開いたまま %d 行、打って %d 行）" % (name, x.count(b"\n"), y.count(b"\n"))); ng += 1
print("ALL PASSED" if ng == 0 else "FAILED %d" % ng)
sys.exit(0 if ng == 0 else 1)
