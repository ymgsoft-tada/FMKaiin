# -*- coding: utf-8 -*-
"""
M-09 のシナリオを作る（引落データの作成 → 会員の会費調整・金額の変更 → 作り直し → FB 作成を、でたらめな順で繰り返す）。

  python Test/scenarios/make_m09.py

- 種 1～5 で、M-09a.txt～M-09e.txt と、それぞれの check.py を作る。同じ種からは、いつも同じシナリオができる。
- 操作の手順は、既存のシナリオで確かめたものを使う（作成・作り直し: E-02、金額の変更: E-14、個別再作成: E-16、会費調整: B-15、FB: E-14）。
- FB を作るたびに、結果の画面の表（合計金額）と、同じ月度の口座引落分（支払方法 1～3）の DB の合計を書き出す。
  DB の合計は、会員と支払方法ごとに足して、0 円を超えるものだけを合計する（FB は、0 円以下の会員・口座を対象外にする。E-10）。
  check.py が、result.log のこの 2 つと、FB ファイルのトレーラーの合計金額が一致するかを比べる。
- 会費調整は、同じ会員・同じ月度・同じ会費の 2 行めを登録できない（台帳 QA-015）。すでに足した会員に当たったら、一覧の次の行の会員にする。
- 架空データ（#db demo）は、退会していない会員が 7 人（一覧の行 0～6）。
"""
import os
import random

HERE = os.path.dirname(os.path.abspath(__file__))
MONTHS = ['2026/11/01', '2026/12/01', '2027/01/01']
STEPS = 14

CHECK_PY = r'''# M-09 の結果を確かめる（make_m09.py が作る。手で直さない）
# FB を作るたびに、結果の画面の「合計金額：…円」、DB の口座引落分の合計（show-sql）、FB ファイルのトレーラーの合計金額が一致すること
# 使い方: python <ID>.check.py <作業フォルダー>
import os
import re
import sys

work = sys.argv[1]
log = open(os.path.join(work, "result", "result.log"), encoding="utf-8").read().splitlines()
ng = 0
count = 0
screen = None
for line in log:
    m = re.search(r"合計金額：([0-9,]+)円", line)
    if m:
        screen = int(m.group(1).replace(",", ""))
        continue
    m = re.match(r"ok \d+ show-sql SELECT SUM\(T\) FROM .*Hiki_DateYM = #(\S+)# .*'(fb-\d+)' = '(?:fb-\d+)'.*  \[値: (\d*)\]", line)
    if m:
        count += 1
        month, name, db = m.group(1), m.group(2), int(m.group(3) or 0)
        data = open(os.path.join(work, "out", name + ".TXT"), "rb").read().replace(b"\r\n", b"")
        records = [data[i:i + 120] for i in range(0, len(data), 120)]
        trailer = [r for r in records if r[:1] == b"8"]
        file_total = int(trailer[0][7:19]) if trailer else None
        if screen == db == file_total:
            print("ok " + name + "（" + month + "）: 画面・DB・ファイルの合計が " + format(db, ",") + " 円で一致")
        else:
            ng += 1
            print("NG " + name + "（" + month + "）: 画面 " + repr(screen) + " / DB " + repr(db) + " / ファイル " + repr(file_total))
        screen = None
if count == 0:
    ng += 1
    print("NG FB の結果が 1 つも見つかりません")
sys.exit(1 if ng > 0 else 0)
'''


