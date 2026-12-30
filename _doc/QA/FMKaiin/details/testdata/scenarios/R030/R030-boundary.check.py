# R030-boundary の出力を、R030-check.py（期待値 testdata/expected/boundary）で照らす。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r030run
sys.exit(r030run.main(sys.argv[1], "boundary"))
