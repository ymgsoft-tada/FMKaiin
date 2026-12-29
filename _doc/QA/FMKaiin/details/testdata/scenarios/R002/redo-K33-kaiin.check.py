# redo-K33-kaiin の出力を確かめる。使い方: python redo-K33-kaiin.check.py <作業フォルダー>（PyMuPDF が要る）
import os
import sys

import pymupdf as fitz

out = os.path.join(sys.argv[1], "out")
bad = 0


def say(ok, text):
    global bad
    print(("ok " if ok else "NG ") + text)
    if not ok:
        bad += 1


def raw(name):
    with open(os.path.join(out, name), "rb") as f:
        return f.read()


def words(name):
    d = fitz.open(os.path.join(out, name))
    w = [sorted(x[4] for x in p.get_text("words")) for p in d]
    say(d.page_count > 0 and not d.is_repaired, name + " は壊れていない（" + str(d.page_count) + " ページ）")
    d.close()
    return w


for r in ("r002", "r003", "r004", "r005"):
    say(words(r + "-yes.pdf") == words(r + "-first.pdf"), r + " 「はい」で保存し直した中身は、初めのものと文字が同じ")
    say(raw(r + "-afterlock.pdf") == raw(r + "-yes.pdf"), r + " 開いたままのときは、ファイルは前のまま")
    say(words(r + ".pdf") == words(r + "-first.pdf"), r + " 放した後の保存は、正しい中身")
sys.exit(1 if bad else 0)
