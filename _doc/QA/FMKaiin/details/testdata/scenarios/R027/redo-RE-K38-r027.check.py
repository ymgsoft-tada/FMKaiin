# -*- coding: utf-8 -*-
# redo-RE-K38-r027: 予定通知書・徴収明細書の表示の文字（裏の Excel で開く。QA の R027 の g11lib → xlsdump）に「#」が無いか。005001 の扱銀行の欄。引数は作業フォルダー
import os, sys
w = sys.argv[1] if len(sys.argv) > 1 else ''
if not w or not os.path.isdir(w):
    sys.exit('作業フォルダーがありません')
sys.path.insert(0, r'd:\client\ymg_net4.6\Ishikai\FMKaiin\_doc\QA\FMKaiin\details\testdata\scenarios\R027')
import g11lib
ng = 0
for t in ('Yotei', 'Jisseki'):
    for c in ('2005', '5001', '102'):
        f = os.path.join(w, 'out', 're-%s-%s.xlsx' % (t, c))
        b = g11lib.xls_load(f)
        for sh in b.sheets:
            bad = sorted(a for a, x in sh.cells.items() if str(x.get('t', '')).startswith('#'))
            if bad:
                print('NG', t, c, sh.name, '「#」で出るセル 期待 [] / 実際', bad[:30])
            else:
                print('ok', t, c, sh.name, '「#」で出るセルは無い')
            ng += 1 if bad else 0
            if c == '5001':
                rows = sorted({int(''.join(ch for ch in a if ch.isdigit())) for a, x in sh.cells.items() if '内科医会' in str(x.get('t', ''))})
                for r in rows:
                    print('info', t, c, sh.name, '内科医会の行', r, 'O 列', sh.cells.get('O%d' % r, {}).get('t'))
                gen = [a for a, x in sh.cells.items() if '現金' in str(x.get('t', ''))]
                print('info', t, c, sh.name, '「現金」の字のあるセル', sorted(gen))
sys.exit(1 if ng else 0)
