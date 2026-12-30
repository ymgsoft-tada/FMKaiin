# R031-1-footnote の出力（会費納付書）を照らす。引数は作業フォルダー。確かめることは nof.py の先頭
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import nof
sys.exit(nof.main(sys.argv[1]))
