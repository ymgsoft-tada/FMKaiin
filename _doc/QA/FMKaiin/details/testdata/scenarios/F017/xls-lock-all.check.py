# 開かれているファイルへの保存で元のファイルが変わらず、閉じた後の保存で .xlsx ができたこと。引数は作業フォルダー
import os, sys
o = os.path.join(sys.argv[1], "out")
ng = 0
def ck(name, ok):
    global ng
    print(("ok " if ok else "NG ") + name)
    ng += 0 if ok else 1
def rd(n):
    p = os.path.join(o, n)
    return open(p, "rb").read() if os.path.isfile(p) else None
for f in ("F017", "F018", "F019", "F032", "F033", "F034"):
    ck(f + " 開かれているファイルへの保存の後: 期待 保存の前と同じ", rd(f + "-after.xlsx") == b"before")
    ck(f + " 閉じた後の保存: 期待 .xlsx（zip）ができる", (rd(f + ".xlsx") or b"")[:2] == b"PK")
sys.exit(1 if ng else 0)
