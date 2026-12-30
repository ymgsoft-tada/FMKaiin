# R036-overwrite: 上書きの確認・開かれているファイル・データの無い月のあとの、ファイルの中身を比べる。引数は作業フォルダー
import os, sys
o = os.path.join(sys.argv[1], "out"); n = 0
def rd(name):
    p = os.path.join(o, name)
    return open(p, "rb").read() if os.path.exists(p) else None
def ck(name, want, ok, got):
    global n
    if ok:
        print("ok ", name)
    else:
        n += 1; print("NG %s 期待 %s / 実際 %s" % (name, want, got))
ck("上書きの確認に「いいえ」でファイルが変わらない", "前と同じ中身", rd("ow-no.TXT") == rd("ow-mae.TXT"), "違う中身")
ck("上書きの確認に「はい」で上書きされる", "2026/10 を新しい名前で作ったものと同じ中身", rd("b202611.TXT") == rd("b202610.TXT"), "違う中身")
ck("開かれているファイルへの保存で、もとのファイルが変わらない", "mae", rd("lock-after.TXT") == b"mae", repr((rd("lock-after.TXT") or b"")[:20]))
ck("データの無い月の保存で、もとのファイルが変わらない", "2026/10 で作ったものと同じ中身", rd(os.path.join("lock", "ZENGIN.TXT")) == rd("b202610.TXT"), "違う中身")
print("照らしの NG %d 件" % n)
sys.exit(1 if n else 0)
