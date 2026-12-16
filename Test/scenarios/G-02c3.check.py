# G-02c3 の出力（会員 2 の会費 25 件。予定通知書と徴収明細書）で、明細の行の追加を確かめる。期待値の根拠は G-02c3.txt の先頭。
# 使い方: python G-02c3.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gcommon_abc as g  # noqa: E402

work = sys.argv[1]
ck = g.Checker()

# (会費名は Data.mdb の Kaihi_Name。月額)
KAIHIS = [
    ("日医A①", 10500), ("県医A①A", 8650), ("市医B", 4500),
    ("学校医部会", 400), ("産業医部会", 1000), ("女性医部会", 500), ("内科医会", 2000), ("内科医会（勤務医）", 800),
    ("小児科医会", 1000), ("小児科医会（公的医療機関医師）", 500), ("臨床外科医会", 1000), ("脳神経外科医会", 1000),
    ("整形外科医会", 1000), ("産婦人科医会", 1000), ("皮膚科医会", 500), ("眼科医会", 500), ("耳鼻科医会", 1000),
    ("泌尿器科医会", 1000), ("消化器病医会", 1000), ("健康スポーツ医部会", 500), ("呼吸器・循環器研究会", 300),
    ("第1グループ会（旧）", 2000), ("第1グループ会", 2000), ("第2グループ会", 1000), ("第2グループ会（院長）", 3000),
]
assert len(KAIHIS) == 25
MONTHLY = sum(c for _, c in KAIHIS)
assert MONTHLY == 46650


def row_text(sh, r):
    return g.norm(sh.value("A%d" % r))


# ---- 予定通知書 ----
label = "予定通知書"
book = g.load(ck, os.path.join(work, "out", "yotei-m2.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010002"], book.names())
    sh = book.sheets[0]
    lay = g.YOTEI
    rows = g.read_details(sh, lay, 25)
    expected = {n: ([c] * 12, c * 12, 1) for n, c in KAIHIS}
    g.check_nenkan_rows(ck, label, rows, expected)
    ck.check(label + ": 明細の最終行は 36 行目", 36, max(r[0] for r in rows))
    g.check_nenkan_total_row(ck, label, sh, lay, 25, [MONTHLY] * 12, MONTHLY * 12)
    ck.check(label + ": 合計行は 37 行目", "【合計】", sh.value("A37"))
    ck.check(label + ": M41 が年間徴収予定金額", MONTHLY * 12, g.num(sh.value("M41")))
    ck.check(label + ": M40 の見出し（テンプレートの M38 が 2 行下へずれた）", "年間徴収予定金額", sh.value("M40"))
    ck.check(label + ": 扱銀行の行は A39", True, row_text(sh, 39).startswith("扱銀行 1."))
    ck.check(label + ": A38 は空（明細・合計との間）", True, g.blank(sh.value("A38")))
    ck.check(label + ": A43 に案内文（テンプレートの A41 が 2 行下へずれた）", True, "上記金額を毎月27日" in str(sh.value("A43")))

# ---- 徴収明細書 ----
label = "徴収明細書"
book = g.load(ck, os.path.join(work, "out", "meisai-m2.xlsx"), label)
if book is not None:
    ck.check(label + ": シートの構成", ["010002_1"], book.names())
    sh = book.sheets[0]
    lay = g.MEISAI
    rows = g.read_details(sh, lay, 25)
    expected = {n: ([0] * 11 + [c], c, False) for n, c in KAIHIS}
    g.check_nenkan_rows(ck, label, rows, expected)
    ck.check(label + ": 明細の最終行は 40 行目", 40, max(r[0] for r in rows))
    g.check_nenkan_total_row(ck, label, sh, lay, 25, [0] * 11 + [MONTHLY], MONTHLY)
    ck.check(label + ": 合計行は 41 行目", "【合計】", sh.value("A41"))
    ck.check(label + ": L45 が年間金額", MONTHLY, g.num(sh.value("L45")))
    ck.check(label + ": L44 の見出し（テンプレートの L42 が 2 行下へずれた）", "年間徴収金額", sh.value("L44"))

sys.exit(ck.finish())
