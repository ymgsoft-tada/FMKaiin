# R011-qa129: 会員別引落明細表（単月 2025/04）の PDF を読み、引落年月が 2 桁の月で出ること、字が縮んでいないことを見る。引数は作業フォルダー
#   根拠: チェックリストの QA-129 の修正方針 (1)（見出しの「2025年04月」と同じ 2 桁にそろえる）
import os, re, sys
import pymupdf

W = sys.argv[1]
spans = []
for no, pg in enumerate(pymupdf.open(os.path.join(W, "out", "r011-qa129.pdf")), 1):
    for b in pg.get_text("dict")["blocks"]:
        for l in b.get("lines", []):
            for s in l["spans"]:
                if s["text"].strip():
                    spans.append((no, s["bbox"][1], s["size"], s["text"].strip()))
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok

head = [s for s in spans if s[3].startswith("対象年月")]
ck("見出しの対象年月", bool(head) and all(s[3] == "対象年月：2025年04月" for s in head), "期待 対象年月：2025年04月 / 実際 %s" % sorted({s[3] for s in head}))
ym = [s for s in spans if re.fullmatch(r"\d{4}年\d{1,2}月", s[3])]
ck("明細の引落年月がある", len(ym) > 0, "%d 個" % len(ym))
ck("明細の引落年月が 2 桁の月", all(s[3] == "2025年04月" for s in ym), "期待 すべて 2025年04月 / 実際 %s" % sorted({s[3] for s in ym}))
# 同じ行（縦の位置が 1pt 以内）の会員コード（6 桁の数字）と同じ字の大きさ
bad = []
for s in ym:
    row = [t for t in spans if t[0] == s[0] and abs(t[1] - s[1]) < 1 and re.fullmatch(r"\d{6}", t[3])]
    if not row or abs(row[0][2] - s[2]) > 0.01:
        bad.append((s[0], round(s[1]), s[2], row[0][2] if row else None))
ck("明細の引落年月の字の大きさ ＝ 同じ行の会員コード", not bad, "違う行 %s" % bad[:5])
sys.exit(1 if ng else 0)
