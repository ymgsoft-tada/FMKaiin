# R036-kake: 口座の欠けた会員がいて作れないとき、同じ名前のもとのファイル（out\e2\ZENGIN.TXT。中身は mae）が変わっていないか。引数は作業フォルダー
import os, sys
p = os.path.join(sys.argv[1], "out", "e2", "ZENGIN.TXT")
b = open(p, "rb").read() if os.path.exists(p) else None
if b == b"mae":
    print("ok  作れないとき、同じ名前のもとのファイルが変わらない")
    sys.exit(0)
print("NG 作れないとき、同じ名前のもとのファイルが変わらない 期待 mae / 実際 %s" % ("無い" if b is None else repr(b[:20])))
sys.exit(1)
