# R015-R017-boundary の出力を確かめる。使い方: python R015-R017-boundary.check.py <作業フォルダー>（PyMuPDF の入った Python。r015_check.py の先頭）
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r015_check  # noqa: E402

c = r015_check.Ctx(sys.argv[1], "boundary")
for n in ("bs-1111", "bs-1010", "bs-1111-koza", "bs-1111-genkin"):
    c.seikyu(n)
for n in ("bs-1111", "bs-1010"):
    c.seikyu_expected(n)
c.choshu("by-2026")
c.choshu_expected("by-2026")
for n in ("bk-1111", "bk-1011"):
    c.koza(n)
sys.exit(1 if c.finish() else 0)
