# R038-names の照合: ログの CSV（out\log.csv、Shift_JIS）のどの行も 3 列で、氏名の字が「?」に変わっていない
# 使い方: python R038-names.check.py <作業フォルダー>
import csv, io, os, sys

work = sys.argv[1]
ok = 0
ng = 0

def report(cond, msg):
    global ok, ng
    if cond:
        ok += 1
        print('ok ' + msg)
    else:
        ng += 1
        print('NG ' + msg)

data = open(os.path.join(work, 'out', 'log.csv'), 'rb').read()
text = data.decode('cp932')
rows = list(csv.reader(io.StringIO(text, newline='')))
report(rows[0] == ['No', '状況', '内容'], '見出しが No,状況,内容')
bad = [r[0] for r in rows if len(r) != 3]
report(not bad, 'どの行も 3 列（QA-161。3 列でない行の No: %s）' % ','.join(bad))
names = [r for r in rows if len(r) >= 3 and '会員CD:103' in ','.join(r)]
report(names and '?' not in ','.join(names[0]), '会員 103 の氏名が「?」に変わっていない（QA-162）')
print('検査 %d 件、NG %d 件' % (ok + ng, ng))
sys.exit(1 if ng else 0)
