# 拡張子をそろえた保存の後の中身と、保存した後に開くファイル。引数は作業フォルダー
import os, sys
w = sys.argv[1]
ng = 0
def ck(name, ok):
    global ng
    print(("ok " if ok else "NG ") + name)
    ng += 0 if ok else 1
def rd(p):
    return open(p, "rb").read() if os.path.isfile(p) else b""
opened = [l.strip() for l in open(os.path.join(w, "qa-open.log"), encoding="utf-8-sig") if l.strip()]
want = []
for f in ("F033", "F034"):
    o = os.path.join(w, "out", f)
    for n in ("ext", "big", "x", "noext", "名前2026.12"):
        ck("%s %s.xlsx: 期待 .xlsx（zip）" % (f, n), rd(os.path.join(o, n + ".xlsx"))[:2] == b"PK")
        want.append((f, n + ".xlsx"))
    for n in ("no", "cancel", "lock"):
        ck("%s 上書きしなかった後（%s）: 期待 保存の前と同じ" % (f, n), rd(os.path.join(o, "ext-%s.xlsx" % n)) == b"before")
    ck(f + " .xls のファイルが無い", not [n for n in os.listdir(o) if n.lower().endswith(".xls")])
    want.append((f, "ext.xlsx"))
got = [(os.path.basename(os.path.dirname(p)), os.path.basename(p)) for p in opened]
ck("保存した後に開くファイル: 期待 保存した名前の順", got == want)
if got != want:
    print("  実際", got)
sys.exit(1 if ng else 0)
