# R030-check.py <demo|boundary|load> <outフォルダー> : 期待値(expected)と、振込依頼書・納付書・総合振込・FB を突き合わせる
import sys,glob,os,csv,collections,datetime
from xlsx_read import rd
E=os.path.join(os.path.dirname(os.path.abspath(__file__)),"..","..","expected","")
st,out=sys.argv[1:3]
R=lambda f:list(csv.DictReader(open(E+st+"/"+f+".csv",encoding="utf-8-sig")))
fu,no,mo,ka=R("furikomi"),R("nofusho"),{r["月度"]:r for r in R("hikiotoshi_month")},R("hikiotoshi_kaihi")
bad=0
def ck(l,e,a):
    global bad
    if e==a: print("ok",l,a)
    else: bad+=1; print("NG",l,"期待",e,"実際",a)
def col(i): return chr(65+i)
def num(x): return None if x in(None,"") else float(x)
def D(y,m):
    y,m=(y,m+1) if m<12 else (y+1,1); d=datetime.date(y,m,15)
    while d.weekday()>4: d+=datetime.timedelta(1)
    return (d-datetime.date(1899,12,30)).days
def koza(ym):
    r=mo.get(ym); return None if r is None else sum(float(r[k]) for k in("口座①","口座②","口座③"))
for f in sorted(glob.glob(out+"/irai-*.xlsx")):
    ym=os.path.basename(f)[5:11]; y,m=int(ym[:4]),int(ym[4:]); print("##",os.path.basename(f))
    o,dn,z,wb=rd(f); c,hid,root,_=o["振込依頼書"]
    months=[(y-1,12)]+[(y,i) for i in range(1,m+1)]
    for i,(a,b) in enumerate(months):
        k=f"{a}/{b:02d}"; C=col(7+i); e=collections.Counter(); etc=0
        for r in ka:
            if r["月度"]!=k: continue
            n=int(r["会費属性"]); n=25 if n==26 else n
            v=float(r["うち口座①～③"])
            if 1<=n<=40: e[n]+=v
            else: etc+=v
        have=k in mo and mo[k]["作り方"]=="直接" or (k in mo and num(c.get(C+"5",(None,))[0]) is not None)
        if not ka or (st=="load" and k<"2026/10"): 
            s=sum(num(c.get(C+str(r),(0,))[0]) or 0 for r in range(5,45)); print("   合計のみ",k,s,"口座分",koza(k)); continue
        act={r-4:num(c.get(C+str(r),(None,))[0]) for r in range(5,45)}
        # 25->? 第5グループ互助は第5グループに合算
        exp={n:(e[n] if have else None) for n in range(1,41)}
        if have:
            pass
        diff={n:(exp[n],act[n]) for n in exp if exp[n]!=act[n]}
        ck(f"{k} 行ごと",{},diff)
        ck(f"{k} 送金指定日",D(a,b),int(num(c[C+"3"][0])))
        ck(f"{k} 見出し",f"振込金額\n（{a}年{b}月分）",c[C+"4"][0])
        if (a,b)==(y,m):
            t=sum(v or 0 for v in act.values()); x=num(c.get("Y5",(0,))[0]) or 0
            ck(f"{k} 合計+行のない会費=口座分",koza(k),t+x)
            fee=sum(num(c[f"V{r}"][0]) for r in range(5,45)); fe=sum(float(r["手数料"]) for r in fu if r["月度"]==k)
            f99=sum(float(r["手数料"]) for r in fu if r["月度"]==k and int(r["会費属性"])>40)
            print("   手数料 依頼書",fee,"総合振込",fe,"うち行の無い属性",f99,"金額Y",c.get("Y4"),x)
            print("   前月比の式",c["X5"],c["X45"],"合計",c[C+"45"],"年",c["U45"], "通知",{q:v for q,v in o["送金通知"][0].items() if q in("G2","E22","E24","E26")}, o["人数変更通知"][0].get("G2"))
    print("   印刷範囲",dn,"計算",[e.attrib for e in wb.iter() if e.tag.endswith("calcPr")])
zok={"1":"日医","2":"県医","3":"市医"}
for f in sorted(glob.glob(out+"/nof-*.xlsx")):
    b=os.path.basename(f); ym=b[4:8]+"/"+b[8:10]; n=b[11]; print("##",b)
    o,dn,z,wb=rd(f); ck("シート",[f"{ym[:4]}年{int(ym[5:])}月"],list(o)); c,hid,root,_=list(o.values())[0]
    ex=[r for r in no if r["月度"]==ym and r["会費属性"]==n]; tr=lambda s:s[2:] if s.startswith(zok[n]) else s
    a=[]; r=6
    while c.get(f"D{r}",(None,None))[1] is None and r<300:
        if c.get(f"A{r}",(None,))[0]: a.append((c[f"A{r}"][0].strip("　"),num(c[f"B{r}"][0]),num(c[f"C{r}"][0]),num(c[f"D{r}"][0]),(c.get(f"G{r}") or (None,))[0]))
        r+=1
    tot=r; kb=[x for x in ex if x["行"]=="会費" and not (x["会費コード"].endswith("9999") and float(x["金額"])==0)]
    ek=collections.Counter((tr(x["名称"]),float(x["1件の金額"]),float(x["会員数か件数"]),float(x["金額"])) for x in kb)
    import re
    ac=collections.Counter((re.sub(r"([①-⑳]|\(\d+\))$","",x[0]) if False else x[0],*x[1:4]) for x in a)
    ekk=collections.Counter(ek); miss=ekk-ac; extra=ac-ekk
    ea=sorted((float(x["1件の金額"]),float(x["会員数か件数"]),float(x["金額"])) for x in ex if x["行"]!="会費"); xa=sorted(x[1:4] for x in extra.elements())
    ck("会員区分の行",[],list(miss)); 
    ck("調整の行",ea,xa) if len(ea)<40 or ea!=xa else print("ok 調整の行",len(ea))
    ck("合計",sum(float(x["金額"]) for x in ex),sum(x[3] for x in a))
    print("   行",len(a),"合計行",tot,{k:c.get(k+str(tot)) for k in "CD"},"C4",c["C4"],"E4",c["E4"][0],"A3",c["A3"][0],"G",[x[4] for x in a][:12],"印刷",[d for d in dn if 'Print' in d[0]],"非表示",len(hid),"計算",[e.attrib for e in wb.iter() if e.tag.endswith("calcPr")])
for f in sorted(glob.glob(out+"/furi-*.xlsx")):
    b=os.path.basename(f); k=b[5:9]+"/"+b[9:11]; o,dn,z,wb=rd(f); c=list(o.values())[0][0]
    rows=[(num(c.get(f"I{r}",(None,))[0]),num(c.get(f"J{r}",(None,))[0])) for r in range(4,400) if c.get(f"I{r}",(None,None))[1] is None and c.get(f"I{r}",(None,))[0]]
    print("##",b); ck("総合振込の合計=口座分",koza(k),sum(x[0] for x in rows)); ck("手数料",sum(float(r["手数料"]) for r in fu if r["月度"]==k),sum(x[1] or 0 for x in rows if x[1] is not None))
for f in glob.glob(out+"/FB*.TXT"):
    L=open(f,"rb").read().split(b"\r\n"); t=[l for l in L if l[:1]==b"8"][0]; k={"FB11":"2026/11","FB01":"2027/01"}[os.path.basename(f)[:4]]
    print("## FB",k,t[1:7],t[7:19]); ck("FB",(int(mo[k]["FBの件数"]),int(mo[k]["FBの金額"])),(int(t[1:7]),int(t[7:19])))
print("NG",bad)
