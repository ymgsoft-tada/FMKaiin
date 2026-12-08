# M-09 の結果を確かめる（make_m09.py が作る。手で直さない）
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