def generate(seed):
    rnd = random.Random(seed)
    out = []
    where = ['main']
    created = []
    chosei_done = set()
    fb_no = [0]

    def w(*lines):
        out.extend(lines)

    def to_main():
        if where[0] == 'hiki':
            w('key F12', 'wait FormMain2')
        where[0] = 'main'

    def to_hiki():
        if where[0] != 'hiki':
            to_main()
            w('click navHikiotoshi', 'click btnHikiotoshi', 'wait FormHikiotoshi2')
            where[0] = 'hiki'

    def month(m):
        w('set iDateYM ' + m, 'wait FormHikiotoshi2')

    def create(m):
        w('', '# 作成・作り直し ' + m)
        to_hiki()
        month(m)
        w('key F5')
        if m in created:
            w('msgbox Yes 既に存在します', 'msgbox Yes 元には戻せません')
        else:
            w('msgbox Yes 引落データを作成します')
            created.append(m)
        w('msgbox OK 引落データを作成しました', 'wait FormHikiotoshi2')

    def edit(m):
        r = rnd.randrange(7)
        cost = rnd.randrange(1000, 30001, 50)
        w('', '# 金額の変更 ' + m + '（一覧の行 ' + str(r) + ' の会員の 1 行目を ' + str(cost) + ' 円に）')
        to_hiki()
        month(m)
        w('select-row grid ' + str(r), 'key F8', 'wait FormHikiotoshi2_DlgEntry',
          'select-row grid 0', 'set iCost ' + str(cost), 'key F11', 'wait FormHikiotoshi2')

    def remake_one(m):
        r = rnd.randrange(7)
        w('', '# 個別再作成 ' + m + '（一覧の行 ' + str(r) + '）')
        to_hiki()
        month(m)
        w('select-row grid ' + str(r), 'key F6', 'msgbox Yes', 'msgbox OK 再作成しました', 'wait FormHikiotoshi2')

    def chosei(m):
        r = rnd.randrange(7)
        while (r, m) in chosei_done:
            r = (r + 1) % 7
        chosei_done.add((r, m))
        cost = rnd.choice([-3000, -500, 500, 1200, 5000])
        w('', '# 会費調整の追加 ' + m + '（一覧の行 ' + str(r) + ' の会員、' + str(cost) + ' 円）')
        to_main()
        w('click navKaiin', 'click btnKaiin', 'wait FormKaiin2',
          'select-row grid ' + str(r), 'key F9', 'wait FormKaiin2_DlgChosei',
          'key F2', 'set iDateYM ' + m, 'set iKaihi index:0', 'set iCost ' + str(cost), 'key F11', 'wait FormKaiin2',
          'key F12', 'wait FormMain2')

    def fb(m):
        fb_no[0] += 1
        name = 'fb-' + str(fb_no[0])
        w('', '# FB の作成 ' + m + '（' + name + '）')
        to_main()
        w('click navHikiotoshi', 'click btnCreateBankFile', 'wait FormCreateBankFile2',
          'set iDateYM ' + m, 'set iDate ' + m[:8] + '25', 'key F11',
          'filedialog out\\' + name + '.TXT', 'wait FormLogView2', 'show-table Table',
          'click btnClose', 'wait FormCreateBankFile2', 'key F12', 'wait FormMain2',
          'show-sql SELECT SUM(T) FROM (SELECT SUM(Hiki_Cost) AS T FROM t_hikiotoshi WHERE Hiki_DateYM = #' + m + '# AND Hiki_Shiharai IN (1, 2, 3) AND ' + "'" + name + "' = '" + name + "'"
          + ' GROUP BY ID_Kaiin, Hiki_Shiharai HAVING SUM(Hiki_Cost) > 0)')

    for _ in range(STEPS):
        m = rnd.choice(MONTHS)
        if m not in created:
            act = rnd.choice([create, create, chosei])
        else:
            act = rnd.choice([create, edit, edit, remake_one, chosei, fb, fb])
        act(m)

    w('', '# 最後に、作った月度すべてで FB を作る')
    for m in created:
        fb(m)
    w('', 'check-db data\\monkey\\db-check.sql')

    head = [
        '# M-09 引落データの作成 → 会費調整・金額の変更 → 作り直し → FB 作成を、でたらめな順で繰り返す（種 ' + str(seed) + '、' + str(STEPS) + ' 手）',
        '#',
        '# make_m09.py が作る（手で直さない）。毎回の FB で、画面・DB・ファイルの合計の一致を check.py が確かめる',
        '#db demo',
        '#timeout 1500',
        'login 1 mihon',
        'wait FormMain2',
        'check-db data\\monkey\\db-check.sql',
    ]
    return '\n'.join(head + out) + '\n'


for i, suffix in enumerate('abcde'):
    seed = i + 1
    name = 'M-09' + suffix
    with open(os.path.join(HERE, name + '.txt'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(generate(seed))
    with open(os.path.join(HERE, name + '.check.py'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(CHECK_PY)
    print(name)
