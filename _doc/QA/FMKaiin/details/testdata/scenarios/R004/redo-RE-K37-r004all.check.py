# -*- coding: utf-8 -*-
# redo-RE-K37-r004all: 医療機関ごとの帳票の表（out/r004-<コード>.tsv）が、DB の医療機関（out/irk.tsv）のコードと名称を持つか。引数は作業フォルダー
import os, sys, io
w = sys.argv[1] if len(sys.argv) > 1 else ''
if not w or not os.path.isdir(w):
    sys.exit('作業フォルダーがありません')
out = os.path.join(w, 'out')
def rows(p):
    L = [l.rstrip('\r\n').split('\t') for l in io.open(p, encoding='utf-8-sig') if l.strip()]
    return [dict(zip(L[0], r)) for r in L[1:]]
irk = rows(os.path.join(out, 'irk.tsv'))
ng = 0; n = 0; cols = None
for r in irk:
    code = r['IRK_Code']; p = os.path.join(out, 'r004-%s.tsv' % code)
    if not os.path.exists(p):
        print('NG 帳票の表がある', code, '期待 ある / 実際 無い'); ng += 1; continue
    v = rows(p); n += 1
    if cols is None:
        cols = list(v[0].keys()) if v else []
        print('info 帳票の表の列', cols)
    text = '\t'.join('\t'.join(x.values()) for x in v)
    for k in ('IRK_Code', 'IRK_Name'):
        if r[k] and r[k] not in text:
            print('NG', code, k, '期待', repr(r[k]), '/ 実際 帳票に無い'); ng += 1
print('ok 照らした医療機関', n, '／DB', len(irk))
if n != len(irk):
    print('NG 照らした医療機関の数 期待', len(irk), '/ 実際', n)
    ng += 1
print('まとめ NG の数 %d' % ng if ng else 'ok すべて合う')
sys.exit(1 if ng else 0)
