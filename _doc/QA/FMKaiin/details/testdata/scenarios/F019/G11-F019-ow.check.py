# G11-F019-ow の保存先のファイルを確かめる。使い方: python G11-F019-ow.check.py <作業フォルダー>
# out\ow-1.xlsx: 初めの保存の直後、out\ow-no.xlsx: 上書きの確認に「いいえ」と答えた直後、out\ow-before.xlsx: 「はい」で上書きした直後（開かれたファイルへの保存の前）
import os
import sys

work = sys.argv[1]
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " 期待 " + expected + " / 実際 " + actual)


def same(a, b):
    out = os.path.join(work, "out")
    pa, pb = os.path.join(out, a), os.path.join(out, b)
    if not os.path.exists(pa) or not os.path.exists(pb):
        return "無い"
    with open(pa, "rb") as fa, open(pb, "rb") as fb:
        return "同じ" if fa.read() == fb.read() else "違う"


check("上書きの確認に「いいえ」と答えた後の ow.xlsx が、答える前と", "同じ", same("ow-no.xlsx", "ow-1.xlsx"))
check("上書きの確認に「はい」と答えた後の ow.xlsx が、上書きの前と", "違う", same("ow-before.xlsx", "ow-1.xlsx"))
check("開かれていて保存できなかった後の ow.xlsx が、保存の前と", "同じ", same("ow.xlsx", "ow-before.xlsx"))
sys.exit(1 if ng else 0)
