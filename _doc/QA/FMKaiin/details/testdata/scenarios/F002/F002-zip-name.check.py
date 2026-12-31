# F002-zip-name の保存先のファイルを確かめる。使い方: python F002-zip-name.check.py <作業フォルダー>
# .dbz に直した名前のファイルがすでにあるとき、「いいえ」の直後（other-no.dbz に写したもの）は前と同じで、「はい」の後は DB の控え（中に Data.db がある zip）になる
import os
import sys
import zipfile

out = os.path.join(sys.argv[1], "out")
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " 期待 " + expected + " / 実際 " + actual)


def read(name):
    path = os.path.join(out, name)
    if not os.path.exists(path):
        return b""
    with open(path, "rb") as f:
        return f.read()


def kind(name):
    path = os.path.join(out, name)
    if not os.path.exists(path):
        return "無い"
    if not zipfile.is_zipfile(path):
        return "zip でない"
    with zipfile.ZipFile(path) as z:
        return "DB の控え" if "Data.db" in z.namelist() and z.testzip() is None else "Data.db が無い"


before = read("other-before.dbz")
check("「いいえ」と答えた other.dbz が、答える前と", "同じ", "同じ" if before and read("other-no.dbz") == before else "違う")
for name in ["other.dbz", "another.dbz", "upper.dbz", "big.DBZ", "memo.txt.dbz", "データ2026.12.31.dbz"]:
    check(name + " の中身", "DB の控え", kind(name))
sys.exit(1 if ng else 0)
