# dbdiff.py a.tsv b.tsv [--ignore col,col] [--key]  2 つの DB の書き出しを比べる。ID_Auto と LastUpdate の違いは別に数える
import sys
def load(p):
    t={};cols=[]
    for l in open(p,encoding='utf-8'):
        f=l.rstrip('\n').split('\t')
        if f[0]=='COL': cols.append(tuple(f[1:]))
        elif f[0]=='HDR': h=f[2:]; t[f[1]]=(h,[])
        elif f[0]=='ROW': t[f[1]][1].append(f[2:])
    return t,cols
ign=set(sys.argv[sys.argv.index('--ignore')+1].split(',')) if '--ignore' in sys.argv else set()
a,ca=load(sys.argv[1]); b,cb=load(sys.argv[2])
bad=0
for c in sorted(set(ca)^set(cb)): print('列の定義の違い', 'A' if c in ca else 'B', c); bad+=1
for n in sorted(set(a)|set(b)):
    if n not in a or n not in b: print('表が片方だけ', n); bad+=1; continue
    h,ra=a[n]; hb,rb=b[n]
    if h!=hb: print(n,'見出しが違う'); bad+=1; continue
    keep=[i for i,x in enumerate(h) if x not in ign and x not in ('ID_Auto','LastUpdate')]
    sa=sorted(tuple(r[i] for i in keep) for r in ra); sb=sorted(tuple(r[i] for i in keep) for r in rb)
    auto='ID_Auto' in h and [r[h.index('ID_Auto')] for r in ra]!=[r[h.index('ID_Auto')] for r in rb]
    if sa==sb and not auto: print('同じ',n,len(ra)); continue
    if sa==sb: print('同じ(ID_Auto だけ違う)',n,len(ra)); continue
    bad+=1
    print('違う',n,'行',len(ra),len(rb))
    from collections import Counter
    xa=Counter(sa);xb=Counter(sb); oa=list((xa-xb).elements()); ob=list((xb-xa).elements())
    kh=[h[i] for i in keep]
    for i,(x,y) in enumerate(list(zip(oa,ob))[:int(8)]):
        print('   ',[ (kh[j],x[j][:60],y[j][:60]) for j in range(len(kh)) if x[j]!=y[j] ][:12])
    print('    A だけ',len(oa),'B だけ',len(ob))
print('違いのある表・定義:',bad)
sys.exit(1 if bad else 0)
