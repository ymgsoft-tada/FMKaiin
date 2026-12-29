# linecmp.py a.pdf b.pdf [ページの上限]  罫線と塗りを、絵にして比べる。長さ 30 ドット(15pt)以上の線のうち、相手の 2 ドット(1pt)以内に線の無い所を数える
import sys,fitz,numpy as np
sys.argv_=sys.argv
def shift(b):
    import os,re
    log=os.path.join(os.path.dirname(os.path.dirname(b)),'driver.log'); x=y=0.0
    if os.path.exists(log):
        for l in open(log,encoding='utf-8'):
            m=re.search(r'Offset([XY])Mm +\[値: ([-0-9.]+)',l)
            if m and m[1]=='X': x=float(m[2])
            elif m: y=float(m[2])
            if ('out\\'+os.path.basename(b)+' ') in l: return x*72/25.4,y*72/25.4
    return 0.0,0.0
def img(p,sx=0,sy=0):
    r=p.rect; M=fitz.Matrix(2,2)
    pm=p.get_pixmap(matrix=M,colorspace=fitz.csGRAY,clip=fitz.Rect(30+sx,30+sy,r.width-30+sx,r.height-30+sy))
    return np.frombuffer(pm.samples,np.uint8).reshape(pm.height,pm.stride)[:,:pm.width]
def runs(m,n,ax):
    if ax==0: return runs(m.T,n,1).T
    c=np.cumsum(np.pad(m.astype(np.int32),((0,0),(1,0))),1); full=(c[:,n:]-c[:,:-n])==n; o=np.zeros_like(m)
    for k in range(n): o[:,k:k+full.shape[1]]|=full
    return o
def dil(m,r):
    o=m.copy()
    for a in(0,1):
        t=o.copy()
        for k in range(1,r+1): t|=np.roll(o,k,a)|np.roll(o,-k,a)
        o=t
    return o
A,B=fitz.open(sys.argv[1]),fitz.open(sys.argv[2]); sx,sy=shift(sys.argv[2]); lim=int(sys.argv[3]) if len(sys.argv)>3 else 12
tot=[0,0,0,0]; bad=[]; fillbad=0
idx=sorted(set(np.linspace(0,min(len(A),len(B))-1,min(lim,len(A),len(B))).astype(int)))
for i in map(int,idx):
    a,b=img(A[i]),img(B[i],sx,sy); h,w=min(a.shape[0],b.shape[0]),min(a.shape[1],b.shape[1]); a,b=a[:h,:w],b[:h,:w]
    la=runs(a<190,30,0)|runs(a<190,30,1); lb=runs(b<190,30,0)|runs(b<190,30,1)
    x,y=la&~dil(lb,2),lb&~dil(la,2); tot[0]+=int(la.sum());tot[1]+=int(lb.sum());tot[2]+=int(x.sum());tot[3]+=int(y.sum())
    if x.sum()+y.sum()>60: 
        q=np.argwhere(x|y); bad.append((int(i)+1,int(x.sum()),int(y.sum()),tuple((q.min(0)[::-1]/2+30).round(1)),tuple((q.max(0)[::-1]/2+30).round(1))))
    H,V=h//16*16,w//16*16; f=lambda m: np.median(m[:H,:V].reshape(H//16,16,V//16,16).transpose(0,2,1,3).reshape(H//16,V//16,256),axis=2)
    fillbad+=int((abs(f(a)-f(b))>12).sum())
print('%s 見たページ %d | 線のドット %d/%d 相手に無い %d/%d | 塗りの違う升 %d'%(sys.argv[1].split('/')[-1],len(idx),*tot,fillbad))
for z in bad[:3]: print('     p%d 旧だけ %d 新だけ %d 範囲 %s-%s'%z)
