"""fb.py（R036）・ix.py（R037）の照らしを呼び、NG の行を比べる道具の形（行の頭から「NG <名前> 期待 … / 実際 …」）で出し直す。

fb.py・ix.py は NG を「  NG …」と字下げして出す（X03 の x03_check.py がその形を読むので、元は変えない）。
使い方: n = fbck.run(<名前の頭>, 関数, 引数…, keep=<残す NG を選ぶ関数>)。戻り値は出した NG の数。
"""
import contextlib
import io
import re


def norm(x):
    """NG の本文を「<名前> 期待 … / 実際 …」の形にする。名前には、出力の値を入れない。"""
    m = re.match(r"^(.*): 出力 (.*) 期待 (.*)$", x)          # fb: 会員 c 支払 s 欄: 出力 a 期待 b
    if m:
        return "%s 期待 %s / 実際 %s" % (m[1], m[3], m[2])
    m = re.match(r"^件数 (\d+) 期待 (\d+)$", x)               # fb: 件数
    if m:
        return "件数 期待 %s / 実際 %s" % (m[2], m[1])
    m = re.match(r"^(字種 \d+ 行め \S+?)(「.*)$", x)           # fb: 名義などの使えない字
    if m:
        return "%s 期待 使える字だけ / 実際 %s" % (m[1], m[2])
    m = re.match(r"^(\d+ 行め \S+) が数字でない (.*)$", x)     # fb: 数字の欄
    if m:
        return "%s 期待 数字だけ / 実際 %s" % (m[1], m[2])
    m = re.match(r"^行 (\d+) 期待 (\d+)$", x)                 # ix: 行数
    if m:
        return "行数 期待 %s / 実際 %s" % (m[2], m[1])
    m = re.match(r"^(b['\"].*) 期待 (b['\"].*(\d{6})['\"])$", x)  # ix: 行の中身
    if m:
        return "会員 %s の行 期待 %s / 実際 %s" % (m[3], m[2], m[1])
    return x


def run(label, fn, *args, keep=lambda x: True):
    buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        fn(*args)
    ng = []
    for line in buf.getvalue().splitlines():
        if line.startswith("  NG "):
            if keep(line[5:]):
                ng.append(line[5:])
        else:
            print(line)
    for x in ng:
        print("NG %s %s" % (label, norm(x)))
    return len(ng)
