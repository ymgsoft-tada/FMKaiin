# R006-load の出力を確かめる。使い方: python R006-load.check.py <作業フォルダー>（部品は r006_check.py）
import sys

import r006_check

c = r006_check.Checker(sys.argv[1], "load")
c.all_pdfs()
c.inv43("r007-l2026", "r010-l2601")
c.finish()
