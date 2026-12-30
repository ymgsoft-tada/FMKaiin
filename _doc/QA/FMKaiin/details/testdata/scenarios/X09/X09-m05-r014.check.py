# X09-m05-r014 の出力を確かめる。使い方: python X09-m05-r014.check.py <作業フォルダー>（PyMuPDF が要る）
#   M-05: 上書きの「いいえ」で元のまま、「はい」で新しい中身、開いたままのときは元のまま、放した後は保存できる
#   M-04: 仮想のプリンターの PDF と、プレビューの保存の PDF の、用紙・向き・ページ数・端までの距離・中身（仮想のプリンターは文字を図形で描くので、絵にして比べる）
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


def raw(name):
    with open(os.path.join(out, name), "rb") as f:
        return f.read()


def words(name):
    doc = fitz.open(os.path.join(out, name))
    pages = [sorted(w[4] for w in p.get_text("words")) for p in doc]
    doc.close()
    return pages


MM = 25.4 / 72


def layout(name):
    """ページごとの (幅mm, 高さmm, 回転, 中身の左・上・右・下の端から用紙の端までの mm)"""
    doc = fitz.open(os.path.join(out, name))
    rows = []
    for p in doc:
        r = None
        for w in p.get_text("words"):
            b = fitz.Rect(w[:4])
            r = b if r is None else r | b
        for d in p.get_drawings():
            b = d["rect"]
            if b.width <= 0 and b.height <= 0:
                continue
            # 用紙と同じ大きさの白の塗りは中身に数えない
            if d.get("fill") == (1.0, 1.0, 1.0) and b.width >= p.rect.width - 1:
                continue
            r = b if r is None else r | b
        for img in p.get_image_info():
            b = fitz.Rect(img["bbox"])
            r = b if r is None else r | b
        pr = p.rect
        rows.append((pr.width * MM, pr.height * MM, p.rotation,
                     (r.x0 - pr.x0) * MM, (r.y0 - pr.y0) * MM, (pr.x1 - r.x1) * MM, (pr.y1 - r.y1) * MM))
    doc.close()
    return rows


def inkdiff(pa, pb):
    """2 つのページを灰色の絵にして、相手の側の 1 画素のまわりに黒が無い黒の点を数える"""
    a = pa.get_pixmap(dpi=100, colorspace=fitz.csGRAY)
    b = pb.get_pixmap(dpi=100, colorspace=fitz.csGRAY)
    w, h = a.width, a.height
    A, B = a.samples, b.samples

    def near(S, x, y):
        return any(S[yy * w + xx] < 128 for yy in (y - 1, y, y + 1) for xx in (x - 1, x, x + 1))
    onlya = onlyb = total = 0
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            ia, ib = A[y * w + x] < 128, B[y * w + x] < 128
            total += ia
            if ia and not near(B, x, y):
                onlya += 1
            if ib and not near(A, x, y):
                onlyb += 1
    return onlya, onlyb, total


# M-05
say(raw("after-no.pdf") == raw("ref-1212.pdf"), "「いいえ」の後、ファイルは前のまま（バイトが同じ）", "同じ", "違う")
say(words("after-yes.pdf") == words("ref-1010.pdf"), "「はい」の後、中身は 10 月（ref-1010 と文字が同じ）", "同じ", "違う")
say(words("after-yes.pdf") != words("ref-1212.pdf"), "「はい」の後、中身は 12 月ではない", "ref-1212 と違う", "同じ")
say(raw("after-lockread.pdf") == raw("after-yes.pdf"), "読むだけで開いたまま: ファイルは前のまま", "前のまま", "替わった")
say(raw("after-lock.pdf") == raw("after-yes.pdf"), "何も許さない形で開いたまま: ファイルは前のまま", "前のまま", "替わった")
say(words("after-unlock.pdf") == words("ref-1212.pdf"), "放した後の「はい」: 中身は 12 月に替わった", "ref-1212 と同じ", "違う")
for n in ("ref-1212.pdf", "ref-1010.pdf", "after-yes.pdf", "after-unlock.pdf"):
    d = fitz.open(os.path.join(out, n))
    say(d.page_count > 0 and not d.is_repaired, n + " は壊れていない", "1 ページ以上・直しなしで開ける", "%d ページ、直し %s" % (d.page_count, d.is_repaired))
    d.close()

# M-04
for month in ("1212", "1010"):
    pv, pr = "ref-" + month + ".pdf", "print-" + month + ".pdf"
    a, b = layout(pv), layout(pr)
    say(len(a) == len(b), month + " ページ数: 仮想のプリンター ＝ プレビューの保存", "%d ページ" % len(a), "%d ページ" % len(b))
    for i, (x, y) in enumerate(zip(a, b)):
        same = abs(x[0] - y[0]) < 1 and abs(x[1] - y[1]) < 1 and x[2] == y[2]
        say(same, "%s p%d 用紙・向き: 仮想のプリンター ＝ 保存" % (month, i + 1), "%.1fx%.1f 回転%d" % x[:3], "%.1fx%.1f 回転%d" % y[:3])
        print("   端までの距離 mm（左・上・右・下） 保存 %.1f %.1f %.1f %.1f / 印刷 %.1f %.1f %.1f %.1f" % (x[3:] + y[3:]))
    for i, (u, v) in enumerate(zip(fitz.open(os.path.join(out, pv)), fitz.open(os.path.join(out, pr)))):
        onlya, onlyb, total = inkdiff(u, v)
        say(onlya + onlyb < total * 0.02, "%s p%d 中身の絵（100dpi、1 画素のずれを許す）: 片方だけの黒が、保存の黒の 2%% 未満" % (month, i + 1),
            "%d 未満" % (total * 0.02), "保存だけ %d、印刷だけ %d / 保存の黒 %d" % (onlya, onlyb, total))

sys.exit(1 if bad else 0)
