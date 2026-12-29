# -*- coding: utf-8 -*-
# 会員データの CSV（R034。AppKaiinCsvFile）の、会員の表から直接とらない列を、DB の表（シナリオの dump-sql）から別に組み立てて照らす（K-39）
#   名称はマスターから引き、つなぐ列は「、」で、コードの順につなぐ。区分の名称は XApp_enumKbn の辞書、指定医は AppConst.eShiteii のビットと AppKaiinCsvFile の名前の並び
#   支店名は、マスターの支店名に「支店」を付けた表示名（BankCodeManager.GetShitenDispName の説明の決まり。本店・営業部・出張所・本所・支所・本部で終わる名前には付けない）
import csv, io, os, re, sys

SEX = {1: '男性', 2: '女性'}
ZAI = {1: '在籍', 2: '異動', 3: '退会'}
KAIIN = {1: '病院長', 2: '診療所長', 3: '勤務医', 4: '自宅会員', 5: '藤沢市勤務会員', 6: '研修医', 9: 'その他'}
TAIKAI = {1: '廃業・退職', 2: '死亡', 3: '医師会の異動', 4: 'その他'}
GENMEN = {1: '高齢', 2: '疾病その他', 3: '出産育児', 4: '卒後5年', 5: '40歳以下', 6: '30歳以下', 7: '研修医'}
KOZA = {1: '普通', 2: '当座'}
SHIHARAI = {1: '口座①', 2: '口座②', 3: '口座③', 9: '現金'}
SHITEII = [(1 << 1, '保険医'), (1 << 2, '母体保護法'), (1 << 3, '精神保護'), (1 << 4, '生活保護'), (1 << 5, '労災'), (1 << 6, '結核'),
           (1 << 7, '身体障碍者'), (1 << 8, '原爆一般'), (1 << 9, '難病'), (1 << 10, 'その他')]

def tsv(p):
    t = io.open(p, encoding='utf-8-sig', newline='').read()
    lines = re.split(r'(?<!\r)\n', t)
    if lines and lines[-1] == '':
        lines.pop()
    h = lines[0].split('\t')
    return [dict(zip(h, l.split('\t'))) for l in lines[1:]]

def i(v):
    try:
        return int(float(v))
    except (ValueError, TypeError):
        return 0

def tx(v):
    return (v or '').replace('\r', '').replace('\n', '').strip()

def b(v, t, f):
    if v in (None, ''):
        return ''
    return t if v in ('True', 'true', '-1', '1') else f

