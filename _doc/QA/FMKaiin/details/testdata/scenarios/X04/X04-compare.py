# X04: 2 つの作業フォルダーの out を比べる（Release の出力と Debug の出力）
# 使い方: python X04-compare.py <作業フォルダー A> <作業フォルダー B>
# PDF は、作成日時などの情報と、帳票に印字した「… 作成」の時刻を除き、ページ数・各ページの文字・描いた絵（150 dpi）を比べる。ほかのファイルはバイトで比べる
import os
import re
import sys

import pymupdf as fitz


STAMP = re.compile(r"\d{4}/\d{2}/\d{2} \d{2}:\d{2} 作成")


def mask(doc):
    """帳票の「yyyy/mm/dd hh:mm 作成」は出した時刻で変わるので、白で塗りつぶしてから比べる"""
    for page in doc:
        for line in set(STAMP.findall(page.get_text())):
            for r in page.search_for(line):
                page.add_redact_annot(r, fill=(1, 1, 1))
        page.apply_redactions()


def main():
    if len(sys.argv) != 3 or not sys.argv[1] or not sys.argv[2]:
        print("使い方: X04-compare.py <A> <B>")
        return 2
    a = os.path.join(sys.argv[1], "out")
    b = os.path.join(sys.argv[2], "out")
    if not os.path.isdir(a) or not os.path.isdir(b):
        print("out がありません")
        return 2
    names = sorted(set(os.listdir(a)) | set(os.listdir(b)))
    bad = 0
    for n in names:
        pa, pb = os.path.join(a, n), os.path.join(b, n)
        if not (os.path.isfile(pa) and os.path.isfile(pb)):
            print("NG 片方だけ:", n)
            bad += 1
            continue
        if n.lower().endswith(".pdf"):
            da, db = fitz.open(pa), fitz.open(pb)
            if da.page_count != db.page_count:
                print("NG ページ数:", n, da.page_count, db.page_count)
                bad += 1
                continue
            mask(da)
            mask(db)
            diff = []
            for i in range(da.page_count):
                if da[i].get_text() != db[i].get_text():
                    diff.append("文字 p%d" % (i + 1))
                ia = da[i].get_pixmap(dpi=150).samples
                ib = db[i].get_pixmap(dpi=150).samples
                if ia != ib:
                    diff.append("絵 p%d" % (i + 1))
            ma = {k: v for k, v in da.metadata.items() if v}
            mb = {k: v for k, v in db.metadata.items() if v}
            meta = [k for k in sorted(set(ma) | set(mb)) if ma.get(k) != mb.get(k)]
            if diff:
                print("NG", n, ", ".join(diff))
                bad += 1
            else:
                print("ok", n, "%d ページ、文字と絵が同じ（違う情報: %s）" % (da.page_count, ",".join(meta) or "なし"))
        else:
            with open(pa, "rb") as fa, open(pb, "rb") as fb:
                same = fa.read() == fb.read()
            print("ok" if same else "NG", n, "バイトが同じ" if same else "バイトが違う")
            bad += 0 if same else 1
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
