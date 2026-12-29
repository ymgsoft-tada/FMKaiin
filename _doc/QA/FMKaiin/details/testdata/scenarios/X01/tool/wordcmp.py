# wordcmp.py a.pdf b.pdf   升ごとの語(近い字のまとまり)を並べ替えて比べる。字の順の入れ替わり(00001 と 10000 など)を拾う
import sys,fitz,unicodedata,os
from collections import Counter
def words(p):
    c=Counter()
    for w in p.get_text('words'):
        t=unicodedata.normalize('NFKC',w[4]).strip()
        if t and ':' not in t: c[t]+=1
    return c
A,B=fitz.open(sys.argv[1]),fitz.open(sys.argv[2]); bad=[]
for i in range(min(len(A),len(B))):
    x,y=words(A[i]),words(B[i]); d1,d2=x-y,y-x
    if d1 or d2: bad.append((i+1,dict(d1),dict(d2)))
print(os.path.basename(sys.argv[1]),'ページ %d/%d'%(len(A),len(B)),'語の違うページ',len(bad))
for b in bad[:int(sys.argv[3]) if len(sys.argv)>3 else 3]: print('    p%d 旧だけ %s 新だけ %s'%(b[0],str(b[1])[:160],str(b[2])[:160]))
