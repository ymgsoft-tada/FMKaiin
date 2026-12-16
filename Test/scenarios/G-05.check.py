# G-05 の出力（各種医会等申請書。5 種類）で、日本臨床内科医会費の行に○が付かないことを確かめる。期待値の根拠は G-05.txt の先頭。
# 使い方: python G-05.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc  # noqa: E402

work = sys.argv[1]
ck = gcommon_abc.Checker()

# 会員 1 の会費 (会費コード, 会費属性, 会費種別)。70400（属性 35）は、○が付かない会費
KAIHIS = [
    (12000, 1, 1),
    (21000, 2, 1),
    (31001, 3, 1),
    (40400, 7, 2),   # 内科医会（○が付く）
    (70400, 35, 2),  # 日本臨床内科医会（○が付かない）
]

for key, lay in gcommon_abc.LAYOUTS.items():
    book = gcommon_abc.load(ck, os.path.join(work, "out", key + ".xlsx"), key)
    if book is None:
        continue
    sh = book.sheets[0]
    r62 = gcommon_abc.row62(lay)

    # 62 の行は、テンプレートに残っている（行を消していない）
    ck.check(key + ": B%d（または A%d）に「日本臨床内科医会費」の行が残っている" % (r62, r62), True,
             "日本臨床内科医会費" in str(sh.value("B%d" % r62)))
    ck.check(key + ": 日本臨床内科医会費の行（D%d）に○が付かない" % r62, True, gcommon_abc.blank(sh.value("D%d" % r62)))

    # 内科医会の行（3 番目）の○は付く
    naika = "D%d" % (lay["ikai"] + 2)
    ck.check(key + ": 内科医会の行（%s）に○が付く" % naika, "○", sh.value(naika))

    # ○が付いたセルは、期待どおりで、それ以外には付かない（70400 の分が、ほかの行に付いていない）
    expected, _ = gcommon_abc.expected_marus(lay, KAIHIS)
    ck.check(key + ": ○が付いたセル", sorted(expected, key=lambda a: int(a[1:])),
             sorted(gcommon_abc.marus_in_sheet(sh), key=lambda a: int(a[1:])))

sys.exit(ck.finish())
