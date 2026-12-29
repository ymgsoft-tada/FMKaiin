# R006-negsum の出力を確かめる（部品は r006_check.py）
import sys

import r006_check

c = r006_check.Checker(sys.argv[1], "boundary")
c.all_pdfs()
c.finish()
