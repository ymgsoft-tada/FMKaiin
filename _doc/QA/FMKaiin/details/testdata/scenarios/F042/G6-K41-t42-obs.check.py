# G6-K41-t42-obs の出力を、銀行コードの訂正の前（pre）と後（post）で比べる（redo-K41-t42.check.py の写し）。使い方: python G6-K41-t42-obs.check.py <作業フォルダー>（PyMuPDF が要る）
#   正しい動き: 訂正の前と後で、FB データ・帳票・総合振込の中身は変わらない（使われている銀行コードは訂正できないため）
import os
import sys
import zipfile

import pymupdf as fitz

out = os.path.join(sys.argv[1], "out")
bad = 0


def say(ok, text, actual=""):
    # NG は「NG <確かめの名前> 期待 … / 実際 …」の形。名前には、流すたびに変わる値を入れない
    global bad
    print("ok " + text if ok else "NG " + text + " 期待 そのとおり / 実際 違う" + ("（" + actual + "）" if actual else ""))
    if not ok:
        bad += 1


def rd(name):
    return open(os.path.join(out, name), "rb").read()


# 出力が揃っていないとき（シナリオが途中で止まったとき）は、比べずに、無いファイルを NG として書く
need = [p + n for p in ("pre-", "post-") for n in ("fb.TXT", "fblog.tsv", "r015.pdf", "r013.pdf", "r017.pdf", "r013.tsv", "r017.tsv", "r029.xlsx")]
missing = [n for n in need if not os.path.exists(os.path.join(out, n))]
for n in missing:
    print("NG 出力 %s がある 期待 ある / 実際 無い" % n)
if missing:
    sys.exit(1)

# FB データ
a, b = rd("pre-fb.TXT").split(b"\r\n"), rd("post-fb.TXT").split(b"\r\n")
diff = [(i, x, y) for i, (x, y) in enumerate(zip(a, b)) if x != y]
say(len(a) == len(b) and not diff, "FB データが同じ", f"行数 {len(a)} → {len(b)}、違う行 {len(diff)}")
for i, x, y in diff[:6]:
    print(f"  {i+1} 行め 前 {x.decode('cp932', 'replace')!r}")
    print(f"  {i+1} 行め 後 {y.decode('cp932', 'replace')!r}")
# FB の結果のログ
la = open(os.path.join(out, "pre-fblog.tsv"), encoding="utf-8").read().splitlines()
lb = open(os.path.join(out, "post-fblog.tsv"), encoding="utf-8").read().splitlines()
add = [x for x in lb if x not in la]
say(not add, "FB の結果のログが同じ", f"増えた行 {len(add)}")
for x in add[:8]:
    print("  " + x)
# 請求書
for n in ("r015", "r013", "r017"):
    ta = "\n".join(p.get_text() for p in fitz.open(os.path.join(out, f"pre-{n}.pdf")))
    tb = "\n".join(p.get_text() for p in fitz.open(os.path.join(out, f"post-{n}.pdf")))
    sa, sb = ta.split("\n"), tb.split("\n")
    gone = [x for x in sa if x not in sb]
    new = [x for x in sb if x not in sa]
    say(ta == tb, f"{n} の PDF の文字が同じ", f"消えた行 {len(gone)}、増えた行 {len(new)}")
    print("  消えた:", gone[:12])
    print("  増えた:", new[:12])
for n in ("r013", "r017"):
    ta = open(os.path.join(out, f"pre-{n}.tsv"), encoding="utf-8").read().splitlines()
    tb = open(os.path.join(out, f"post-{n}.tsv"), encoding="utf-8").read().splitlines()
    dd = [(x, y) for x, y in zip(ta, tb) if x != y]
    say(len(ta) == len(tb) and not dd, f"{n} の表が同じ", f"違う行 {len(dd)}")
    for x, y in dd[:4]:
        print("  前", x[:240])
        print("  後", y[:240])


# 総合振込（R029）: シートごとに、セルの位置で比べる（字の集まりで比べると、欄が空になっても、同じ字がほかのセルにあれば見落とす）
import re
import xml.etree.ElementTree as ET

NS = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main"}


def cells(name):
    """{シートのファイル名: {セルの位置: 値}}。共有の文字列は字に直す。空のセルは入れない"""
    z = zipfile.ZipFile(os.path.join(out, name))
    shared = []
    if "xl/sharedStrings.xml" in z.namelist():
        for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall("m:si", NS):
            shared.append("".join(t.text or "" for t in si.iter("{%s}t" % NS["m"])))
    book = {}
    for n in sorted(x for x in z.namelist() if re.match(r"xl/worksheets/sheet\d+\.xml$", x)):
        d = {}
        for c in ET.fromstring(z.read(n)).iter("{%s}c" % NS["m"]):
            v = c.find("m:v", NS)
            if c.get("t") == "inlineStr":
                val = "".join(t.text or "" for t in c.iter("{%s}t" % NS["m"]))
            elif v is None:
                continue
            elif c.get("t") == "s":
                val = shared[int(v.text)]
            else:
                val = v.text or ""
            if val != "":
                d[c.get("r")] = val
        book[n.split("/")[-1]] = d
    return book


b1, b2 = cells("pre-r029.xlsx"), cells("post-r029.xlsx")
say(sorted(b1) == sorted(b2), "総合振込（R029）のシートの数が同じ", f"{len(b1)} → {len(b2)}")
for sheet in sorted(set(b1) & set(b2)):
    c1, c2 = b1[sheet], b2[sheet]
    dd = [(r, c1.get(r, ""), c2.get(r, "")) for r in sorted(set(c1) | set(c2), key=lambda x: (int(re.sub(r"\D", "", x)), len(x), x)) if c1.get(r, "") != c2.get(r, "")]
    say(not dd, f"総合振込（R029）の {sheet} のセルが同じ", f"違うセル {len(dd)}")
    for r, x, y in dd[:12]:
        print(f"  {r} 前 {x!r} 後 {y!r}")
sys.exit(1 if bad else 0)
