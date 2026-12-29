# xldiff.py a.txt b.txt [n]  XlDump の 2 つの書き出しを、項目の種類ごとに比べる
import sys,re
from collections import defaultdict
def load(p):
    d={}
    for l in open(p,encoding='utf-8'):
        f=l.rstrip('\n').split('\t'); d[(f[0],f[1])]=f[2] if len(f)>2 else ''
    return d
a,b=load(sys.argv[1]),load(sys.argv[2]); n=int(sys.argv[3]) if len(sys.argv)>3 else 4
def nv(k,v):
    t=k[1].split(' ')[0]
    if v is None: return {'fmt':'General','border':'None None None None','fill':'-','lock':'True','fcolor':'auto'}.get(t)
    if t=='cell' or t=='cache':
        if v in('s:',): return None
        if v.startswith('n:'):
            return 'n:%.10g'%float(v[2:])
        if v.startswith('f:'): return v.replace(' ','')
    if t=='font': return v.replace(' ','').replace('　','')
    return v
g=defaultdict(list)
for k in sorted(set(a)|set(b)):
    x,y=nv(k,a.get(k)),nv(k,b.get(k))
    if x!=y and '?' in (x,y): g0=g['読めない書体']; g0.append((k,x,y)); continue
    if x!=y and k[1].split(' ')[0] in('align','font','fcolor') and (a.get(k) is None or b.get(k) is None): continue
    if x!=y: g[(k[1].split(' ')[0])].append((k,x,y))
g={t:v for t,v in g.items() if '_' not in t[:1]} if '--all' in sys.argv else g
print('%s : %s'%(sys.argv[1].split('/')[-1],'同じ' if not g else ' '.join('%s=%d'%(t,len(v)) for t,v in sorted(g.items()))))
for t,v in sorted(g.items()):
    for k,x,y in v[:n]: print('   ',k[0],k[1],'|',(x or '(なし)')[:110],'→',(y or '(なし)')[:110])
