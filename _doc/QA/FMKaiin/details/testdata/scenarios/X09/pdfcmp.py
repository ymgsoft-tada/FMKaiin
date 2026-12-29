# 2 つの PDF の各ページを同じ解像度の灰色の絵にして比べる。使い方: python pdfcmp.py <A.pdf> <B.pdf> <絵の頭>
import sys
import pymupdf as fitz

a, b, prefix = sys.argv[1], sys.argv[2], sys.argv[3]
da, db = fitz.open(a), fitz.open(b)
for i in range(min(da.page_count, db.page_count)):
    pa = da[i].get_pixmap(dpi=150, colorspace=fitz.csGRAY)
    pb = db[i].get_pixmap(dpi=150, colorspace=fitz.csGRAY)
    print("p%d 絵 %dx%d / %dx%d" % (i + 1, pa.width, pa.height, pb.width, pb.height))
    sa, sb = pa.samples, pb.samples
    w, h = min(pa.width, pb.width), min(pa.height, pb.height)
    best = None
    for dy in range(-4, 5):
        for dx in range(-4, 5):
            diff = 0
            ink = 0
            for y in range(8, h - 8, 3):
                ra = y * pa.width
                rb = (y + dy) * pb.width
                for x in range(8, w - 8, 3):
                    va = sa[ra + x]
                    vb = sb[rb + x + dx]
                    if va < 128:
                        ink += 1
                    if (va < 128) != (vb < 128):
                        diff += 1
            if best is None or diff < best[0]:
                best = (diff, dx, dy, ink)
    print("   いちばん合うずれ dx=%d dy=%d 画素（150dpi、1 画素 = %.2f mm） 違う点 %d / 黒の点 %d" % (best[1], best[2], 25.4 / 150, best[0], best[3]))
    pa.save(prefix + "-p%d-save.png" % (i + 1))
    pb.save(prefix + "-p%d-print.png" % (i + 1))
    for name, d in (("save", da[i]), ("print", db[i])):
        print("   %s: 語 %d、図形 %d、画像 %d、フォント %s" % (name, len(d.get_text("words")), len(d.get_drawings()), len(d.get_images()), [f[3] for f in d.get_fonts()][:4]))

# 1 画素のずれを許して、片方にだけある黒の点を数える（文字の形の、描き方の細かな違いを除く）
for i in range(min(da.page_count, db.page_count)):
    pa = da[i].get_pixmap(dpi=100, colorspace=fitz.csGRAY)
    pb = db[i].get_pixmap(dpi=100, colorspace=fitz.csGRAY)
    w, h = pa.width, pa.height
    A, B = pa.samples, pb.samples

    def ink(S, x, y):
        for yy in (y - 1, y, y + 1):
            for xx in (x - 1, x, x + 1):
                if S[yy * w + xx] < 128:
                    return True
        return False
    onlya = onlyb = total = 0
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            a1 = A[y * w + x] < 128
            b1 = B[y * w + x] < 128
            total += a1
            if a1 and not ink(B, x, y):
                onlya += 1
            if b1 and not ink(A, x, y):
                onlyb += 1
    print("p%d 1 画素を許して: 保存だけの黒 %d、印刷だけの黒 %d（保存の黒 %d、100dpi）" % (i + 1, onlya, onlyb, total))
