# E-11b の出力（iFAX）を確かめる: 異動（会員 10002）と未設定（10003）が出て、退会（10008）が出ない。
# 使い方: python E-11b.check.py <作業フォルダー>
import os
import sys

lines = open(os.path.join(sys.argv[1], "out", "ifax.txt"), "rb").read().split(b"\r\n")
lines = [x for x in lines[1:] if len(x) > 0]
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def count(code):
    return sum(1 for x in lines if x.endswith(b"/" + code))


check("宛先の行数", 25, len(lines))
check("異動の会員（010002）の行数（グループ 99 に 3 行）", 3, count(b"010002"))
check("未設定の会員（010003）の行数（グループ 99 に 3 行）", 3, count(b"010003"))
check("在籍の会員（010001）の行数（グループ 45 に 1 行、99 に 3 行）", 4, count(b"010001"))
check("退会の会員（010008）の行数", 0, count(b"010008"))
if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
