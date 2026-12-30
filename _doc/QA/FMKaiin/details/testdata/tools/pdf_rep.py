"""帳票の PDF から、欄ごとの値を取り出す。帳票の検査（reports.md の A・B）で、期待値と比べるために使う。

欄の位置は、帳票の定義ファイル（.rep）から読む。帳票ごとに列の位置を書く必要は無い。
PyMuPDF が要る。リポジトリの外に、uv で一時の環境を作って使う（Git Bash の pdftotext は、文字の位置を出せない）:
    uv venv <作業フォルダー>/py && uv pip install --python <作業フォルダー>/py/Scripts/python.exe pymupdf

コマンドとして使う（明細の全行を、タブ区切りで表示する。先頭の 2 列は、ページと行）:
    python pdf_rep.py <PDF> <.rep> <帳票の名前> [--head]
    例: python pdf_rep.py out.pdf .../system/report/Hikiotoshi.rep 14_HikiotoshiKakunin
    --head を付けると、明細のほかの区画（見出し・フッター）の値も、ページごとに表示する

部品として使う:
    import pdf_rep
    pages = pdf_rep.read(pdf, rep, "14_HikiotoshiKakunin")
    pages[0].fields["FldPage"]        見出し・フッターの欄（欄の名前 → 文字列）
    pages[0].rows[0]["FldKaiinCode"]  明細の行（空の行も入る）
    pages[0].outside                  欄の幅からはみ出した文字（欄の名前, 文字列, はみ出した量 pt）
    pdf_rep.num("1,234") → 1234       桁区切り・負の記号（-・−・△・▲・括弧）を外した数。空は None
    pdf_rep.norm(s)                   比べる前に、空白を詰める

できないこと:
    ・隣の欄の文字とすき間なく続いた値は、1 つの語として、どちらかの欄に入る（「はみ出し」にも出る）
    ・切れて印字されていない文字も、文字としては取れることがある。outside が空でも、体裁は絵で確かめる
    ・空白で始まる値・空白の数の違いは分からない（語を 1 つの空白でつなぐ）
    ・明細の区画の高さが行によって変わる帳票、1 ページに 2 種類の明細がある帳票には使えない

用紙の上の位置（余白設定）は、中央寄せの見出しの文字の位置から割り出す。
"""
import re
import sys
import xml.etree.ElementTree as ET

import pymupdf

TWIP = 20.0  # 1 ポイント = 20 twip


class Page:
    def __init__(self):
        self.fields = {}
        self.rows = []
        self.outside = []


def norm(s):
    return re.sub(r"\s+", "", s or "")


# PDF では字として出ない字。台帳の QA-028（要確認。仕様か決まっていない）
NOT_IN_PDF = "\U00020bb7"  # 「𠮷」


def as_pdf(s):
    """DB の字を、いまの PDF から読み取れる形にする（NOT_IN_PDF の字を抜く）。期待値の側に使う。

    QA-028 が決まるまでは、いまの動きを期待値にする。字が PDF に出るようになれば、照らしは違いとして出す。
    使う照らしのシナリオには #spec-open QA-028 を付ける。決まったら、この関数と印を直す。
    """
    return (s or "").translate({ord(c): None for c in NOT_IN_PDF})


def num(s):
    t = norm(s).replace(",", "").replace("円", "").replace("件", "")
    if t == "":
        return None
    neg = t[0] in "-−－△▲(（"
    t = t.strip("-−－△▲()（）")
    return -int(t) if neg else int(t)


def _f(e, tag):
    return float(e.findtext(tag) or 0)


def layout(rep, name):
    """定義から、余白・区画の高さ・文字の欄を読む。"""
    for r in ET.parse(rep).getroot().iter("Report"):
        if r.findtext("Name") == name:
            break
    else:
        raise KeyError("帳票がありません: " + name)
    lay = r.find("Layout")
    height = {}
    for s in r.find("Sections").findall("Section"):
        height[s.findtext("Type")] = sum(_f(x, "Height") for x in s.iter("SubSection"))
    fields, labels = {}, []
    for f in r.find("Fields").findall("TextField"):
        fields.setdefault(f.findtext("Section"), []).append(
            (f.findtext("Name"), _f(f, "Left") / TWIP, _f(f, "Top") / TWIP, _f(f, "Width") / TWIP, _f(f, "Height") / TWIP))
        if f.findtext("Section") == "PageHeader" and (f.findtext("Align") or "").startswith("Center") and f.findtext("Text/Value"):
            labels.append((norm(f.findtext("Text/Value")), (_f(f, "Left") + _f(f, "Width") / 2) / TWIP, (_f(f, "Top") + _f(f, "Height") / 2) / TWIP))
    return _f(lay, "Margin") / TWIP, _f(lay, "MarginTop") / TWIP, _f(lay, "MarginBottom") / TWIP, {k: v / TWIP for k, v in height.items()}, fields, labels


