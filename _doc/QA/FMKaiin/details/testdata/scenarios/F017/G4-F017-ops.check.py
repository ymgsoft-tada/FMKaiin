# G4-F017-ops: 上書きの「いいえ」「はい」と、開かれているファイルへの保存の後の中身。引数は作業フォルダー
import os, sys
o = os.path.join(sys.argv[1], "out")
def rd(n):
    p = os.path.join(o, n)
    return open(p, "rb").read() if os.path.exists(p) else None
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok
b, no, yes = rd("ow-before.xlsx"), rd("ow-no.xlsx"), rd("ow-yes.xlsx")
ck("上書きの「いいえ」", b is not None and no == b, "期待 保存の前と同じ")
ck("上書きの「はい」", b is not None and yes is not None and yes != b, "期待 保存の前と違う（変更の申請書になる）")
lb, la = rd("lk-before.xlsx"), rd("lk-after.xlsx")
ck("開かれているファイル", lb is not None and la == lb, "期待 保存できず、保存の前と同じ")
for n in ("t1", "t2", "t3", "t4", "t5"):
    d = rd(n + ".xlsx") if n != "t1" else rd("ow-before.xlsx")
    ck("書類タイプ " + n, d is not None and d[:2] == b"PK", "期待 .xlsx（zip）ができる")
sys.exit(1 if ng else 0)
