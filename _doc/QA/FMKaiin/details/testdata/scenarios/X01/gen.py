# 前の版との比べ(X01)のシナリオを、両方の版の分つくる。違いは Excel の拡張子だけ
import os
H=os.path.dirname(os.path.abspath(__file__))
LOGIN=['login 1 mihon','wait FormMain2']
def hiki(ym,msgs=('Yes','OK')):
    return ['click navHikiotoshi','click btnHikiotoshi','wait FormHikiotoshi2','set iDateYM '+ym,'wait FormHikiotoshi2','key F5']+['msgbox '+m for m in msgs]+['wait-long FormHikiotoshi2 900','dump-table dvGrid out\\hiki-grid.tsv','key F12','wait FormMain2']
def text(btn,form,sets,fn):
    return ['click '+btn,'wait '+form]+sets+['key F11','filedialog out\\'+fn,'wait-long FormLogView2 600','dump-table Table out\\'+fn+'.log.tsv','click btnClose','wait '+form,'key F12','wait FormMain2']
def rep(btn,form,cases):
    r=['click '+btn,'wait '+form]
    for fn,sets in cases:
        r+=sets+['key F9','wait-long FormReportPreview2 900','show-value repInfo.Reportname','show-value repInfo.MaxPage','click btnSave','filedialog out\\'+fn+'.pdf','wait-long FormReportPreview2 1800','close','wait '+form]
    return r+['key F12','wait FormMain2']
def xls(btn,form,cases,ext='.xls'):
    r=['click '+btn,'wait '+form]
    for fn,sets in cases:
        r+=sets+['key F11','filedialog out\\'+fn+ext,'sleep 3000','wait-long '+form+' 600','expect-file out\\'+fn+ext+' exists']
    return r+['key F12','wait FormMain2']
def money(ym,date,name):
    d=['set iDateYM '+ym,'set iDate '+date]
    return (text('btnCreateBankFile','FormCreateBankFile2',d,'fb.txt')+text('btnCreateIfaxFile','FormCreateIfaxFile2',[],'ifax.txt')
      +xls('btnXlsFurikomi','FormOutExcelFurikomi2',[('furikomi',d)])
      +xls('btnXlsFurikomiIrai','FormOutExcelFurikomiIrai2',[('irai',d)],'.xlsx')
      +xls('btnXlsNofusho','FormOutExcelNofusho2',[('nofu-nichii',d+['set rdoNichii checked:true']),('nofu-keni',['set rdoKeni checked:true']),('nofu-shii',['set rdoShii checked:true'])]))
def hikirep(ym,ymfrom,year,multi=True):
    t='set iTaishoYM '+ym
    m=['set rdoFukusu checked:true','set iTaishoYM '+ymfrom,'set iTaishoYMTo '+ym]
    def c(n): return [(n,[t])]+([(n+'-fuku',m)] if multi else [])
    return (rep('btnRepHikiMeisai','FormOutHikiotoshiKaiinMeisai2',c('R-kaiinmeisai'))
      +rep('btnRepHikiotoshiKakunin','FormOutHikiotoshiKakunin2',c('R-kakunin'))
      +rep('btnRepSeikyuMinyukin','FormOutSeikyuMinyukin2',[('R-seikyu',[t])])
      +rep('btnRepChosyuMeisaiYear','FormOutChosyuMeisaiYear2',[('R-chosyuyear',['set iTaishoYear '+year])])
      +rep('btnRepHikiIkaiMeisai','FormOutHikiotoshiIkaiMeisai2',c('R-ikaimeisai'))
      +rep('btnRepHikiIkaiShukei','FormOutHikiotoshiIkaiShukei2',c('R-ikaishukei'))
      +rep('btnRepHikiKozaShukei','FormOutHikiotoshiKozaShukei2',c('R-kozashukei')))
def kaiinrep(ym,year):
    return (['click navKaiin']+rep('btnRepKaiinJoho','FormOutKaiinJoho2',[('R-kaiinjoho',['set chkTaikai checked:true'])])
      +rep('btnRepKaiinList','FormOutKaiinList2',[('R-kaiinlist-bank',['set rdoBank checked:true']),('R-kaiinlist-ikai',['set rdoIkai checked:true'])])
      +rep('btnRepIryoKikanJoho','FormOutIryoKikan2',[('R-iryojoho',['set iIryo index:0'])])
      +rep('btnRepIryoKikanList','FormOutIryoKikan2',[('R-iryolist',[])])
      +rep('btnRepKaihiUchiwakeMonth','FormOutKaihiUchiwakeMonth2',[('R-uchiwakemonth',['set iTaishoYM '+ym])])
      +rep('btnRepKaihiUchiwakeYear','FormOutKaihiUchiwakeYear2',[('R-uchiwakeyear',['set iTaishoYear '+year])])
      +rep('btnRepKaihiList','FormOutKaihiList2',[('R-kaihilist',[]),('R-kaihilist-bank',['set iFlgBankList checked:true'])])
      +rep('btnRepKaihiYoteiYear','FormOutKaihiYoteiYear2',[('R-yoteiyear',['set iTaishoYM '+ym])]))
