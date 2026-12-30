# X09-m04-pages3 の出力を確かめる（ページの多い R014 の、プレビューの保存と仮想のプリンター）。使い方: python X09-m04-pages3.check.py <作業フォルダー>
#   全ページの用紙・向き・端までの距離と、初め・中ほど・終わりのページの絵を比べる（絵の比べは 1 ページに時間がかかるので 3 ページに絞る）
import os
import sys

import pymupdf as fitz

out = os.path.join(sys.argv[1], "out")
bad = 0


def say(ok, name, want, got):
    """name は流すたびに変わる値を含めない。食い違ったときだけ、期待と実際を書く"""
    global bad
    print("ok " + name if ok else "NG %s 期待 %s / 実際 %s" % (name, want, got))
    if not ok:
        bad += 1


MM = 25.4 / 72


def edges(p):
    r = None
    for d in p.get_drawings():
        b = d["rect"]
        if b.width <= 0 and b.height <= 0:
            continue
        if d.get("fill") == (1.0, 1.0, 1.0) and b.width >= p.rect.width - 1:
            continue
        r = b if r is None else r | b
    for w in p.get_text("words"):
        b = fitz.Rect(w[:4])
        r = b if r is None else r | b
    pr = p.rect
    return (pr.width * MM, pr.height * MM, p.rotation, r.x0 * MM, r.y0 * MM, (pr.x1 - r.x1) * MM, (pr.y1 - r.y1) * MM)


def inkdiff(pa, pb):
    a = pa.get_pixmap(dpi=100, colorspace=fitz.csGRAY)
    b = pb.get_pixmap(dpi=100, colorspace=fitz.csGRAY)
    w, h = a.width, a.height
    A, B = a.samples, b.samples

    def near(S, x, y):
        return any(S[yy * w + xx] < 128 for yy in (y - 1, y, y + 1) for xx in (x - 1, x, x + 1))
    oa = ob = t = 0
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            ia, ib = A[y * w + x] < 128, B[y * w + x] < 128
            t += ia
            if ia and not near(B, x, y):
                oa += 1
            if ib and not near(A, x, y):
                ob += 1
    return oa, ob, t


s, p = fitz.open(os.path.join(out, "ref-pages.pdf")), fitz.open(os.path.join(out, "print-pages.pdf"))
say(s.page_count == p.page_count, "ページ数: 仮想のプリンター ＝ 保存", "%d ページ" % s.page_count, "%d ページ" % p.page_count)
mins = [99] * 4
for i in range(min(s.page_count, p.page_count)):
    x, y = edges(s[i]), edges(p[i])
    ok = abs(x[0] - y[0]) < 1 and abs(x[1] - y[1]) < 1 and x[2] == y[2] and all(abs(x[k] - y[k]) < 0.5 for k in range(3, 7))
    say(ok, "p%d 用紙・向き・端までの距離: 仮想のプリンター ＝ 保存" % (i + 1),
        "%.1fx%.1f 回転%d 端 mm %.1f %.1f %.1f %.1f" % ((x[0], x[1], x[2]) + x[3:]),
        "%.1fx%.1f 回転%d 端 mm %.1f %.1f %.1f %.1f" % ((y[0], y[1], y[2]) + y[3:]))
    mins = [min(m, v) for m, v in zip(mins, y[3:])]
print("   仮想のプリンターの、いちばん近い端 mm（左・上・右・下） %.1f %.1f %.1f %.1f" % tuple(mins))
for i in sorted({0, s.page_count // 2, s.page_count - 1}):
    oa, ob, t = inkdiff(s[i], p[i])
    say(oa + ob < t * 0.02, "p%d 中身の絵: 片方だけの黒が、保存の黒の 2%% 未満" % (i + 1),
        "%d 未満" % (t * 0.02), "保存だけ %d、印刷だけ %d / 保存の黒 %d" % (oa, ob, t))
sys.exit(1 if bad else 0)
