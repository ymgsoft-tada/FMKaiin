# R006-boundary の出力を確かめる。使い方: python R006-boundary.check.py <作業フォルダー>（部品は r006_check.py）
import sys

import r006_check

c = r006_check.Checker(sys.argv[1], "boundary")
c.all_pdfs()
c.inv43("r007-b2026", "r010-b2601")
c.finish()
