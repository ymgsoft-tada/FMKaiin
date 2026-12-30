# redo-RF-X09-m04 の出力を確かめる。使い方: python redo-RF-X09-m04.check.py <作業フォルダー>
#   印刷の各 PDF のページ数と、各ページの用紙・向き・絵が、プレビューの保存（ref.pdf）の該当ページと同じか
import os
import sys

import numpy as np
import pymupdf as fitz

out = os.path.join(sys.argv[1], "out")
bad = 0


def say(ok, name, want, got):
    """name は流すたびに変わる値を含めない。食い違ったときだけ、期待と実際を書く"""
    global bad
    print("ok " + name if ok else "NG %s 期待 %s / 実際 %s" % (name, want, got))
    if not ok:
        bad += 1


def img(page):
    pm = page.get_pixmap(dpi=75, colorspace=fitz.csGRAY)
    return np.frombuffer(pm.samples, dtype=np.uint8).reshape(pm.height, pm.width) < 128


def grow(a):
    g = a.copy()
    g[1:, :] |= a[:-1, :]
    g[:-1, :] |= a[1:, :]
    g[:, 1:] |= a[:, :-1]
    g[:, :-1] |= a[:, 1:]
    return g


def same(pa, pb):
    a, b = img(pa), img(pb)
    if a.shape != b.shape:
        return False, "絵の大きさが違う %s / %s" % (a.shape, b.shape)
    # 印刷側は全体が少しずれうる（印刷できない端の戻し）ので、±3 画素で最も合う位置を探す
    best = None
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            bb = np.roll(np.roll(b, dy, 0), dx, 1)
            onlya = int((a & ~grow(bb)).sum())
            onlyb = int((bb & ~grow(a)).sum())
            if best is None or onlya + onlyb < best[0]:
                best = (onlya + onlyb, dx, dy, onlya, onlyb)
    ink = int(a.sum())
    # 仮想のプリンターは字を図形で描くので、同じページでも字の縁が違う（75dpi で黒の約 7%）。隣のページとは約 23% 違う。12% で分ける
    return best[0] <= max(30, ink * 12 // 100), "ずれ (%d,%d) 片方だけの黒 %d+%d / 黒 %d" % (best[1], best[2], best[3], best[4], ink)


ref = fitz.open(os.path.join(out, "ref.pdf"))
print("ref.pdf %d ページ" % ref.page_count)
cases = [
    ("p-2-3.pdf", [2, 3]),
    ("p-25-25.pdf", [25]),
    ("p-all.pdf", list(range(1, ref.page_count + 1))),
    ("p-sel-1.pdf", [1]),
    ("p-sel-25.pdf", [25]),
    ("p-c2.pdf", None),
    ("p-c2n.pdf", None),
]
for name, want in cases:
    d = fitz.open(os.path.join(out, name))
    sizes = sorted(set((round(p.rect.width), round(p.rect.height), p.rotation) for p in d))
    if want is None:
        # 部数 2 の出力は、仮想のプリンターの扱いを記録するだけ（判定は 1・2 ページの中身が合うこと）
        print("-- %s: %d ページ 用紙 %s" % (name, d.page_count, sizes))
        for i in range(d.page_count):
            okp, note = same(d[i], ref[i % 2])
            say(okp, "%s の %d ページ目 ＝ 保存の %d ページ目" % (name, i + 1, i % 2 + 1), "絵が合う", note)
        continue
    say(d.page_count == len(want), "%s: ページ数" % name, "%d ページ" % len(want), "%d ページ 用紙 %s" % (d.page_count, sizes))
    # 全ページの絵を比べる（K-42: X09 が 3 ページに絞った比べの残り）
    for i in range(min(d.page_count, len(want))):
        okp, note = same(d[i], ref[want[i] - 1])
        say(okp, "%s の %d ページ目 ＝ 保存の %d ページ目" % (name, i + 1, want[i]), "絵が合う", note)
print("食い違い %d 件" % bad)
sys.exit(1 if bad else 0)
