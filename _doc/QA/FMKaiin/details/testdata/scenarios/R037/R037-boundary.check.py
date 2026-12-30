# R037-boundary: 境界用の iFAX データを、流した後の DB と照らす（ix.py）。引数は作業フォルダー
#   all.txt（グループを選ばない）: すべての行が DB の会員・会費設定に一致する（INV-52）
#   g0・g5・g41・typo・naika.txt（グループを選んだ・打った）: どの行も all.txt にあり、ファイルに出たグループの行は all.txt と同じだけある
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
import fbck
from ix import main
o = os.path.join(sys.argv[1], "out")
n = fbck.run("iFAX 全体", main, o, os.path.join(o, "all.txt"), [])
def lines(p):
    return open(p, "rb").read().split(b"\r\n")[1:-1]
A = lines(os.path.join(o, "all.txt"))
for g in ("g0", "g5", "g41", "typo", "naika"):
    p = os.path.join(o, ("typo-mae" if g == "typo" else g) + ".txt")  # typo.txt は後で上書きを試すので、その前の写し
    if not os.path.exists(p):
        print("%s.txt は無い（作らなかった）" % g); continue
    L = lines(p); pre = sorted({x[:2] for x in L})
    exp = [x for x in A if x[:2] in pre]
    print("%s.txt: %d 行 グループ %s" % (g, len(L), b",".join(pre).decode()))
    if L != exp:
        n += 1; print("NG iFAX %s.txt の行が全体のそのグループの行と同じ 期待 %d 行 / 実際 %d 行（違う行 %d）" % (g, len(exp), len(L), len(set(L) ^ set(exp))))
# 同じ名前と開かれているファイルへの保存（シナリオの後半。typo-mae は「いいえ」の前、typo-no は後、typo-yes は「はい」の後の写し。typo.txt は鍵を外した後）
def rd(name):
    p = os.path.join(o, name)
    return open(p, "rb").read() if os.path.exists(p) else None
for name, want, ok in [
        ("上書きの確認に「いいえ」でファイルが変わらない", "前と同じ中身", rd("typo-no.txt") == rd("typo-mae.txt")),
        ("上書きの確認に「はい」で上書きされる", "g0.txt と同じ中身", rd("typo-yes.txt") == rd("g0.txt")),
        ("開かれているファイルへの保存で、もとのファイルが変わらない", "「はい」の後と同じ中身", rd("typo.txt") == rd("typo-yes.txt"))]:
    if ok:
        print("ok ", name)
    else:
        n += 1; print("NG iFAX %s 期待 %s / 実際 違う中身" % (name, want))
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
