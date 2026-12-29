# diffdump.py <A.tsv> <B.tsv> [見せる行の数]
# dump-all.ps1 の書き出しを、全表・全列で比べる。表ごとに、A にだけある行・B にだけある行の数を出す。
import sys
from collections import Counter
if len(sys.argv) < 3 or not sys.argv[1] or not sys.argv[2]:
    print('NG 引数が空'); sys.exit(2)
show = int(sys.argv[3]) if len(sys.argv) > 3 else 6
def load(p):
    t, rows, cols = {}, {}, {}
    for l in open(p, encoding='utf-8'):
        l = l.rstrip('\n')
        if l.startswith('#\t'):
            _, name, n, c = l.split('\t', 3); t[name] = int(n); cols[name] = c; rows.setdefault(name, Counter())
        else:
            name = l.split('\t', 1)[0]; rows.setdefault(name, Counter())[l] += 1
    return t, rows, cols
ta, ra, ca = load(sys.argv[1]); tb, rb, cb = load(sys.argv[2])
same = True
for name in sorted(set(ta) | set(tb)):
    if name not in ta or name not in tb:
        print(f'表 {name}: 片方にだけある'); same = False; continue
    if ca[name] != cb[name]:
        print(f'表 {name}: 列が違う'); same = False
    oa = ra[name] - rb[name]; ob = rb[name] - ra[name]
    if oa or ob:
        same = False
        print(f'表 {name}: 行 {ta[name]} / {tb[name]}  A だけ {sum(oa.values())}  B だけ {sum(ob.values())}')
        for l in list(oa)[:show]: print('  A:', l[:300])
        for l in list(ob)[:show]: print('  B:', l[:300])
print('全表・全列が同じ' if same else '違いあり', f'（表 {len(ta)} / {len(tb)}、行 {sum(ta.values())} / {sum(tb.values())}）')
