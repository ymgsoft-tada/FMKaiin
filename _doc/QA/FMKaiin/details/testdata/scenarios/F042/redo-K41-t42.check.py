# redo-K41-t42 の出力を、銀行コードの訂正の前（pre）と後（post）で比べる。使い方: python redo-K41-t42.check.py <作業フォルダー>（PyMuPDF が要る）
#   正しい動き: 訂正の前と後で、FB データ・帳票・総合振込の中身は変わらない（使われている銀行コードは訂正できないため）
import os
import re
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


def norm(text):
    # 作成日時と、出力ファイルの名前（pre-・post-）は、流すたびに変わるので除く
    return re.sub(r"\\(pre|post)-", r"\\", re.sub(r"\d{4}/\d\d/\d\d \d\d:\d\d 作成", "作成", text))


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
la = norm(open(os.path.join(out, "pre-fblog.tsv"), encoding="utf-8").read()).splitlines()
lb = norm(open(os.path.join(out, "post-fblog.tsv"), encoding="utf-8").read()).splitlines()
add = [x for x in lb if x not in la]
say(not add, "FB の結果のログが同じ", f"増えた行 {len(add)}")
for x in add[:8]:
    print("  " + x)
# 請求書
for n in ("r015", "r013", "r017"):
    ta = norm("\n".join(p.get_text() for p in fitz.open(os.path.join(out, f"pre-{n}.pdf"))))
    tb = norm("\n".join(p.get_text() for p in fitz.open(os.path.join(out, f"post-{n}.pdf"))))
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


def xl(name):
    z = zipfile.ZipFile(os.path.join(out, name))
    s = z.read("xl/sharedStrings.xml").decode("utf-8") if "xl/sharedStrings.xml" in z.namelist() else ""
    sh = "".join(z.read(n).decode("utf-8") for n in sorted(z.namelist()) if n.startswith("xl/worksheets/sheet"))
    return s, sh


(s1, w1), (s2, w2) = xl("pre-r029.xlsx"), xl("post-r029.xlsx")
say(s1 == s2 and w1 == w2, "総合振込（R029）の文字と表が同じ")
if s1 != s2:
    t1 = re.findall(r"<t[^>]*>([^<]*)</t>", s1)
    t2 = re.findall(r"<t[^>]*>([^<]*)</t>", s2)
    print("  消えた文字:", [x for x in t1 if x not in t2][:12])
    print("  増えた文字:", [x for x in t2 if x not in t1][:12])
sys.exit(1 if bad else 0)
