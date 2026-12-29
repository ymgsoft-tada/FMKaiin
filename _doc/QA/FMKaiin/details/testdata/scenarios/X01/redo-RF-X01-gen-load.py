# K-42（X01 の残り）: 負荷用のデータで、会員側の帳票（load-krep）と会費申請などの Excel（load-xls）のシナリオを、両方の版の分つくる。
# X01 の gen.py の部品をそのまま使う（gen.py は読むだけ）。使い方: python gen-load.py <X01 のシナリオのフォルダー>
import os
import sys

sys.path.insert(0, sys.argv[1])
import gen  # noqa: E402

H = os.path.dirname(os.path.abspath(__file__))
S = {
    'load-krep': ('qa-load', 5400, gen.LOGIN + gen.kaiinrep('2026/11/01', '2026/04/01') + gen.label()),
    'load-xls': ('qa-load', 5400, gen.LOGIN + gen.otherxls('2026/04/01', (0, 300, 600))),
}
for v in ('v101', 'v110'):
    os.makedirs(os.path.join(H, v), exist_ok=True)
    for k, (db, to, lines) in S.items():
        o = []
        for x in lines:
            if v == 'v110' and x.endswith(('.xls', '.xls exists')):
                x = x.replace('.xls', '.xlsx')
            o.append(x)
            if v == 'v110' and x == 'show-value repInfo.MaxPage':
                o += ['show-value repInfo.OffsetXMm', 'show-value repInfo.OffsetYMm']
        with open(os.path.join(H, v, 'redo-RF-X01-%s.txt' % k), 'w', encoding='utf-8', newline='\n') as f:
            f.write('#db %s\n#timeout %d\n' % (db, to) + '\n'.join(o) + '\n')