def label():
    r=['click navHikiotoshi','click btnRepAtenaLabel','wait FormOutAtenaLabel2']
    x=rep('btnRepAtenaLabel','FormOutAtenaLabel2',[('R-atena-kaiin%d'%i,['set rdoKaiin checked:true','set cmbPaper index:%d'%i]) for i in range(3)]+[('R-atena-ikai',['set rdoIkai checked:true','set cmbPaper index:0']),('R-atena-iryo',['set rdoIryo checked:true'])])
    return ['click navHikiotoshi']+x
def otherxls(year,idx):
    f=[]
    for i in idx:
        for r in('Nyukai','NyukaiKenshui','Henko','HenkoKorei','Henko4joC'):
            f.append(('sin-%s-%d'%(r,i),['set iKaiinFrom index:%d'%i,'set rdo%s checked:true'%r]))
    n=[('nen-%s-%d'%(r,i),['set iYear '+year,'set iKaiinFrom index:%d'%i,'set rdo%s checked:true'%r]) for i in idx for r in('Yotei','Jisseki')]
    return ['click navKaiin']+xls('btnXlsKaihiShinsei','FormOutExcelKaihiShinsei2',f)+xls('btnXlsShiminByoin','FormOutExcelShimingyoinKaihi2',[('shimin-%s-%d'%(r,p),['set iYear '+year,'set iPeriod index:%d'%p,'set rdo%s checked:true'%r]) for p in(0,1) for r in('Ken','Shi')])+xls('btnXlsNenkanChoshu','FormOutExcelNenkanChoshu2',n)
def dumps():
    r=[]
    def f(btn,form,dl=()):
        r.extend(['click '+btn,'wait '+form,'sleep 700','dump-form dump\\'+form+('-'+btn if form=='FormOutIryoKikan2' else '')+'.tsv'])
        for i,(ops,d,close) in enumerate(dl):
            r.extend(ops+['wait '+d,'sleep 700','dump-form dump\\%s-%d.tsv'%(d,i)]+close+['wait '+form])
        r.extend(['key F12','wait FormMain2'])
    r+=LOGIN+['dump-form dump\\FormMain2.tsv','click navKaiin']
    E=['close'];sel=['select-row grid 0']
    f('btnKaiin','FormKaiin2',[(['key F2'],'FormKaiin2_DlgEntry',E),(sel+['key F3'],'FormKaiin2_DlgEntry',E),(sel+['key F9'],'FormKaiin2_DlgChosei',E),(sel+['key F6'],'FormKaiin2_DlgHistory',E)])
    f('btnMamisImport','FormMamisImport2')
    for b,g in (('btnRepKaiinJoho','FormOutKaiinJoho2'),('btnRepKaiinList','FormOutKaiinList2'),('btnRepIryoKikanJoho','FormOutIryoKikan2'),('btnRepIryoKikanList','FormOutIryoKikan2'),('btnRepKaihiUchiwakeMonth','FormOutKaihiUchiwakeMonth2'),('btnRepKaihiUchiwakeYear','FormOutKaihiUchiwakeYear2'),('btnRepKaihiList','FormOutKaihiList2'),('btnRepKaihiYoteiYear','FormOutKaihiYoteiYear2'),('btnXlsKaihiShinsei','FormOutExcelKaihiShinsei2'),('btnXlsShiminByoin','FormOutExcelShimingyoinKaihi2'),('btnXlsNenkanChoshu','FormOutExcelNenkanChoshu2')): f(b,g)
    r.append('click navHikiotoshi')
    f('btnHikiotoshi','FormHikiotoshi2',[(['key F8'],'FormHikiotoshi2_DlgEntry',E)])
    for b,g in (('btnCreateBankFile','FormCreateBankFile2'),('btnCreateIfaxFile','FormCreateIfaxFile2'),('btnRepHikiMeisai','FormOutHikiotoshiKaiinMeisai2'),('btnRepHikiotoshiKakunin','FormOutHikiotoshiKakunin2'),('btnRepSeikyuMinyukin','FormOutSeikyuMinyukin2'),('btnRepChosyuMeisaiYear','FormOutChosyuMeisaiYear2'),('btnRepHikiIkaiMeisai','FormOutHikiotoshiIkaiMeisai2'),('btnRepHikiIkaiShukei','FormOutHikiotoshiIkaiShukei2'),('btnRepHikiKozaShukei','FormOutHikiotoshiKozaShukei2'),('btnRepAtenaLabel','FormOutAtenaLabel2'),('btnXlsFurikomi','FormOutExcelFurikomi2'),('btnXlsFurikomiIrai','FormOutExcelFurikomiIrai2'),('btnXlsNofusho','FormOutExcelNofusho2')): f(b,g)
    r.append('click navMaster')
    f('btnMasterBasic','FormMasterBasic2')
    for b,g in (('btnMasterTantosha','FormMasterTantosha2'),('btnMasterBankCode','FormMasterBankCode2'),('btnMasterShinryoka','FormMasterShinryoka2'),('btnMasterIryoKikan','FormMasterIryoKikan2'),('btnMasterIkaiKaihi','FormMasterKaihi2')):
        f(b,g,[(['key F2'],g+'_DlgEntry',E),(sel+['key F3'],g+'_DlgEntry',E)])

    return r