def words(pdf):
    """ページごとの、ページの高さと (x0, y0, x1, y1, 文字列) の並び。"""
    with pymupdf.open(pdf) as doc:
        return [(page.rect.height, [w[:5] for w in page.get_text("words")]) for page in doc]


def _shift(pages, labels, left, top):
    """余白設定で動いた量。1 ページめの見出しの中心と、定義の位置との差の中央値。"""
    dx, dy = [], []
    for text, cx, cy in labels:
        hit = [w for w in pages[0][1] if norm(w[4]) == text]
        if len(hit) == 1:
            dx.append((hit[0][0] + hit[0][2]) / 2 - cx - left)
            dy.append((hit[0][1] + hit[0][3]) / 2 - cy - top)
    if not dx:
        return 0.0, 0.0
    return sorted(dx)[len(dx) // 2], sorted(dy)[len(dy) // 2]


def _put(fields, wlist, dy, left, page, target, slack=1.0):
    got = {}
    for x0, y0, x1, y1, t in wlist:
        cx, cy = (x0 + x1) / 2 - left, (y0 + y1) / 2 - dy
        # 重なった欄（表の背景など）があるので、いちばん狭い欄に入れる
        hit = [f for f in fields if f[1] <= cx < f[1] + f[3] and f[2] <= cy < f[2] + f[4]]
        if not hit:
            page.outside.append(("(欄の外)", t, 0))
            continue
        f = min(hit, key=lambda a: a[3])
        got.setdefault(f[0], []).append((x0, t))
        over = max(f[1] - (x0 - left), (x1 - left) - (f[1] + f[3]))
        if over > slack:
            page.outside.append((f[0], t, round(over, 1)))
    for k, v in got.items():
        target[k] = " ".join(t for _, t in sorted(v, key=lambda a: a[0]))


def read(pdf, rep, name):
    left, top, bottom, height, fields, labels = layout(rep, name)
    head_h, det_h, foot_h = height.get("PageHeader", 0), height["Detail"], height.get("PageFooter", 0)
    pages, source = [], words(pdf)
    dx, dy = _shift(source, labels, left, top)
    left, top, bottom = left + dx, top + dy, bottom - dy
    for page_h, ws in source:
        p = Page()
        det_top, foot_top = top + head_h, page_h - bottom - foot_h
        det, headw, footw = {}, [], []
        for w in ws:
            cy = (w[1] + w[3]) / 2
            if cy < det_top:
                headw.append(w)
            elif cy >= foot_top:
                footw.append(w)
            else:
                det.setdefault(int((cy - det_top) // det_h), []).append(w)
        _put(fields.get("PageHeader", []), headw, top, left, p, p.fields)
        _put(fields.get("PageFooter", []), footw, foot_top, left, p, p.fields)
        for i in range(max(det) + 1 if det else 0):
            row = {f[0]: "" for f in fields["Detail"]}
            _put(fields["Detail"], det.get(i, []), det_top + i * det_h, left, p, row)
            p.rows.append(row)
        pages.append(p)
    return pages


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    if len(sys.argv) < 4:
        print(__doc__)
        sys.exit(2)
    for no, p in enumerate(read(*sys.argv[1:4]), 1):
        if "--head" in sys.argv:
            for k, v in p.fields.items():
                print(no, "見出し", k, v, sep="\t")
        for i, r in enumerate(p.rows, 1):
            if no == 1 and i == 1:
                print("ページ", "行", *r.keys(), sep="\t")
            print(no, i, *r.values(), sep="\t")
        for o in p.outside:
            print(no, "はみ出し", *o, sep="\t")
