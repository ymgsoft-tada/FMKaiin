# R036-moji: 名義に使えない字がある会員での FB データ（2026/12）。引数は作業フォルダー
# 期待値（QA-159）: 知らせてファイルを作らないか、名義を使える字に直す。
#   ファイルが無いとき: 作成の結果に、直しようの無い字（漢字・𠮷・記号）の会員 10004・10010・10019 が出ている
#   ファイルがあるとき: fb.py の照らしで、名義に使えない字が無く、ほかの欄も DB と一致する。名義は直してよいので、DB の名義との一致は見ない
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import fbck, fb
o = os.path.join(sys.argv[1], "out"); f = os.path.join(o, "c_moji.TXT"); n = 0
if os.path.exists(f):
    print("FB のファイルがある。中身を照らす")
    n = fbck.run("FB 2026/12", fb.check, o, f, "2026/12", "1225", keep=lambda x: not x.startswith("会員 ") or " 名義: " not in x)
else:
    log = open(os.path.join(o, "c_moji.log.tsv"), encoding="utf-8").read()
    print("FB のファイルは無い。作成の結果を見る")
    for cd in ("10004", "10010", "10019"):
        if cd + ":" not in log:
            n += 1; print("NG 作成の結果に会員 %s が出る 期待 出る / 実際 出ない" % cd)
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
