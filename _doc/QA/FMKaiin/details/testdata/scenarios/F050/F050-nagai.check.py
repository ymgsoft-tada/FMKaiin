# -*- coding: utf-8 -*-
# F050-nagai の照らし: 長い値のファイルの突合・移行で、DB の 4 つの表が 1 行も変わらないことと、知らせに長い値が出ていないこと
import os, sys
sys.stdout.reconfigure(encoding='utf-8')
top = sys.argv[1]
names = {f: os.path.join(d, f) for d, _, fs in os.walk(top) for f in fs}
ng = 0


def read(name):
    with open(names[name], encoding='utf-8-sig', newline='') as f:
        return f.read()


def check(ok, text):
    global ng
    print(('ok ' if ok else 'NG ') + text)
    ng += not ok


for t in ('kaihi', 'kikan', 'kaiin', 'ido'):
    a, b = read('pre-%s.tsv' % t), read('after-%s.tsv' % t)
    check(a == b and a.count('\n') > 1, '長い値のファイルの後も、%s の表が同じ（%d 行）' % (t, a.count('\n')))
for t in ('kaihi', 'kikan', 'kaiin'):
    for k in ('check', 'exec'):
        rows = [r for r in read('long-%s-%s.tsv' % (t, k)).splitlines() if '超えて' in r or '正しくありません' in r]
        longest = max(map(len, rows), default=0)
        check(0 < longest <= 150, 'long-%s-%s の誤りの行（%d 件）の、いちばん長い行は %d 字' % (t, k, len(rows), longest))
sys.exit(1 if ng else 0)
