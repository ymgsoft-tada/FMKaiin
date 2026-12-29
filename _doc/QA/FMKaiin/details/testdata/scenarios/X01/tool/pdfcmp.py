# pdfcmp.py a.pdf b.pdf [例の数]  2 つの版の PDF を比べる: ページ数・紙・文字(字ごと)・位置のずれ・字の大きさ・線と塗りの数
import sys,fitz,unicodedata
from collections import defaultdict,Counter
def page(p):
    out=[]
    for b in p.get_text('rawdict',flags=0)['blocks']:
        for l in b.get('lines',[]):
            for s in l['spans']:
                for c in s['chars']:
                    if c['c'].strip()=='' : continue
                    out.append((unicodedata.normalize('NFKC',c['c']),c['origin'][0],c['origin'][1],s['size'],s['font'],s['color'],c['c']))
    return out
def rows(cs):
    d=defaultdict(list)
    for c in cs: d[round(c[2]/3)].append(c)
    return [''.join(x[6] for x in sorted(v,key=lambda x:x[1])) for k,v in sorted(d.items())]
def shift(b):
    # 1.1.0 は、この PC のレジストリの古い余白の値(0,0)を当てて動く。台本が書き出した量を、実行の記録から取る
    import os,re
    log=os.path.join(os.path.dirname(os.path.dirname(b)),'driver.log'); x=y=0.0
    if os.path.exists(log):
        for l in open(log,encoding='utf-8'):
            m=re.search(r'Offset([XY])Mm +\[値: ([-0-9.]+)',l)
            if m and m[1]=='X': x=float(m[2])
            elif m: y=float(m[2])
            if ('out\\'+os.path.basename(b)+' ') in l: return x*72/25.4,y*72/25.4
    return 0.0,0.0
def main(a,b,n=5):
    sx,sy=shift(b)
    A,B=fitz.open(a),fitz.open(b); nm=a.replace('\\','/').split('/')[-1]
    res=['%s ページ %d/%d 余白の動き %.1f,%.1f'%(nm,len(A),len(B),sx,sy)]; ex=[]
    un1=un2=0; DX=[];DY=[];sz=Counter();col=Counter();tot=0;ln=[0,0]; badpg=[]
    for i in range(max(len(A),len(B))):
        if i>=len(A) or i>=len(B): continue
        if A[i].rect!=B[i].rect and (abs(A[i].rect.width-B[i].rect.width)>1 or abs(A[i].rect.height-B[i].rect.height)>1): ex.append('p%d 紙 %s / %s'%(i+1,A[i].rect,B[i].rect))
        x,y=page(A[i]),[(c[0],c[1]-sx,c[2]-sy)+c[3:] for c in page(B[i])]; tot+=len(x)
        g=defaultdict(list)
        for c in y: g[c[0]].append(c)
        lost=[]
        for c in sorted(x,key=lambda c:(c[2],c[1])):
            l=g.get(c[0])
            if not l: lost.append(c); continue
            k=min(range(len(l)),key=lambda j:abs(l[j][1]-c[1])+2*abs(l[j][2]-c[2])); d=l.pop(k)
            DX.append(d[1]-c[1]);DY.append(d[2]-c[2])
            if abs(d[1]-c[1])>8 or abs(d[2]-c[2])>3: ex.append('p%d 「%s」 (%.1f,%.1f)→(%.1f,%.1f)'%(i+1,c[6],c[1],c[2],d[1],d[2]))
            if abs(d[3]-c[3])>0.15: sz['%.1f→%.1f'%(c[3],d[3])]+=1
            if d[5]!=c[5]: col['%06x→%06x'%(c[5],d[5])]+=1
        more=[c for l in g.values() for c in l]
        un1+=len(lost);un2+=len(more)
        if lost or more: badpg.append(i+1); ex.append('p%d 旧だけ「%s」 新だけ「%s」'%(i+1,'|'.join(rows(lost))[:160],'|'.join(rows(more))[:160]))
    q=lambda v,t: sorted(abs(z) for z in v)[min(len(v)-1,int(len(v)*t))] if v else 0
    res.append('字 %d 旧だけ %d 新だけ %d(%d ページ) | 横のずれ 中央 %.2f 99%% %.2f 最大 %.2f | 縦 中央 %.2f 99%% %.2f 最大 %.2f'%(tot,un1,un2,len(badpg),q(DX,.5),q(DX,.99),q(DX,1),q(DY,.5),q(DY,.99),q(DY,1)))
    if sz: res.append('大きさ '+' '.join('%s×%d'%k for k in sz.most_common(4)))
    if col: res.append('色 '+' '.join('%s×%d'%k for k in col.most_common(4)))
    print(' | '.join(res))
    for e in ex[:n]: print('    ',e)
    if len(ex)>n: print('     …ほか',len(ex)-n)
main(sys.argv[1],sys.argv[2],int(sys.argv[3]) if len(sys.argv)>3 else 5)
