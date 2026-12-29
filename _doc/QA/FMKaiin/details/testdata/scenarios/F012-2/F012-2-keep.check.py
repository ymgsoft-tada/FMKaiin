# F012-2-keep の出力を確かめる。使い方: python F012-2-keep.check.py <作業フォルダー>（PyMuPDF が要る。../../tools/pdf_rep.py の先頭）
# 2 回めの一覧が 1 回めと同じ 1 件（医療機関 20002）で、医療機関情報の PDF に「OP前」が出る
import os
import sys

import pymupdf

work = sys.argv[1]
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def codes(name):
    with open(os.path.join(work, "out", name), encoding="utf-8") as f:
        rows = [line.rstrip("\r\n").split("\t") for line in f][1:]
    return [r for r in rows if any(c.strip() for c in r)]


one, two = codes("keep-1.tsv"), codes("keep-2.tsv")
check("1 回めの一覧の件数", 1, len(one))
check("2 回めの一覧 ＝ 1 回め", one, two)
with pymupdf.open(os.path.join(work, "out", "keep-r004-sign.pdf")) as d:
    check("医療機関情報の OP前 のサイン", True, "OP前" in d[0].get_text())
print("NG の数: %d" % ng)
sys.exit(1 if ng else 0)
