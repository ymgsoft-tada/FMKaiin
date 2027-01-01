"""実行結果のログ出力（R038。out\\log.csv、UTF-8（BOM 付き）。QA-162）を照らす。<ID>.check.py から使う。

期待値: 見出しは No,状況,内容。どの行も 3 列（カンマを含む内容は囲む。台帳 QA-161 の「正しくは」）。
"""
import csv
import io
import os
import sys


class Ck:
    def __init__(self):
        self.ok = 0
        self.ng = 0

    def check(self, label, exp, act):
        if exp == act:
            self.ok += 1
            print("ok " + label)
        else:
            self.ng += 1
            print("NG %s 期待 %s / 実際 %s" % (label, exp, act))

    def finish(self):
        print("検査 %d 件、NG %d 件" % (self.ok + self.ng, self.ng))
        return 1 if self.ng else 0


def rows(work):
    data = open(os.path.join(work, "out", "log.csv"), "rb").read()
    if not data.startswith(b"\xef\xbb\xbf"):
        print("NG ログの CSV の先頭に UTF-8 の BOM が無い（QA-162）。先頭は " + data[:3].hex(" "))
        sys.exit(1)
    return list(csv.reader(io.StringIO(data.decode("utf-8-sig"), newline="")))


def check(ck, R):
    ck.check("見出しが No,状況,内容", ["No", "状況", "内容"], R[0] if R else None)
    ck.check("どの行も 3 列（3 列でない行の No。QA-161）", [], [r[0] for r in R if len(r) != 3])
