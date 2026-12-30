# R038-names の照合: ログの CSV（out\log.csv、Shift_JIS）のどの行も 3 列で、氏名の字が「?」に変わっていない
# 使い方: python R038-names.check.py <作業フォルダー>
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r038log
ck = r038log.Ck()
R = r038log.rows(sys.argv[1])
r038log.check(ck, R)
names = [r for r in R if len(r) >= 3 and '会員CD:103' in ','.join(r)]
ck.check('会員 103 の行がある', True, bool(names))
ck.check('会員 103 の氏名が「?」に変わっていない（QA-162）', False, bool(names) and '?' in ','.join(names[0]))
sys.exit(ck.finish())
