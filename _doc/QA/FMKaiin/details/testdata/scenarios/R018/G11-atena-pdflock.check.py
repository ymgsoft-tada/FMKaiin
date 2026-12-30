# G11-atena-pdflock: 開かれたままの PDF への上書き保存が失敗した後、もとの PDF が変わっていないか。引数は作業フォルダー
import os, sys
o = os.path.join(sys.argv[1], "out")
a = open(os.path.join(o, "lock-mae.pdf"), "rb").read()
b = open(os.path.join(o, "lock.pdf"), "rb").read()
if a == b:
    print("ok  開かれているファイルへの保存で、もとの PDF が変わらない（%d バイト）" % len(b))
    sys.exit(0)
print("NG 開かれているファイルへの保存で、もとの PDF が変わらない 期待 前と同じ中身 / 実際 違う中身（前 %d バイト・後 %d バイト）" % (len(a), len(b)))
sys.exit(1)
