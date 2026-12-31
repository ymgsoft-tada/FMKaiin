# -*- coding: utf-8 -*-
"""F050-nagai（QA-184）が読む、医療機関と会員の架空の CSV を作る。DB の列の長さ（255 字）を超える値と、ちょうどの値を入れる。
  python F050-nagai-gen.py <src の Test/data/mamis/d02.csv> <出力フォルダー>
  見出しと行の作り方は F007/F007-gen.py のものを使う（同じ引数で動かすので、g12-*.csv も一緒にできる）。会費の xlsx は redo-RE-mk-kaihi-xlsx.py で作る
"""
import csv, os, runpy
g = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'F007', 'F007-gen.py'))
KH, kr, base, kwrite, write, OUT = g['KH'], g['kr'], g['base'], g['kwrite'], g['write'], g['OUT']
ON = '13 チェックオン'
IDO = ['施設異動', '会員区分変更', '施設所在地変更', '現住所変更', 'その他']     # どれも同じ見出しが 3 つ続く（チェック・選択・記述）


def s(n, c='長'):
    """n 字の文字列。最後の 1 字は「終」（後ろが切れたら無くなる）"""
    return c * (n - 1) + '終'


# ---------- 医療機関 ----------
IH = g['IH'] + ['施設漢字通称', '施設通称ｶﾅ', '併設施設名', '取り込まない列']


def iwrite(name, rows):
    write(name, [r + [''] * (len(IH) - len(r)) for r in rows], enc='utf-8-sig', header=IH, quote=csv.QUOTE_MINIMAL)


ok = ['20001', '見本の医院', 'ﾐﾎﾝ', '251-0000', '藤沢市見本町20-99', '', '0466009999', '', '会員', '', '1', '']


# 長い値は、いくつかの行に分ける。1 行の全部の列を 255 字にすると、Jet の 1 レコードの大きさの上限（約 4KB）を超えて、切れずに更新が失敗する
def kikan(code1, code2, n, tel):
    return [[code1, s(n), s(n), s(n), s(n), s(n), '', '', '会員', '', '', '', '通称', 'ﾂｳｼｮｳ'],
            [code2, '名称', 'ｶﾅ', '', '', '', tel, s(n), '会員', '', '', '', s(n), s(n), s(n)]]


# TEL は数字だけなので、登録のときに先頭の 0 が付いて 256 字・255 字になる
iwrite('nagai-kikan-long.csv', [ok] + kikan('20020', '20024', 256, '4' * 255) + [
    ['20021', '名\n' + s(298), 'ｶﾅ', '', '', '', '', '', '会員', '', '', ''],      # 通称は空なので名称を写す（長さの誤りは名称の 1 つだけ）。長い値の中に改行がある
])
iwrite('nagai-kikan-max.csv', [ok] + kikan('20022', '20025', 255, '4' * 254) + [
    ['20023', s(255), s(255), '', '\U00020BB7' * 127 + '終', '', '', '', '会員', '', '', '', '', '', '', s(300)],     # 通称は、名称を写す。取り込まない列は長くてもよい
])


# ---------- 会員 ----------
def member(code, **kv):
    d = dict(base, 会員ｺｰﾄﾞ=code, 入会年月日='2026/04/01', 姓ｶﾅ='ﾅｶﾞｲ', 名ｶﾅ='ｱﾀｲ', 姓漢字='長井', 名漢字='値', 生年月日='1990/02/28', 性別='女')
    d.update(kv)
    return kr(**d)


def full(code, n, tel):
    """文字列で登録する列が、どれも登録のときに n 字になる会員。氏名は「姓＋空白＋名」、異動は「選択／記述」で n 字"""
    r = member(code, 異動年月日='2026/05/01', 姓漢字='姓' * 127, 名漢字=s(n - 128, '名'), 姓ｶﾅ='ｾ' * 127, 名ｶﾅ=s(n - 128, 'ﾒ'),
               旧姓漢字='旧' * 127, 旧名漢字=s(n - 128, '名'), 旧姓ｶﾅ='ｷ' * 127, 旧名ｶﾅ=s(n - 128, 'ﾒ'),
               本人郵便=s(n), 本人住所１=s(n), 本人住所２=s(n), 本人ﾒｱﾄﾞ=s(n), 本人電話番号=tel, 本人FAX=s(n), 出身校=s(n), その他理由=s(n),
               **{'銀行ｺｰﾄﾞ１': '138', '支店ｺｰﾄﾞ１': '611', '銀行ｺｰﾄﾞ２': '138', '支店ｺｰﾄﾞ２': '611'})
    i = KH.index('口座区分')
    r[i:i + 3] = ['1', s(n), s(n)]
    i = KH.index('口座区分', i + 1)
    r[i:i + 3] = ['1', s(n), s(n)]
    for h in IDO:
        i = KH.index(h)
        r[i:i + 3] = [ON, '選択', s(n - 3)]
    return r


GROUPS = [['姓漢字', '名漢字', '姓ｶﾅ', '名ｶﾅ', '旧姓漢字', '旧名漢字', '旧姓ｶﾅ', '旧名ｶﾅ', '本人郵便'],
          ['本人住所１', '本人住所２', '本人ﾒｱﾄﾞ', '本人電話番号', '本人FAX'],
          ['出身校', 'その他理由', '銀行ｺｰﾄﾞ１', '支店ｺｰﾄﾞ１', '銀行ｺｰﾄﾞ２', '支店ｺｰﾄﾞ２', '口座区分', '口座番号', '口座名義'],
          IDO]


def split(codes, n, tel):
    """full の会員の列を、GROUPS ごとに別の会員へ分ける（同じ見出しの列は全部写す）"""
    r = full('', n, tel)
    out = []
    for code, heads in zip(codes, GROUPS):
        m = member(code, 異動年月日='2026/05/01')
        for i, h in enumerate(KH):
            if h in heads:
                m[i] = r[i]
        out.append(m)
    return out


# 登録に使わない列だけが長い会員: チェックの無い異動、銀行コードの無い口座番号、医師会マスターに無い移動先と前県医名、施設の名称
unused = member('20033', 異動年月日='2026/05/01', 移動先=s(300), 前県医名=s(300), 施設正式名=s(300), 併設施設名=s(300))
unused[KH.index('口座番号')] = s(300)
for h in IDO:
    i = KH.index(h)
    unused[i + 1:i + 3] = [s(300), s(300)]

kimei = member('20034', 異動年月日='2026/05/01', 氏名変更=ON)      # 記述は 251 字だが、「氏名変更／」が付いて 256 字になる
kimei[KH.index('その他') + 2] = s(251)

kwrite('nagai-kaiin-long.csv', split(['20030', '20035', '20036', '20037'], 256, '4' * 255) + [member('20031', 本人電話番号='090' + '1' * 253), kimei])     # 20031 の番号は、携帯電話番号に入る
kwrite('nagai-kaiin-max.csv', split(['20032', '20038', '20039', '20040'], 255, '4' * 254) + [unused])
with open(os.path.join(OUT, 'nagai-kaiin-text.csv'), 'w', encoding='utf-8-sig', newline='') as f:
    f.write('会員ｺｰﾄﾞ,医療機関ｺｰﾄﾞ\r\n' + ''.join('%s,20001\r\n' % c for c in range(20030, 20041)))
print('ok nagai')
