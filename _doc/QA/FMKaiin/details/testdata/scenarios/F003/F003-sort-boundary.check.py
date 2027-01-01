# 会員データの一覧の、見出しのクリックでの並べ替えの照らし（F003-sort-demo・F003-sort-boundary）
# 使い方: python <この名前>.check.py <作業フォルダー>
# 期待値の根拠: SDataGrid.AllowHeadingSort の説明（空は最後、同じ値はデータの並びの順、オフでデータの並び）と、コミット c009e6c（氏名はフリガナ、在籍期間は月数、コードと生年月日は値）
# 文字の列（性別・在籍区分・会員区分・所属医療機関）は、カルチャの比べ方を写せないので、降順が昇順のちょうど逆（同じ値の中はデータの並び）かだけを見る
import os, re, sys, unicodedata, datetime

work = sys.argv[1]
out = os.path.join(work, 'out')
ok = 0
ng = 0

def report(cond, msg, detail=''):
    global ok, ng
    if cond:
        ok += 1
        print('ok ' + msg)
    else:
        ng += 1
        print('NG ' + msg + (' : ' + detail if detail else ''))

def read(name):
    rows = []
    for line in open(os.path.join(out, name), encoding='utf-8-sig').read().split('\n'):
        if line == '':
            continue
        cells = line.split('\t')
        rows.append((int(cells[0]), int(cells[1]), cells[2:]))
    return rows

lines = open(os.path.join(out, 'kaiin.tsv'), encoding='utf-8-sig').read().split('\n')
head = lines[0].split('\t')
db = {}
for line in lines[1:]:
    if line.strip() == '':
        continue
    d = dict(zip(head, line.split('\t')))
    db[int(d['CD_Kaiin'])] = d

def hira(s):
    s = unicodedata.normalize('NFKC', s or '')
    return ''.join(chr(ord(c) - 0x60) if 'ァ' <= c <= 'ヶ' else c for c in s).casefold().rstrip()

def months(t):
    m = re.match(r'^(\d+)年(\d+)ヶ月$', t)
    return int(m.group(1)) * 12 + int(m.group(2)) if m else None

def date(v):
    v = (v or '').strip()
    if v == '':
        return None
    m = re.match(r'(\d{4})[/-](\d{1,2})[/-](\d{1,2})', v)
    return datetime.date(int(m.group(1)), int(m.group(2)), int(m.group(3))) if m else None

def key(col, cells):
    code = int(cells[0])
    if col == 0:
        return code
    if col == 1:
        k = hira(db[code]['Kaiin_NameKana'])
        return k if k != '' else None
    if col == 3:
        return date(db[code]['Kaiin_DateBirth'])
    if col == 6:
        return months(cells[6])
    if col == 4:
        t = cells[4].strip()
        return int(t) if t.isdigit() else (None if t == '' else t)
    t = cells[col].strip()
    return t if t != '' else None

none = read('none.tsv')
report([r[1] for r in none] == list(range(len(none))), 'オフの初めの表示は、データの並びのまま')
report([int(r[2][0]) for r in none] == sorted(int(r[2][0]) for r in none), 'データの並びはコード順')

names = ['コード', '氏名', '性別', '生年月日', '医籍登録番号', '在籍区分', '在籍期間', '会員区分', '所属医療機関']
textcols = (2, 5, 7, 8)
for col in range(9):
    asc = read('c%d-asc.tsv' % col)
    desc = read('c%d-desc.tsv' % col)
    off = read('c%d-off.tsv' % col)
    n = names[col]
    report(sorted(r[1] for r in asc) == list(range(len(none))), n + ' 昇順: 全部の行が 1 回ずつ出る')
    report([r[1] for r in off] == [r[1] for r in none], n + ' オフ: データの並びへ戻る')
    for label, rows, rev in (('昇順', asc, False), ('降順', desc, True)):
        keys = [key(col, r[2]) for r in rows]
        filled = [k for k in keys if k is not None]
        first_empty = next((i for i, k in enumerate(keys) if k is None), len(keys))
        report(all(k is None for k in keys[first_empty:]), n + ' ' + label + ': 空の値は最後', str(keys))
        # 同じ値の中は、データの並び（行の番号が増える）
        tie_ok = True
        for i in range(1, len(rows)):
            if keys[i] is not None and keys[i] == keys[i - 1] and rows[i][1] < rows[i - 1][1]:
                tie_ok = False
            if keys[i] is None and keys[i - 1] is None and rows[i][1] < rows[i - 1][1]:
                tie_ok = False
        report(tie_ok, n + ' ' + label + ': 同じ値はデータの並びの順')
        if col not in textcols:
            want = sorted(filled, reverse=rev)
            report(filled == want, n + ' ' + label + ': 値の順', 'got=%s' % [str(k) for k in filled])
    if col in textcols:
        # 値ごとのまとまりの順が、降順で逆になっている
        def groups(rows):
            g = []
            for r in rows:
                k = key(col, r[2])
                if k is None:
                    continue
                if not g or g[-1] != k:
                    g.append(k)
            return g
        ga, gd = groups(asc), groups(desc)
        report(len(ga) == len(set(ga)), n + ' 昇順: 同じ値がまとまっている', str(ga))
        report(gd == list(reversed(ga)), n + ' 降順: 昇順のまとまりの逆', 'asc=%s desc=%s' % (ga, gd))

sw = read('switch.tsv')
report([key(6, r[2]) for r in sw if key(6, r[2]) is not None] == sorted(k for k in (key(6, r[2]) for r in sw) if k is not None), '別の列を押すと、その列の昇順から始まる（在籍期間）')

print('ok %d / NG %d' % (ok, ng))
sys.exit(1 if ng else 0)
