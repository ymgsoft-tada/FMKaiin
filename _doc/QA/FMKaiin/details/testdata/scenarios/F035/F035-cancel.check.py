# F035-cancel の請求書に、取り消した名称が出ていないこと。口座名義は登録済みの名称（QA-090 の正しくは）
import os, sys
import pymupdf
p = os.path.join(sys.argv[1], 'out', 'cancel-r015.pdf')
t = pymupdf.open(p)[0].get_text()
ok = True
if '取消した名称' in t:
    print('NG 取り消した名称 期待 請求書に出ない / 実際 出ている'); ok = False
else:
    print('ok 取り消した名称は出ていない')
if '見本市医師会' not in t:
    print('NG 登録済みの名称 期待 請求書に出る / 実際 出ていない'); ok = False
else:
    print('ok 登録済みの名称が出ている')
sys.exit(0 if ok else 1)
