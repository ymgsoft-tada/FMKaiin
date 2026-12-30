# redo-RF-X03-m03 の、足した出力を確かめる。使い方: python redo-RF-X03-m03.check.py <作業フォルダー>
#   毎月の R011・R012・R013・R017 に、その月の引落の総額（引落データの画面の表 grid-YYYYMM.tsv の合計）が出ているか
#   R015 は、出たかとページ数だけ。R010・R027 は出たかだけ
#   R028（徴収明細書）の 1 人目（会員 10001）の 2026 年分（1〜12 月の t_hikiotoshi）の合計が、その会員のシートの明細の欄の合計と合うか
import csv
import glob
import os
import sys

import re
import zipfile
import pymupdf as fitz

work = sys.argv[1]
out = os.path.join(work, "out")
bad = 0


def say(name, want, got):
    """確かめの名前には、流すたびに変わる値を入れない。違えば「NG <名前> 期待 … / 実際 …」"""
    global bad
    if want == got:
        print("ok %s 期待 %s / 実際 %s" % (name, want, got))
    else:
        print("NG %s 期待 %s / 実際 %s" % (name, want, got))
        bad += 1


def rows(p):
    with open(p, encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f, delimiter="\t"))


for g in sorted(glob.glob(os.path.join(out, "grid-2027*.tsv"))):
    t = os.path.basename(g)[5:11]
    total = sum(int(float(r["F_Hiki_CostTotal"])) for r in rows(g) if r.get("F_Hiki_CostTotal"))
    s = "{:,}".format(total)
    for rep in ("r011", "r012", "r013", "r017"):
        p = os.path.join(out, "%s-%s.pdf" % (rep, t))
        name = "%s %s: 帳票に、その月の引落の総額が出る" % (rep, t)
        if not os.path.exists(p):
            say(name, s, "(PDF が無い)")
            continue
        d = fitz.open(p)
        text = "".join(pg.get_text() for pg in d)
        print("-- %s %s: %d ページ" % (rep, t, d.page_count))
        say(name, s, s if s in text else "(総額が無い)")
    p = os.path.join(out, "r015-%s.pdf" % t)
    print("-- r015 %s: %s" % (t, ("%d ページ" % fitz.open(p).page_count) if os.path.exists(p) else "出ていない（未入金が無い）"))
for n in ("r010-2027.pdf", "nen-Yotei-2027.xlsx", "nen-Jisseki-2027.xlsx"):
    say(n + " がある", True, os.path.exists(os.path.join(out, n)))
hk = rows(os.path.join(out, "final", "t_hikiotoshi.tsv"))
kaiin = rows(os.path.join(out, "final", "t_kaiin.tsv"))
idk = [r["ID_Kaiin"] for r in kaiin if r["CD_Kaiin"] == "10001"][0]


def ym(v):
    return v[:7].replace("-", "/")


# 年間徴収明細書は「明細書作成対象期間 YYYY年分」の 1〜12 月（シナリオの iYear 2026/04/01 で 2026 年分）。明細の欄（B16:M38）の数を足し、DB の同じ年の合計と比べる
fy = [r for r in hk if r["ID_Kaiin"] == idk and "2026/01" <= ym(r["Hiki_DateYM"]) <= "2026/12"]
want = sum(int(float(r["Hiki_Cost"])) for r in fy)
got = 0
# 1 人の明細は支払い方法ごとにシートが分かれる（010001_1 が口座、010001_2 がそれ以外）。名前が会員番号で始まるシートをすべて足す
with zipfile.ZipFile(os.path.join(out, "nen-Jisseki-2027.xlsx")) as z:
  names = re.findall(r'<sheet [^>]*name="([^"]*)"', z.read("xl/workbook.xml").decode("utf-8"))
  for i, name in enumerate(names):
    if not name.startswith("010001_"):
        continue
    x = z.read("xl/worksheets/sheet%d.xml" % (i + 1)).decode("utf-8")
    for col, row, attrs, body in re.findall(r'<c r="([A-Z]+)(\d+)"([^>]*)>(.*?)</c>', x):
        if "B" <= col <= "M" and len(col) == 1 and 16 <= int(row) <= 38 and 't="s"' not in attrs and "<f>" not in body:
            v = re.search(r"<v>([-0-9.]+)</v>", body)
            if v:
                got += int(float(v.group(1)))
print("-- R028 会員 10001 の 2026 年分: DB の t_hikiotoshi %d 行" % len(fy))
say("R028 会員 10001 の 2026 年分: 会員のシートすべての明細の欄の合計 ＝ DB の t_hikiotoshi の合計", "{:,}".format(want), "{:,}".format(got))
print("食い違い %d 件" % bad)  # NG の行と見分けるため、NG で始めない
sys.exit(1 if bad else 0)
