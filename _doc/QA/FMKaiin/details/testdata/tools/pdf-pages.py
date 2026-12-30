# PDF を、ページごとの絵にして、ページごとの字の数と「##」を含む語を出す。
# xlsx-pages.ps1 が作った PDF（Excel の帳票の、紙の上の見え方）を、人や担当が見るために使う。
#
# 使い方: python -B pdf-pages.py <PDF のフォルダー> <絵を出すフォルダー> [dpi（既定 100）]
#   - PyMuPDF（fitz）が要る。検査用の Python（QA_PYTHON）で流す
#   - 絵は <PDF の名前>-p<ページ>.png。出すフォルダーは、リポジトリの外に作る
#   - 出力の 1 行は「<PDF の名前> p<ページ> 紙 <幅>x<高さ>mm 字 <字の数> ## <「##」を含む語>」。
#     字の数が 0 のページは、字の無いページ。「##」を含む語は、幅が足りずに数が出ていない欄の疑い
#   - 読むだけで、PDF は書き換えない
import os
import sys

try:
    import pymupdf as fitz
except ImportError:  # 古い PyMuPDF
    import fitz

if len(sys.argv) < 3:
    print("使い方: python -B pdf-pages.py <PDF のフォルダー> <絵を出すフォルダー> [dpi]", file=sys.stderr)
    sys.exit(2)
src, dst = sys.argv[1], sys.argv[2]
dpi = int(sys.argv[3]) if len(sys.argv) > 3 else 100
os.makedirs(dst, exist_ok=True)
for name in sorted(os.listdir(src)):
    if not name.lower().endswith(".pdf"):
        continue
    doc = fitz.open(os.path.join(src, name))
    for i, page in enumerate(doc):
        r = page.rect
        page.get_pixmap(dpi=dpi).save(os.path.join(dst, "%s-p%d.png" % (name[:-4], i + 1)))
        text = page.get_text().strip()
        sharps = [w[4] for w in page.get_text("words") if "##" in w[4]]
        print("%s p%d 紙 %.0fx%.0fmm 字 %d ## %s" % (
            name[:-4], i + 1, r.width / 72 * 25.4, r.height / 72 * 25.4, len(text), " ".join(sharps[:8])))
    doc.close()
