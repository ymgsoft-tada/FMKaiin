# G-02a の出力（各種医会等申請書。xlsx、5 種類）を確かめる。期待値の根拠は G-02a.txt の先頭。
# 使い方: python G-02a.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc  # noqa: E402

work = sys.argv[1]
ck = gcommon_abc.Checker()

# 会員 1 の会費 (会費コード, 会費属性, 会費種別)。種別 1 = 医師会会費、2 = 医会等
KAIHIS = [
    (12000, 1, 1),   # 日医A①
    (21000, 2, 1),   # 県医A①A
    (31001, 3, 1),   # 市医A
    (40400, 7, 2),   # 内科医会
    (40100, 4, 2),   # 学校医部会（sql で追加）
    (50300, 23, 2),  # 第3グループ会（sql で追加）
    (80100, 36, 2),  # 俳句会（sql で追加）
    (80300, 37, 2),  # 将棋部（sql で追加）
]

for key, lay in gcommon_abc.LAYOUTS.items():
    label = key
    book = gcommon_abc.load(ck, os.path.join(work, "out", key + ".xlsx"), label)
    if book is None:
        continue

    # シートは 1 つで、名前は会員コード
    ck.check(label + ": シートの構成", ["010001"], book.names())
    sh = book.sheets[0]

    # 宛名（A1）
    if lay["atena"]:
        ck.check(label + ": A1 の宛名", "見本　太郎　先生", sh.value("A1"))
    else:
        ck.check(label + ": A1 は題名のまま（宛名の行が無い書式）", "各種医会等（入会）申請書", sh.value("A1"))

    # 基本会費の金額・印刷範囲
    gcommon_abc.check_shinsei_basic(ck, sh, lay, label)

    # ○の付く行
    expected, gz = gcommon_abc.expected_marus(lay, KAIHIS)
    ck.check(label + ": ○が付いたセル", sorted(expected, key=lambda a: int(a[1:])),
             sorted(gcommon_abc.marus_in_sheet(sh), key=lambda a: int(a[1:])))

    # 日本臨床内科医会費（62）の行に○が付かない（G-05 の基本形。会員 1 はその会費を持たない）
    ck.check(label + ": 日本臨床内科医会費の行（D%d）は空" % gcommon_abc.row62(lay), True, gcommon_abc.blank(sh.value("D%d" % gcommon_abc.row62(lay))))

    # 組グループ会費の名称と月額（変更の 3 種類だけ）
    if lay["group"]:
        if lay["write_group"]:
            ck.check(label + ": B%d 組グループ会費の名称" % lay["group"], "第3グループ会", sh.value("B%d" % lay["group"]))
            ck.check(label + ": C%d 組グループ会費の月額（1 月）" % lay["group"], 4000, gcommon_abc.num(sh.value("C%d" % lay["group"])))
        else:
            ck.check(label + ": B%d 組グループ会費の名称は、テンプレートのまま" % lay["group"], "組グループ会費", sh.value("B%d" % lay["group"]))

sys.exit(ck.finish())
