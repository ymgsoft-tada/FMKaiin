# -*- coding: utf-8 -*-
# redo-RE-K34-ifax: ログ出力の CSV（UTF-8（BOM 付き）。QA-162）が、画面の表（dump-table の TSV、UTF-8）と同じ行・同じ内容か。引数は作業フォルダー
import sys, os, csv, io
w = sys.argv[1] if len(sys.argv) > 1 else ''
if not w or not os.path.isdir(w):
    sys.exit('作業フォルダーがありません')
scr = [l.rstrip('\r\n').split('\t') for l in io.open(os.path.join(w, 'out', 're-ifax-log-screen.tsv'), encoding='utf-8-sig') if l.strip()]
raw = open(os.path.join(w, 'out', 're-ifax-log.csv'), 'rb').read()
if not raw.startswith(b'\xef\xbb\xbf'):
    print('NG 先頭に UTF-8 の BOM が無い（QA-162）。先頭は ' + raw[:3].hex(' '))
    sys.exit(1)
txt = raw.decode('utf-8-sig')
rows = list(csv.reader(io.StringIO(txt)))
print('ok screen rows', len(scr) - 1, 'csv rows', len(rows) - 1, 'csv header', rows[0])
ng = 0
if len(scr) != len(rows):
    print('NG 行数 期待 %d / 実際 %d' % (len(scr) - 1, len(rows) - 1)); ng += 1
msgs_s = [r[-1] for r in scr[1:]]
msgs_c = [r[-1] for r in rows[1:]]
for i, (a, b) in enumerate(zip(msgs_s, msgs_c)):
    if a != b:
        print('NG 本文の行 期待 %r / 実際 %r（%d 行め）' % (a, b, i + 1)); ng += 1
print('ok 本文が同じ' if ng == 0 else 'NG の数: %d' % ng)
sys.exit(1 if ng else 0)
