"""会費納付書（R031〜R033）の xlsx を、ファイルを直に読んで確かめる。<ID>.check.py から使う。

確かめること（どれも正しい動き）:
  - 合計の行の式が、全部の明細の行を含む
  - 印刷範囲が、合計の行まで届く
  - 幅を決めていない列（市医の会員数の列など）の幅が 9.2（前の版 1.0.1 と同じ）
  - 欄外の内訳（①〜⑳ の付いた調整金の内訳）が、全部印刷範囲の中にある（台帳 QA-154 の「正しくは」）
氏名が読めるか（行の高さと折り返し。QA-155）は、ここでは確かめない（目で見る）。
"""
import glob
import os
import re
import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R030"))
from xlsx_read import N, rd  # noqa: E402

CIRCLED = re.compile("[\u2460-\u2473]")


class Ck:
    def __init__(self):
        self.ng = 0

    def check(self, label, exp, act):
        if exp == act:
            print("ok", label, act if len(str(act)) < 80 else "")
        else:
            self.ng += 1
            print("NG", label, "期待", str(exp)[:300], "/ 実際", str(act)[:300])


def split(a):
    m = re.match(r"([A-Z]+)(\d+)$", a)
    return m.group(1), int(m.group(2))


def check_file(ck, path):
    name = os.path.basename(path)
    o, dn, z, wb = rd(path)
    c = list(o.values())[0][0]
    # 明細は 6 行めから。D 列に式のある最初の行が合計の行（R030-check.py と同じ読み方）
    r = 6
    while c.get("D%d" % r, (None, None))[1] is None and r < 300:
        r += 1
    tot = r
    f = c.get("D%d" % tot, (None, ""))[1] or ""
    ends = [int(b) for a, b in re.findall(r"D\$?(\d+):\$?D\$?(\d+)", f)]
    starts = [int(a) for a, b in re.findall(r"D\$?(\d+):\$?D\$?(\d+)", f)]
    ck.check(name + " 合計の行の式が全部の明細の行を含む", True, bool(ends) and min(starts) <= 6 and max(ends) >= tot - 1)
    pa = [t for n, l, t in dn if n == "_xlnm.Print_Area"]
    last = max([int(x) for x in re.findall(r"\$(\d+)", pa[0])]) if pa else 0
    ck.check(name + " 印刷範囲が合計の行まで届く", True, last >= tot)
    # 幅を決めていない列の幅は、シートの既定の幅。書いていなければ、Excel がフォントから決めるので、1.0.1 より狭くなる
    fmt = list(o.values())[0][2].find(N + "sheetFormatPr")
    ck.check(name + " 幅を決めていない列の幅が 9.2", "9.2", "%.1f" % float(fmt.get("defaultColWidth")) if fmt.get("defaultColWidth") else "書いていない")
    outside = sorted((a for a, (v, _) in c.items() if v and CIRCLED.search(str(v)) and split(a)[1] > last), key=lambda a: split(a)[1])
    ck.check(name + " 欄外の内訳が全部印刷範囲の中にある（QA-154）", [], outside)


def main(work):
    ck = Ck()
    files = sorted(glob.glob(os.path.join(work, "out", "nof-*.xlsx")))
    ck.check("納付書のファイルがある", True, bool(files))
    for p in files:
        check_file(ck, p)
    print("照合の NG %d 件" % ck.ng)
    return 1 if ck.ng else 0
