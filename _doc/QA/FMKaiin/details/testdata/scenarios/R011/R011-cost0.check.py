# R011-cost0 の出力を確かめる。金額の範囲の 0 も値として扱うのが正しい、として照らす。使い方: python R011-cost0.check.py <作業フォルダー>
import sys

import r011_check

c = r011_check.Checker(sys.argv[1], "boundary")
c.all_pdfs()
c.finish()
