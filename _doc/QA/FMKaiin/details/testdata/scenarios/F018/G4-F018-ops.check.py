# G4-F018-ops: 年を打ち間違えて直したときの出力が普通のときと同じか（シートと文字の部分）、上書きの「いいえ」「はい」、開かれているファイルへの保存の後の中身。引数は作業フォルダー
import os, sys, zipfile
o = os.path.join(sys.argv[1], "out")
def rd(n):
    p = os.path.join(o, n)
    return open(p, "rb").read() if os.path.exists(p) else None
def sheets(n):
    p = os.path.join(o, n)
    if not os.path.exists(p):
        return None
    with zipfile.ZipFile(p) as z:
        return {x: z.read(x) for x in z.namelist() if x.startswith("xl/worksheets/") or x == "xl/sharedStrings.xml"}
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok
for s in ("ken", "shi"):
    a, b = sheets("normal-%s.xlsx" % s), sheets("typo-%s.xlsx" % s)
    diff = None if a is None or b is None else sorted(k for k in set(a) | set(b) if a.get(k) != b.get(k))
    ck("打ち直した年の出力 " + s, diff == [], "期待 普通に打ったときとシート・文字が同じ / 違う部分: %s" % diff)
b, no, yes = rd("ow-before.xlsx"), rd("ow-no.xlsx"), rd("ow-yes.xlsx")
ck("上書きの「いいえ」", b is not None and no == b, "期待 保存の前と同じ")
ck("上書きの「はい」", b is not None and yes is not None and yes != b, "期待 保存の前と違う（市医になる）")
lb, la = rd("lk-before.xlsx"), rd("lk-after.xlsx")
ck("開かれているファイル", lb is not None and la == lb, "期待 保存できず、保存の前と同じ")
sys.exit(1 if ng else 0)
