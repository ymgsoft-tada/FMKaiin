# dumpall.ps1 の 2 つの出力を比べる。diffall.py <前.tsv> <後.tsv> [-lu]（-lu: 最終更新の日時・者の列を比べない）
import sys
def load(p):
    d, n = {}, {}
    for l in open(p, encoding='utf-8'):
        l = l.rstrip('\n')
        if l.startswith('#count\t'):
            _, t, c = l.split('\t'); n[t] = int(c); continue
        t, k, c, v = l.split('\t', 3)
        d.setdefault((t, k), {})[c] = v
    return d, n
(a, na), (b, nb) = load(sys.argv[1]), load(sys.argv[2])
ig = {'LastUpdate', 'LastUpdateUser', 'CreateDate'} if '-lu' in sys.argv else set()
for t in sorted(set(na) | set(nb)):
    if na.get(t) != nb.get(t): print('行数', t, na.get(t), '->', nb.get(t))
def key(k):
    return (k[0], int(k[1]) if k[1].lstrip('-').isdigit() else 0, k[1])
for k in sorted(set(a) | set(b), key=key):
    x, y = a.get(k), b.get(k)
    if x is None: print('追加', k[0], k[1], ' '.join(f'{c}={v}' for c, v in y.items() if v not in ('NULL', "''")))
    elif y is None: print('削除', k[0], k[1], ' '.join(f'{c}={v}' for c, v in x.items() if v not in ('NULL', "''")))
    else:
        df = [f'{c}: {x.get(c)} -> {y.get(c)}' for c in sorted(set(x) | set(y)) if x.get(c) != y.get(c) and c not in ig]
        if df: print('変更', k[0], k[1], ' | '.join(df))
