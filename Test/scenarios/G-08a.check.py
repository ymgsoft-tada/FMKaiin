# G-08a の出力（各種医会等申請書。開発用 DB のコピー。会員 2 人 × 書類タイプ 5 種類）を確かめる。
# 実データなので、表示するのは件数だけ（氏名・住所などは表示しない）。
# 使い方: python G-08a.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()
INDEXES = [0, 40]  # G-08a.txt と同じ

vals = g.sql_values(work)
kihon = [g.num(v) for (s, v) in vals if "h.Kaihi_KaihiType = 1" in s]
ikai = [g.num(v) for (s, v) in vals if "SELECT DISTINCT IIF" in s]
total_kaiin = g.sql_num(vals, "SELECT COUNT(*) FROM t_kaiin")
ck.info("会員の数 " + str(total_kaiin))
ck.check("SQL の件数（会員 × 書類タイプ）", len(INDEXES) * len(g.LAYOUTS), min(len(kihon), len(ikai)))

n = 0
for i in INDEXES:
    for key, lay in g.LAYOUTS.items():
        label = "会員 %d 番目 %s" % (i + 1, key)
        if n >= min(len(kihon), len(ikai)):
            ck.fail(label + ": driver.log に SQL の値がありません")
            n += 1
            continue
        exp_kihon, exp_ikai = kihon[n], ikai[n]
        n += 1
        book = g.load(ck, os.path.join(work, "out", "a%d-%s.xlsx" % (i, key)), label)
        if book is None:
            continue
        sh = book.sheets[0]
        ck.check(label + ": シートは 1 つ", 1, len(book.sheets))
        if lay["atena"]:
            ck.check(label + ": A1 の宛名が入っている", True, not g.blank(sh.value("A1")))
        maru = g.marus_in_sheet(sh)
        # 基本会費の行（kihon 行～）にある○の数と、各医会等の行にある○の数に分けて数える
        kihon_rows = range(lay["kihon"], lay["kihon"] + len(lay["codes"]))
        m_kihon = len([a for a in maru if int(a[1:]) in kihon_rows])
        m_other = len(maru) - m_kihon
        ck.check(label + ": 基本会費の○の数（SQL の集計）", exp_kihon, m_kihon)
        ck.check(label + ": 各医会等の○の数（SQL の集計）", exp_ikai, m_other)
        ck.check(label + ": 日本臨床内科医会費の行に○が付かない", True, g.blank(sh.value("D%d" % g.row62(lay))))
        # 基本会費の金額は、実データのマスターの値なので、決め打ちでは比べない（金額の計算は G-02a が見る）。印刷範囲だけ見る
        ck.check(label + ": 印刷範囲", lay["print_area"], sh.print_area)

sys.exit(ck.finish())
