# R015-R017-demo の出力を確かめる。使い方: python R015-R017-demo.check.py <作業フォルダー>（PyMuPDF の入った Python。r015_check.py の先頭）
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r015_check  # noqa: E402

c = r015_check.Ctx(sys.argv[1], "demo")
S = ["s-1212", "s-1212-again", "s-1010", "s-0101", "s-1212-koza", "s-1212-koza-rev", "s-1212-genkin", "s-1212-from2", "s-1212-to1",
     "s-range", "s-range-rev", "s-lo", "s-hi", "s-one"]
for n in S:
    c.seikyu(n)
for n in ("s-1212", "s-1010", "s-0101", "s-range", "s-lo", "s-hi", "s-one"):
    c.seikyu_expected(n)
c.same("seikyu", "s-1212", "s-1212-again", "同じ条件で 2 回。D4")
c.same("seikyu", "s-1212-koza", "s-1212-koza-rev", "支払方法の逆順。INV-28")
c.same("seikyu", "s-range", "s-range-rev", "会員の逆順。INV-28")
c.union("seikyu", ["s-lo", "s-hi"], "s-1212", "会員を 2 つに分けた和。INV-27")
Y = ["y-2026", "y-2026-again", "y-2025", "y-2027", "y-range", "y-range-rev", "y-lo", "y-hi", "y-zai12", "y-zai3", "y-zai-rev", "y-iryo2", "y-iryo-rev"]
for n in Y:
    c.choshu(n)
for n in ("y-2026", "y-2025"):
    c.choshu_expected(n)
c.same("choshu", "y-2026", "y-2026-again", "同じ条件で 2 回。D4")
c.same("choshu", "y-range", "y-range-rev", "会員の逆順")
c.same("choshu", "y-2026", "y-zai-rev", "在籍区分 3～1 は全部")
K = ["k-1212", "k-1212-again", "k-1010", "k-1111", "k-0101", "k-1012", "k-1012-rev", "k-same", "k-all", "k-tan-after-fuku"]
for n in K:
    c.koza(n)
c.same("koza", "k-1212", "k-1212-again", "同じ条件で 2 回。D4")
c.same("koza", "k-1012", "k-1012-rev", "年月の逆順。INV-28")
c.same("koza", "k-1212", "k-same", "複数月で開始と終了が同じ")
c.same("koza", "k-1212", "k-tan-after-fuku", "複数月の後に単月へ戻す")
c.koza_months(["k-1010", "k-1111", "k-1212"], "k-1012")
sys.exit(1 if c.finish() else 0)
