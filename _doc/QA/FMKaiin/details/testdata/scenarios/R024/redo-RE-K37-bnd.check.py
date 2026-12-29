# -*- coding: utf-8 -*-
# redo-RE-K37-bnd の出力を照らす。引数は作業フォルダー
#   各種医会等申請書: QA の R021 の部品（r021lib・r026lib）で、テンプレートと DB から照らす
#   R027・R028: 裏の Excel で開いた表示の文字（xlsdump。QA の R027 の g11lib を通す）に「#」が無いか、6 桁の額の表示
import os, re, sys
work = sys.argv[1] if len(sys.argv) > 1 else ''
if not work or not os.path.isdir(work):
    sys.exit('作業フォルダーがありません')
QA = r'd:\client\ymg_net4.6\Ishikai\FMKaiin\_doc\QA\FMKaiin\details\testdata\scenarios'
for d in ('R021', 'R026', 'R027'):
    sys.path.insert(0, os.path.join(QA, d))
import r021lib, r026lib, g11lib
out = os.path.join(work, 'out')
c = r026lib.Checker(); c.data = r021lib.Data(work)
n = 0
for f in sorted(os.listdir(out)):
    m = re.match(r'bnd-(\d+)-(\w+)\.xlsx$', f)
    if m:
        r021lib.check(c, work, os.path.join(out, f), int(m.group(1)), m.group(2)); n += 1
c.ck('申請書のファイルの数', 8, n)
for f in ('re-yotei-2026-000102.xlsx', 're-meisai-2026-000102.xlsx'):
    sheets = g11lib.xls_load(os.path.join(out, f))
    for sh in sheets.sheets:
        cells = sh.cells
        bad = [a for a, x in cells.items() if str(x.get('t', '')).startswith('#')]
        six = sorted({(a, x.get('t')) for a, x in cells.items() if '123,456' in str(x.get('t', '')) or str(x.get('v', '')) in ('123456', '123456.0')})
        print('info', f, 'シート', sh.name, '6 桁の額のセル', six[:14])
        c.ck(f + ' 「#」で出るセル', [], sorted(bad))
sys.exit(1 if c.ng else 0)
