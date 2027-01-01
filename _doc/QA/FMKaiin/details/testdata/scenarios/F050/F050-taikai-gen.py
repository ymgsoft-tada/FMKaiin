# -*- coding: utf-8 -*-
"""F050-taikai（QA-185・QA-104）が読む、会員の架空の CSV を作る。在籍区分と退会年月日の組み合わせを変えた会員を入れる。
  python F050-taikai-gen.py <src の Test/data/mamis/d02.csv> <出力フォルダー>
  見出しと行の作り方は F007/F007-gen.py のものを使う（同じ引数で動かすので、g12-*.csv も一緒にできる）
"""
import os, runpy
g = runpy.run_path(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'F007', 'F007-gen.py'))
kr, base, k_upd, kwrite, KHN, OUT = g['kr'], g['base'], g['k_upd'], g['kwrite'], g['KHN'], g['OUT']


def member(code, kubun, taikai):
    return kr(**dict(base, 会員ｺｰﾄﾞ=code, 在籍区分=kubun, 入会年月日='2026/04/01', 退会年月日=taikai,
                     姓ｶﾅ='ﾀｲｶｲ', 名ｶﾅ='ｹﾝｻ', 姓漢字='退会', 名漢字='検査', 生年月日='1990/02/28', 性別='女'))


upd = list(k_upd)                                   # 登録済みの会員 10002（在籍）を、退会年月日の無い「退会」で更新する
upd[KHN.index('在籍区分')] = '退会'
kwrite('taikai-kaiin.csv', [
    upd,
    member('20050', '退会', ''),                    # 知らせる
    member('20051', '退会', '0'),                   # 0 は空欄と同じ扱い。知らせる
    member('20052', '退会', '2026/06/30'),          # 食い違いなし
    member('20053', '在籍', ''),                    # 食い違いなし
    member('20054', '在籍', '2026/06/30'),          # QA-104 の知らせ
    member('20055', '異動', '2026/06/30'),          # QA-104 の知らせ
    member('20056', '異動', ''),                    # 食い違いなし
    member('20057', '在籍', '2099/03/31'),          # 退会の予定。食い違いなし
])
kwrite('taikai-kaiin-bad.csv', [
    member('20058', '退会', '2026/02/30'),          # 無い日付。日付の誤りだけを知らせる
    member('20059', '休会', ''),                    # 無い在籍区分。在籍区分の誤りだけを知らせる
])
with open(os.path.join(OUT, 'taikai-kaiin-text.csv'), 'w', encoding='utf-8-sig', newline='') as f:
    f.write('会員ｺｰﾄﾞ,医療機関ｺｰﾄﾞ\r\n' + ''.join('%s,20001\r\n' % c for c in ['10002'] + list(range(20050, 20060))))
print('ok taikai')
