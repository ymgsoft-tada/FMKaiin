# X03-year の出力を確かめる。使い方: python X03-year.check.py <作業フォルダー>（PyMuPDF の入った Python。部品は x03_check.py）
import os
import runpy
import sys

sys.argv = [sys.argv[0], sys.argv[1], "12"]
runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), "x03_check.py"), run_name="__main__")
