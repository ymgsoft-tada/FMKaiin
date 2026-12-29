# PDF のページを PNG にする: python pdfpng.py <PDF> <出力の頭> <ページ(1始まり、カンマ区切り)> [倍率] [切り出し x0,y0,x1,y1 (pt)]
import sys, pymupdf
pdf, out, pages = sys.argv[1], sys.argv[2], [int(x) for x in sys.argv[3].split(",")]
zoom = float(sys.argv[4]) if len(sys.argv) > 4 else 1.5
clip = pymupdf.Rect(*[float(v) for v in sys.argv[5].split(",")]) if len(sys.argv) > 5 else None
with pymupdf.open(pdf) as d:
    for p in pages:
        if p < 0: p = len(d) + 1 + p
        d[p - 1].get_pixmap(matrix=pymupdf.Matrix(zoom, zoom), clip=clip).save(f"{out}-p{p}.png")
        print(out, p, len(d))
