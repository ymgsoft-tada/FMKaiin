# F002-bkerr の保存先のファイルを確かめる。使い方: python F002-bkerr.check.py <作業フォルダー>
# 上書きの確認に「いいえ」と答えたファイル（答えた直後に b1-no.dbz に写したもの）、保存に失敗したファイル（開かれたまま・読み取り専用）は、前に写したもの（*-before.dbz）とバイトまで同じ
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


def same(name, before_name):
    out = os.path.join(work, "out")
    path, before = os.path.join(out, name + ".dbz"), os.path.join(out, before_name + "-before.dbz")
    if not os.path.exists(path) or not os.path.exists(before):
        return "無い"
    with open(path, "rb") as a, open(before, "rb") as b:
        return "同じ" if a.read() == b.read() else "違う"


check("上書きの確認に「いいえ」と答えた b1.dbz が、答える前と", "同じ", same("b1-no", "b1"))
check("開かれたままで保存に失敗した lk.dbz が、保存の前と", "同じ", same("lk", "lk"))
check("読み取り専用で保存できなかった ro.dbz が、保存の前と", "同じ", same("ro", "ro"))
sys.exit(1 if ng else 0)
