# R036-ctrl: 口座番号に見えない字を打った会員がいる月の FB データ（out\x.TXT）。引数は作業フォルダー
# 期待値（QA-005）: ファイルを作らないか、作るならどのレコードも 120 バイトで、数字の欄（口座番号など）は数字だけ。
#   名義の字（ﾐﾎﾝ ｼｮｳｼﾞ-ﾛｰ の小書き・長音）は QA-159 で、R036-moji で照らすので、ここでは見ない
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fb
f = os.path.join(sys.argv[1], "out", "x.TXT"); n = 0
if not os.path.exists(f):
    print("FB のファイルは無い")
else:
    bad = []
    fb.parse(f, bad)
    for x in bad:
        if x.startswith("字種 "):
            continue
        n += 1
        if " が数字でない " in x:
            a, _, b = x.partition(" が数字でない ")
            print("NG FB %s 期待 数字だけ / 実際 %s" % (a, b))
        else:
            print("NG FB %s" % x)
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
