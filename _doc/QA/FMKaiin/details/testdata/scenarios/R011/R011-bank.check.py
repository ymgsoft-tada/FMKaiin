# R011-bank の出力を確かめる（R013 の口座の欄）。登録のある番号は出し、引けない名称だけを空にするのが正しい、として照らす
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], None)
c.all_pdfs()
c.finish()
