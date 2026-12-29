# difftsv.py <前のフォルダー> <後のフォルダー> [表...] : dumpall.sh の書き出しを ID_Auto ごとに全列で比べる
import sys, os, glob
sys.stdout.reconfigure(encoding="utf-8")
a, b = sys.argv[1], sys.argv[2]
only = sys.argv[3:]
def load(p):
    with open(p, encoding='utf-8') as f:
        lines = f.read().split('\n')
    head = lines[0].split('\t'); rows = {}
    for l in lines[1:]:
        if l == '': continue
        v = l.split('\t'); rows[v[0]] = dict(zip(head, v))
    return head, rows
for pa in sorted(glob.glob(os.path.join(a, '*.tsv'))):
    t = os.path.basename(pa)[:-4]
    if only and t not in only: continue
    pb = os.path.join(b, t + '.tsv')
    ha, ra = load(pa); hb, rb = load(pb)
    n = 0
    for k in sorted(set(ra) | set(rb), key=lambda x: int(x) if x.isdigit() else 0):
        x, y = ra.get(k), rb.get(k)
        if x is None: print(t, '追加', k, ' '.join('%s=%s' % (c, v) for c, v in y.items() if v not in ('NULL', '', '0', 'False'))); n += 1
        elif y is None: print(t, '削除', k, ' '.join('%s=%s' % (c, v) for c, v in x.items() if v not in ('NULL', '', '0', 'False'))); n += 1
        else:
            d = ['%s: %s -> %s' % (c, x[c], y.get(c)) for c in ha if x[c] != y.get(c)]
            if d: print(t, '変更', k, ' | '.join(d)); n += 1
    if n: print('--', t, n, '行が違う')
