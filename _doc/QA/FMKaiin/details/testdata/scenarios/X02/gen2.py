import os
from gen import LOGIN,hiki,EDIT,text,xls,H
D=H+'/x02/'
def w(n,l): open(D+n+'.txt','w',encoding='utf-8',newline='\n').write('\n'.join(l)+'\n')
# HKLM を自分のファイルへ向けるのは、プレビューを開く間だけにする(ずっと向けたままだと、Jet や SkiaSharp の読み込みが失敗する)
REG=[]
ON=['reg-on ..\\hive.dat']; NO=['reg-off']
def prev(fn,mid=(),reg=False):
    return ['click btnRepHikiotoshiKakunin','wait FormOutHikiotoshiKakunin2','set iTaishoYM 2026/12/01']+(ON if reg else [])+['key F9','wait-long FormReportPreview2 900']+list(mid)+(NO if reg else [])+['click btnSave','filedialog out\\'+fn+'.pdf','wait-long FormReportPreview2 1800','close','wait FormOutHikiotoshiKakunin2','key F12','wait FormMain2']
OFF=['show-value repInfo.OffsetXMm','show-value repInfo.OffsetYMm']
def setm(h,v): return ['click btnSetting','wait FormOutBlankSetting2','show-value hScroll.Value','show-value vScroll.Value','set hScroll value:%d'%h,'set vScroll value:%d'%v,'click btnOK','wait FormReportPreview2']
def edit(i,name): return ['click btnKaiin','wait FormKaiin2','select-row grid %d'%i,'key F3','wait FormKaiin2_DlgEntry','set iMemo '+name,'set iAddr2 '+name,'key F11','wait FormKaiin2','key F12','wait FormMain2']
def save(f): return ['click btnDataSave','filedialog out\\'+f,'msgbox OK','wait FormMain2']
def restore(f): return ['click btnDataRestore','filedialog out\\'+f,'msgbox OK','sleep 4000']
FB=['set iDateYM 2027/01/01','set iDate 2027/01/27']
# 1.0.1 で使い込む: 引落作成・会員の訂正・FB・Excel の保存先・余白 70/30・データ保存
w('a1',LOGIN+edit(1,'旧の版で直した')+hiki('2027/01/01')+text('btnCreateBankFile','FormCreateBankFile2',FB,'fb101.txt')
  +xls('btnXlsFurikomi','FormOutExcelFurikomi2',[('furikomi101',FB)])+prev('m101-first')+ON+['reg-set blank_H 50','reg-set blank_V 50']+NO+prev('m101-set',setm(70,30),True)+prev('m101-reopen',(),True)+ON+['reg-show']+NO+save('v101.dbz'))
# 入れ替えた直後の 1.1.0: 開くだけ・出すだけ
w('a2',REG+LOGIN+['click navHikiotoshi']+prev('m110-first',OFF)+prev('m110-reopen',OFF,True)+text('btnCreateBankFile','FormCreateBankFile2',FB,'fb110.txt')+xls('btnXlsFurikomi','FormOutExcelFurikomi2',[('furikomi110',FB)],'.xlsx'))
# 1.1.0 で直してから、1.0.1 のバックアップを復旧する
w('a3',REG+LOGIN+edit(2,'新の版で直した')+save('v110a.dbz')+restore('v101.dbz'))
# 復旧した後の 1.1.0: 保存 → 復旧の往復
w('a4',REG+LOGIN+save('v110b.dbz')+restore('v110b.dbz'))
# 1.1.0 で余白を保存し、1.0.1 へ戻す
w('a5',REG+LOGIN+edit(3,'新の版で直した２')+['click navHikiotoshi']+prev('m110-set',setm(60,45)+OFF)+prev('m110-set2',OFF)+save('v110c.dbz'))
w('a6',REG+LOGIN+['click navHikiotoshi']+prev('m101-first2')+prev('m101-back',['click btnSetting','wait FormOutBlankSetting2','show-value hScroll.Value','show-value vScroll.Value','click btnCancel','wait FormReportPreview2'],True)+text('btnCreateBankFile','FormCreateBankFile2',FB,'fb101b.txt')+xls('btnXlsFurikomi','FormOutExcelFurikomi2',[('furikomi101b',FB)]))
w('a7',REG+LOGIN+edit(4,'旧の版で直した２')+restore('v110c.dbz'))
w('a8',REG+LOGIN+['click btnKaiin','wait FormKaiin2','key F12','wait FormMain2'])
