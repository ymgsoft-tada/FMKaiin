# -*- coding: utf-8 -*-
# F050-taikai の照らし: 在籍区分と退会年月日の食い違いの知らせが、食い違いのある会員にだけ、1 人に 1 つずつ、警告で出ていること（突合と移行）
import os, re, sys
sys.stdout.reconfigure(encoding='utf-8')
names = {f: os.path.join(d, f) for d, _, fs in os.walk(sys.argv[1]) for f in fs}
EXPECT = {'空欄のまま登録します': ['10002', '20050', '20051'],          # QA-185
          'のまま登録します。「退会」にしてください': ['20054', '20055']}  # QA-104
ng = 0
for name in ('check.tsv', 'exec.tsv'):
    with open(names[name], encoding='utf-8-sig', newline='') as f:
        lines = f.read().splitlines()
    for text, want in EXPECT.items():
        rows = [l for l in lines if text in l]
        got = sorted(re.search(r'（(\d+)）', l).group(1) for l in rows)
        ok = got == want and all(l.split('\t')[1] == '2' for l in rows)     # 2 は LogTable.eStatus.Warning
        print(('ok ' if ok else 'NG ') + '%s 「%s」の会員 期待 %s / 実際 %s' % (name, text, want, got))
        ng += not ok
sys.exit(1 if ng else 0)
