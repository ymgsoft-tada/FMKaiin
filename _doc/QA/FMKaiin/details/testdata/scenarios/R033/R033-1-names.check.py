# R033-1-names の出力（会費納付書・市医）を照らす。引数は作業フォルダー。確かめることは R031/nof.py の先頭（氏名が読めるか、QA-155 は目で見る）
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R031"))
import nof
sys.exit(nof.main(sys.argv[1]))
