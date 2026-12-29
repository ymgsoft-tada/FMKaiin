# -*- coding: utf-8 -*-
"""FH: 負荷用（qa-load）の会員に合う MAMIS の CSV を作る（F007・F008 の C4 の測り直し用）。中身はすべて架空。
  python gen-load-mamis.py <ツリーの Test/data/mamis/d02.csv> <QaJet で書き出した会員の tsv> <出力の csv>
見出しは d02.csv の 1 行目だけを使う（値は写さない）。会員ごとに 1 行。メールと自宅の電話を変える。
"""
import csv, io, sys
SRC, TSV, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
if not (SRC and TSV and OUT):
    sys.exit('引数が足りません')
with open(SRC, encoding='utf-8-sig', newline='') as f:
    HEADER = next(csv.reader(f))
rows = []
with open(TSV, encoding='utf-8-sig', newline='') as f:
    for d in csv.DictReader(f, delimiter='\t'):
        name = d['Kaiin_Name'].replace(' ', '　').split('　')
        sei, mei = name[0], '　'.join(name[1:])
        r = [''] * len(HEADER)
        kv = {'申請区分': '03', '医籍登録番号': d['Kaiin_IsekiTorokuNo'], '氏名_姓': sei, '氏名_名': mei,
              '生年月日': d['Kaiin_DateBirth'][:10], '性別': '男' if d['Kaiin_Sex'] == '1' else '女',
              '更新日時': '2026/12/01 09:00:00', '申請日時': '2026/11/20 09:00:00',
              '電子メールアドレス': 'fh.load%s@example.jp' % d['ID_Kaiin']}
        for k, v in kv.items():
            r[HEADER.index(k)] = v
        rows.append(r)
buf = io.StringIO()
w = csv.writer(buf, quoting=csv.QUOTE_ALL, lineterminator='\r\n')
w.writerow(HEADER)
w.writerows(rows)
with open(OUT, 'w', encoding='utf-8-sig', newline='') as f:
    f.write(buf.getvalue())
print(len(rows), '行')
