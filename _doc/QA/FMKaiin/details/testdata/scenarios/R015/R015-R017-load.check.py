# R015-R017-load の出力を確かめる。使い方: python R015-R017-load.check.py <作業フォルダー>（PyMuPDF の入った Python。r015_check.py の先頭）
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r015_check  # noqa: E402

c = r015_check.Ctx(sys.argv[1], "load")
for n in ("ls-1111", "ls-1111-again"):
    c.seikyu(n)
c.seikyu_expected("ls-1111")
c.same("seikyu", "ls-1111", "ls-1111-again", "同じ条件で 2 回。D4")
for n in ("ly-2026", "ly-2025"):
    c.choshu(n)
c.choshu_expected("ly-2026")
for n in ("lk-1111", "lk-1011"):
    c.koza(n)
c.koza("lk-all", use_expected=False)  # 期待値は 2026/10 からしか無い
sys.exit(1 if c.finish() else 0)