def run(work):
    if not work or not os.path.isdir(work):
        print('作業フォルダーがありません'); return 2
    o = os.path.join(work, 'out')
    K = tsv(os.path.join(o, 'k.tsv'))
    by = lambda name, key: {i(r[key]): r for r in tsv(os.path.join(o, name))}
    irk = by('irk.tsv', 'ID_Iryokikan'); srk = by('srk.tsv', 'ID_Shinryoka'); isk = by('isk.tsv', 'ID_Ishikai')
    kst = by('kst.tsv', 'ID_Kaisetsushutai'); kmc = by('kmc.tsv', 'ID_KumiCode'); sgy = by('sgy.tsv', 'ID_ShisetsuGyomu')
    bank = {}; shiten = {}
    for r in tsv(os.path.join(o, 'bank.tsv')):
        bank.setdefault(i(r['BCD_Code']), tx(r['BCD_FullName']))
        shiten[(i(r['BCD_Code']), i(r['BCD_CodeShiten']))] = tx(r['BCD_NameShiten'])
    def items(name, code, nm, sub=None):
        d = {}
        for r in tsv(os.path.join(o, name)):
            d.setdefault(i(r['ID_Kaiin']), []).append(r)
        out = {}
        for k, L in d.items():
            L.sort(key=lambda r: i(r[code]))
            names = []
            for r in L:
                n = tx(r[nm])
                if n == '':
                    continue
                if sub and SHIHARAI.get(i(r[sub]), ''):
                    n += '(%s)' % SHIHARAI[i(r[sub])]
                names.append(n)
            out[k] = '、'.join(names)
        return out
    tanto = items('tanto.tsv', 'SRK_Code', 'SRK_Name'); gakkai = items('gakkai.tsv', 'GKAI_Code', 'GKAI_Name'); kaihi = items('kaihi.tsv', 'CD_Kaihi', 'Kaihi_Name', 'KaihiShiharai')
    raw = open(os.path.join(o, 'kaiin-all.csv'), 'rb').read()
    for enc in ('utf-8-sig', 'cp932'):
        try:
            txt = raw.decode(enc); break
        except UnicodeDecodeError:
            continue
    rows = list(csv.reader(io.StringIO(txt, newline='')))
    head = rows[0]; data = [dict(zip(head, r)) for r in rows[1:] if r]
    print('info CSV の文字コード', enc, '行', len(data), '列', len(head))
    byk = {i(r['CD_Kaiin']): r for r in K}
    ng = 0; n = 0; checked = set()
    for row in data:
        k = byk.get(i(row['会員CD']))
        if k is None:
            print('NG DB に無い会員', row['会員CD']); ng += 1; continue
        kid = i(k['ID_Kaiin']); ir = irk.get(i(k['ID_Iryokikan']))
        g = lambda r, f: tx(r[f]) if r else ''
        heis = []
        if ir and b(ir['IRK_Kaigo'], '1', '') == '1': heis.append('介護施設')
        if ir and b(ir['IRK_Etc'], '1', '') == '1': heis.append('その他')
        exp = {
            '所属医療機関': g(ir, 'IRK_Name'), '診療科目': g(srk.get(i(k['ID_Shinryoka_Main'])), 'SRK_Name'),
            '性別名': SEX.get(i(k['Kaiin_Sex']), ''), '在籍区分名': ZAI.get(i(k['Kaiin_TypeZaiseki']), ''), '会員区分': KAIIN.get(i(k['Kaiin_TypeKaiin']), ''),
            '退会事由': TAIKAI.get(i(k['Kaiin_TypeTaikaiJiyu']), ''),
            '異動前医師会': g(isk.get(i(k['ID_Ishikai_Idomae'])), 'ISK_Name'), '異動先医師会': g(isk.get(i(k['ID_Ishikai_Idosaki'])), 'ISK_Name'),
            '会費減免事由': GENMEN.get(i(k['Kaiin_TypeGenmen']), ''),
            '医療機関コード': g(ir, 'IRK_Code'), '医療機関郵便番号': g(ir, 'IRK_Post'), '医療機関住所1': g(ir, 'IRK_Addr1'), '医療機関住所2': g(ir, 'IRK_Addr2'),
            '医療機関電話番号': g(ir, 'IRK_Tel1'), '医療機関FAX': g(ir, 'IRK_Fax1'), '医療機関通称': g(ir, 'IRK_Tsusho'), '医療機関通称カナ': g(ir, 'IRK_TsushoKana'),
            '開設主体': g(kst.get(i(ir['IRK_KaisetsuShutai'])), 'KST_Name') if ir else '',
            '病床有無': b(ir['IRK_ByoshoUmu'], '有', '無') if ir else '',
            '許可病床数': (str(i(ir['IRK_Kyoka'])) if i(ir['IRK_Kyoka']) else '') if ir else '',
            '併設の施設': '、'.join(heis), '併設の施設その他': g(ir, 'IRK_Memo'),
            '組': g(kmc.get(i(ir['IRK_KumiCode'])), 'KMC_Name') if ir else '',
            '施設業務': g(sgy.get(i(k['ID_ShisetsuGyomu'])), 'SGY_Name'),
            '担当診療科': tanto.get(kid, ''), '所属学会': gakkai.get(kid, ''),
            '指定医': '、'.join(nm for bit, nm in SHITEII if i(k['Kaiin_Shiteii']) & bit),
            '会費': kaihi.get(kid, ''),
            '文書送付先': b(k['Kaiin_BunshoSofusaki'], '施設', '自宅'), 'FAX送付先': b(k['Kaiin_FaxSofusaki'], '施設', '自宅'),
            '月別会費内訳': b(k['Kaiin_KaihiUchiwake'], '不要', '必要'), '自宅住所掲載': b(k['Kaiin_JushoKeisai'], '可', '不可'),
        }
        for no, pre in ((1, ''), (2, '口座2'), (3, '口座3')):
            bc = i(k['Kaiin_BankCode%d' % no])
            exp[pre + '銀行名'] = bank.get(bc, '') if bc else ''
            exp[(pre + '口座区分名') if pre else '口座区分名'] = KOZA.get(i(k['Kaiin_BankKozaType%d' % no]), '')
        for col, want in exp.items():
            checked.add(col)
            got = row.get(col)
            if got != want:
                ng += 1
                print('NG', row['会員CD'], col, '期待', repr(want)[:120], '実際', repr(got)[:120])
        for no, pre in ((1, ''), (2, '口座2'), (3, '口座3')):
            col = pre + '支店名'; checked.add(col)
            bc = i(k['Kaiin_BankCode%d' % no]); full = shiten.get((bc, i(k['Kaiin_BankShitenCode%d' % no])), '') if bc else ''
            want = '' if full == '' else (full if full.endswith(('本店', '営業部', '出張所', '本所', '支所', '本部')) else full + '支店')
            got = row.get(col)
            if got != want:
                ng += 1
                print('NG', row['会員CD'], col, '期待', repr(want), '実際', repr(got))
        n += 1
    print('info 照らした列', len(checked), sorted(checked))
    print('ok 照らした会員', n, '件、NG', ng)
    return 1 if ng else 0
