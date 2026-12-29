# gen3.py <書き出す先>…  入力の動き(X01-input)と CSV(X01-csv-*)の、前の版との比べのシナリオを作る
import sys
o=['#db qa-demo','#timeout 900','# 入力の動きの前の版との比べ。同じ字を打って、残った字と値を並べる。登録はしない','login 1 mihon','wait FormMain2']
def t(c,v,val=False):
    o.extend(['type %s %s'%(c,v),'vkey Tab','show-text %s'%c])
    if val: o.append('show-value %s.Value'%c)
o+=['click navHikiotoshi','click btnHikiotoshi','wait FormHikiotoshi2']
for v in ['2026/12','202612','R8/12','8/12','2612','12','R08.12','2026/13','1867/01','2100/12','S64/01','H31/05','abc','2027/02']: t('iDateYM',v,True)
o+=['key F12','wait FormMain2','click btnCreateBankFile','wait FormCreateBankFile2']
for v in ['2027/01/27','20270127','270127','0127','27','R9/1/27','2027/02/30','S64/1/8','H31/5/1','2101/01/01','12/31','31']: t('iDate',v,True)
o+=['key F12','wait FormMain2','click navKaiin','click btnKaiin','wait FormKaiin2','key F2','wait FormKaiin2_DlgEntry']
for c,vs in [('iCode',['1234567','12a45','-5','００１２３']),('iIsekiTourokuNo',['1234567','12a45','１２３']),('iPost1',['1234','１２３','ab1']),('iPost2',['12345']),
  ('iTel1_1',['012345','０４６６']),('iNameFurigana',['やまだ　たろう','ヤマダ','yamada','ﾊﾟﾋﾟ']),('iMail1',['ＡＢＣ@example.jp','かな@x'])]:
    for v in vs: t(c,v)
for v in ['1970/02/29','S45/2/3','450203','19700203','2101/1/1','0203','3']: t('iBirthday',v,True)
t('iName','あ'*60); t('iAddr1','住'*120)
o+=['close','try msgbox Yes','wait FormKaiin2','key F12','wait FormMain2']
o+=['click navMaster','click btnMasterIkaiKaihi','wait FormMasterKaihi2','key F2','wait FormMasterKaihi2_DlgEntry']
for v in ['123456','12a','-1','１２３','77777']: t('iCode',v)
o+=['close','try msgbox Yes','wait FormMasterKaihi2','key F12','wait FormMain2']
o=[('try '+l if l.startswith(('type','vkey','show')) else l) for l in o]
files={'input':o}
for db,name in(('qa-demo','csv-demo'),('qa-boundary','csv-bnd'),('qa-load','csv-load')):
    o=['#db '+db,'#timeout 900','# 会員の CSV と宛名ラベルの CSV の、前の版との比べ','login 1 mihon','wait FormMain2','click btnKaiin','wait FormKaiin2',
     'key F10','filedialog out\\kaiin.csv','wait-long FormLogView2 600','dump-table Table out\\kaiin.csv.log.tsv','click btnClose','wait FormKaiin2','key F12','wait FormMain2',
     'click navHikiotoshi','click btnRepAtenaLabel','wait FormOutAtenaLabel2']
    for r in('rdoKaiin','rdoIkai','rdoIryo'):
        o+=['set %s checked:true'%r,'key F7','filedialog out\\atena-%s.csv'%r,'wait-long FormLogView2 600','click btnClose','wait FormOutAtenaLabel2']
    files[name]=o+['key F12','wait FormMain2']
for d in sys.argv[1:]:
    for n,l in files.items(): open(d+'/'+n+'.txt','w',encoding='utf-8',newline='\n').write('\n'.join(l)+'\n')
