# G3-gen-load.py  G3-F007-load が読む g3-load700.csv を作る（値は架空）
# 使い方: python -B G3-gen-load.py <見出しを借りる MAMIS の CSV> <会員の TSV> <出す CSV>
#   見出しを借りる CSV は、F007/F007-gen.py で作る g12-main.csv など（1 行めの見出しだけを使う）
#   会員の TSV は、qa-load の DB を次の SELECT で書き出したもの（1 行めは列の名前。タブ区切り。UTF-8）
#     SELECT ID_Kaiin, Kaiin_IsekiTorokuNo, Kaiin_Name, Kaiin_Sex, Kaiin_DateBirth, Kaiin_TypeZaiseki, Kaiin_Mail1 FROM t_kaiin
#   出す CSV は <データのフォルダー>\g3-load700.csv（シナリオの書き方は product-model.md の「残すシナリオと失敗の控え」）
# qa-load の在籍・異動の会員 700 人の、メールアドレスだけを変える MAMIS の CSV を作る（値は架空）
import csv, sys
src, kaiin, out = sys.argv[1], sys.argv[2], sys.argv[3]
with open(src, encoding='utf-8-sig', newline='') as f:
    H = next(csv.reader(f))
rows = []
for l in open(kaiin, encoding='utf-8').read().split('\n')[1:]:
    if not l: continue
    v = l.split('\t')
    if v[5] not in ('1', '2'): continue
    r = [''] * len(H)
    sei, _, mei = v[2].partition('\u3000')
    d = {'申請区分': '03', '医籍登録番号': v[1], '氏名_姓': sei, '氏名_名': mei, '生年月日': v[4][:10],
         '性別': v[3], '更新日時': '2026/12/01 09:00:00', '申請日時': '2026/11/20 09:00:00',
         '電子メールアドレス': 'g3load%s@example.jp' % v[0]}
    for k, x in d.items():
        if k in H: r[H.index(k)] = x
        else: print('列が無い', k)
    rows.append(r)
with open(out, 'w', encoding='utf-8-sig', newline='') as f:
    w = csv.writer(f, quoting=csv.QUOTE_ALL); w.writerow(H); w.writerows(rows)
print(len(rows))
