# G-09 の出力（各種医会等申請書「変更」。会費マスターの月額を変える前と後）で、組グループ会費の行の月額を確かめる。期待値の根拠は G-09.txt の先頭。
# 使い方: python G-09.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc  # noqa: E402

work = sys.argv[1]
ck = gcommon_abc.Checker()

lay = gcommon_abc.LAYOUTS["henko"]
row = lay["group"]

# (ファイル, 1 月の月額)
for name, cost in [("before", 4000), ("after", 4444)]:
    book = gcommon_abc.load(ck, os.path.join(work, "out", name + ".xlsx"), name)
    if book is None:
        continue
    sh = book.sheets[0]
    ck.check(name + ": 組グループ会費の行（C%d）の名称" % row, "第3グループ会", gcommon_abc.norm(sh.value("C%d" % row)))
    ck.check(name + ": 組グループ会費の行（D%d）の月額" % row, cost, gcommon_abc.num(sh.value("D%d" % row)))
    ck.check(name + ": 組グループ会費の行（E%d）の○" % row, "○", sh.value("E%d" % row))

sys.exit(ck.finish())
