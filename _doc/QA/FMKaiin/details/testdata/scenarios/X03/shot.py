# R016 の PDF から、会員コードのページを PNG にする。使い方: python shot.py <PDF> <会員コード 6 桁> <出力.png>
import sys, pymupdf
d = pymupdf.open(sys.argv[1])
for p in d:
    if sys.argv[2] in p.get_text():
        r = p.rect
        p.get_pixmap(dpi=110, clip=pymupdf.Rect(0, 0, r.width, r.height * 0.82)).save(sys.argv[3]); print("page", p.number + 1); break
