# R015-d5: 同じ名前へ保存し直したときの、PDF の中身と更新の時刻。引数は作業フォルダー
#   d5-mae.pdf は「いいえ」の前、d5-no.pdf は「いいえ」の後の写し（写しは、もとの更新の時刻を引き継ぐ）。d5.pdf は「はい」の後
import os, sys
o = os.path.join(sys.argv[1], "out"); n = 0
def rd(name):
    return open(os.path.join(o, name), "rb").read()
for name, want, ok, got in [
        ("上書きの確認に「いいえ」でファイルが変わらない", "前と同じ中身", rd("d5-no.pdf") == rd("d5-mae.pdf"), "違う中身"),
        ("上書きの確認に「はい」で上書きされる", "更新の時刻が新しい", os.path.getmtime(os.path.join(o, "d5.pdf")) > os.path.getmtime(os.path.join(o, "d5-no.pdf")), "更新の時刻が変わらない")]:
    if ok:
        print("ok ", name)
    else:
        n += 1; print("NG %s 期待 %s / 実際 %s" % (name, want, got))
sys.exit(1 if n else 0)
