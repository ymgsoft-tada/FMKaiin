# F003-sort-ops の照らし: 検索・絞り込みの後も氏名（フリガナ）の昇順のまま。CSV は一覧の DBView の並び（コード順）で、一覧の全員
# 使い方: python F003-sort-ops.check.py <作業フォルダー>
import csv, os, sys, unicodedata

work = sys.argv[1]
out = os.path.join(work, 'out')
ok = ng = 0

def report(cond, msg, detail=''):
    global ok, ng
    if cond:
        ok += 1; print('ok ' + msg)
    else:
        ng += 1; print('NG ' + msg + (' : ' + detail if detail else ''))

def read(name):
    rows = []
    for line in open(os.path.join(out, name), encoding='utf-8-sig').read().split('\n'):
        if line:
            c = line.split('\t'); rows.append((int(c[0]), int(c[1]), c[2:]))
    return rows

lines = open(os.path.join(out, 'kaiin.tsv'), encoding='utf-8-sig').read().split('\n')
head = lines[0].split('\t')
db = {}
for line in lines[1:]:
    if line.strip():
        d = dict(zip(head, line.split('\t'))); db[int(d['CD_Kaiin'])] = d

def hira(s):
    s = unicodedata.normalize('NFKC', s or '')
    return ''.join(chr(ord(c) - 0x60) if 'ァ' <= c <= 'ヶ' else c for c in s).casefold().rstrip()

for name, count, taikai in (('search.tsv', 2, True), ('zaiseki.tsv', None, False), ('all.tsv', None, True)):
    rows = read(name)
    keys = [hira(db[int(r[2][0])]['Kaiin_NameKana']) for r in rows]
    report(keys == sorted(keys), name + ': フリガナの昇順', str([r[2][1] for r in rows]))
    if count is not None:
        report(len(rows) == count, name + ': 行数', str(len(rows)))
    if not taikai:
        report(all(r[2][5] != '退会' for r in rows), name + ': 退会の会員が出ない')
        report(len(rows) == sum(1 for d in db.values() if d['Kaiin_TypeZaiseki'] != '3'), name + ': 退会以外の全員', str(len(rows)))
    else:
        if count is None:
            report(len(rows) == len(db), name + ': 全員', str(len(rows)))

# CSV の会員の順は、一覧の DBView の並び（dv.tsv）と同じ
dv = open(os.path.join(out, 'dv.tsv'), encoding='utf-8-sig').read().split('\n')
dvhead = dv[0].split('\t')
dvcodes = [dict(zip(dvhead, l.split('\t')))['CD_Kaiin'] for l in dv[1:] if l.strip()]
with open(os.path.join(out, 'kaiin.csv'), encoding='utf-8-sig', newline='') as f:
    rows = list(csv.reader(f))
hdr = rows[0]
ci = hdr.index('会員CD')
seen = []
for r in rows[1:]:
    if len(r) > ci and r[ci].strip() and (not seen or seen[-1] != r[ci]):
        seen.append(r[ci])
codes = [str(int(c)) for c in seen]
report(codes == [str(int(c)) for c in dvcodes], 'CSV の会員の順は DBView の並び', 'csv=%s dv=%s' % (codes[:8], dvcodes[:8]))
report(codes == sorted(codes, key=int), 'CSV はコード順')

print('ok %d / NG %d' % (ok, ng))
sys.exit(1 if ng else 0)
