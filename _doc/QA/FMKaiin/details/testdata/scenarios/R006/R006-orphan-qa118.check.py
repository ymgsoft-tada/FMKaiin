# R006-orphan-qa118 の出力を確かめる。使い方: python R006-orphan-qa118.check.py <作業フォルダー>（部品は r006_check.py）
import sys

import r006_check

c = r006_check.Checker(sys.argv[1])
c.all_pdfs()
c.finish()