EDIT='''set iName 変更　太郎
set iNameFurigana ﾍﾝｺｳ ﾀﾛｳ
set iNameOld 旧　太郎
set iNameFuriganaOld ｷｭｳ ﾀﾛｳ
set iSex index:2
set iBirthday 1970/02/03
set iPost1 251
set iPost2 0022
set iAddr1 藤沢市変更町1-2
set iAddr2 変更ビル2F
set iTel1_1 0466
set iTel1_2 22
set iTel1_3 3344
set iTel2_1 090
set iTel2_2 1234
set iTel2_3 5678
set iFax_1 0466
set iFax_2 22
set iFax_3 3355
set iMail1 henkou@example.jp
set iIsekiTourokuNo 123456
set iIsekiTorokuDate 1995/04/01
set iShusshinKou 変更大学医学部
set iSotsugyoNengetsu 1991/03/01
set iShusshinDaigakuin 変更大学院
set iShuryoNengetsu 1995/03/01
set iGakuiNengetsu 1996/03/01
set iKaiinKbn index:5
set iGenmen index:1
set iNyukaiDate 1999/04/01
set iShinseiDate 1999/03/01
set iShoninDate 1999/03/20'''.split('\n')
def kaiin():
    r=LOGIN+['click btnKaiin','wait FormKaiin2','key F2','wait FormKaiin2_DlgEntry','show-value iCode.Text']
    r+=[x.replace('変更　太郎','新規　太郎').replace('123456','654321') for x in EDIT]+['key F11','wait FormKaiin2']
    r+=['select-row grid 1','key F3','wait FormKaiin2_DlgEntry']+EDIT+['key F11','wait FormKaiin2']
    r+=['select-row grid 2','key F3','wait FormKaiin2_DlgEntry','set iMemo 覚え書き','set iBunshoSofu index:1','set iKaihiUchiwake index:1','set iFaxSofu index:1','key F11','wait FormKaiin2']
    r+=['key F12','wait FormMain2']
    return r
S={
 'kaiin':('qa-demo',600,kaiin()),
 'dump':('qa-demo',900,dumps()),
 'smoke':('qa-demo',600,LOGIN+['click navHikiotoshi']+rep('btnRepHikiotoshiKakunin','FormOutHikiotoshiKakunin2',[('R-kakunin',['set iTaishoYM 2026/12/01'])])+xls('btnXlsFurikomi','FormOutExcelFurikomi2',[('furikomi',['set iDateYM 2026/12/01','set iDate 2026/12/25'])])),
 'demo-money':('qa-demo',2400,LOGIN+hiki('2027/01/01')+money('2027/01/01','2027/01/27','demo')),
 'demo-hrep':('qa-demo',3600,LOGIN+hiki('2027/01/01')+hikirep('2027/01/01','2026/10/01','2026/04/01')),
 'demo-krep':('qa-demo',3600,LOGIN+kaiinrep('2026/12/01','2026/04/01')+label()),
 'demo-xls':('qa-demo',2400,LOGIN+otherxls('2026/04/01',(0,3,7))),
 'bnd-money':('qa-boundary',2400,LOGIN+hiki('2026/12/01')+money('2026/12/01','2026/12/25','bnd')),
 'bnd-hrep':('qa-boundary',3600,LOGIN+hiki('2026/12/01')+hikirep('2026/12/01','2026/10/01','2026/04/01')),
 'bnd-krep':('qa-boundary',3600,LOGIN+kaiinrep('2026/11/01','2026/04/01')+label()),
 'bnd-xls':('qa-boundary',2400,LOGIN+otherxls('2026/04/01',(1,4,9))),
 'load-money':('qa-load',3600,LOGIN+hiki('2026/12/01')+money('2026/12/01','2026/12/25','load')),
 'load-hrep':('qa-load',5400,LOGIN+['click navHikiotoshi']+hikirep('2026/11/01','2026/10/01','2026/04/01',False)),
}
if __name__=='__main__':
    for v,ext in(('v101','.xls'),('v110','.xlsx')):
        os.makedirs(H+'/'+v,exist_ok=True)
        for k,(db,to,l) in S.items():
            o=[]
            for x in l:
                if v=='v110' and x.endswith(('.xls','.xls exists')): x=x.replace('.xls','.xlsx')
                o.append(x)
                if v=='v110' and x=='show-value repInfo.MaxPage': o+=['show-value repInfo.OffsetXMm','show-value repInfo.OffsetYMm']
            open('%s/%s/%s.txt'%(H,v,k),'w',encoding='utf-8',newline='\n').write('#db %s\n#timeout %d\n'%(db,to)+'\n'.join(o)+'\n')
