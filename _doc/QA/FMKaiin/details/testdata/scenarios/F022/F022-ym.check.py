# 普通に入れて出したもの（normal）と、年を打ち間違えて打ち直して出したもの（typo）が、同じ中身か。引数は作業フォルダー
import glob, os, sys, zipfile

def parts(path):
    if path.upper().endswith(".TXT"):
        return {"file": open(path, "rb").read()}
    with zipfile.ZipFile(path) as z:
        return {n: z.read(n) for n in z.namelist()}

ng = False
files = sorted(glob.glob(os.path.join(sys.argv[1], "out", "*normal*")))
if not files:
    print("NG 出力のファイル 期待 out に *normal* がある / 実際 無い"); ng = True
for a in files:
    b = os.path.join(os.path.dirname(a), os.path.basename(a).replace("normal", "typo"))
    pa, pb = parts(a), parts(b)
    diff = sorted(n for n in set(pa) | set(pb) if pa.get(n) != pb.get(n))
    if diff:
        print("NG", os.path.basename(a), "期待 normal と同じ / 実際 違う部分:", diff); ng = True
    else:
        print("ok", os.path.basename(a), "同じ（部分の数", len(pa), "）")
sys.exit(1 if ng else 0)
