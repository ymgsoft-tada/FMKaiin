# R011-orphan-r013 の出力を確かめる。参照切れの行も落とさずに出し、合計が引落データと合うのが正しい、として照らす
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], None)
c.all_pdfs()
c.finish()
