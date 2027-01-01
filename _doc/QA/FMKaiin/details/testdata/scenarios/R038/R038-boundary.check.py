# R038-boundary の照合: FB データ作成の結果のログを出した CSV（out\log.csv、UTF-8（BOM 付き））の見出しと列の数。確かめることは r038log.py の先頭
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r038log
ck = r038log.Ck()
r038log.check(ck, r038log.rows(sys.argv[1]))
sys.exit(ck.finish())
