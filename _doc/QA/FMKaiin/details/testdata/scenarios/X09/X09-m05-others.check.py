# X09-m05-others の出力を確かめる。使い方: python X09-m05-others.check.py <作業フォルダー>（PyMuPDF が要る）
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
    d = fitz.open(os.path.join(out, name))
    w = [sorted(x[4] for x in p.get_text("words")) for p in d]
    say(d.page_count > 0 and not d.is_repaired, name + " は壊れていない", "1 ページ以上・直しなしで開ける", "%d ページ、直し %s" % (d.page_count, d.is_repaired))
    d.close()
    return w


for r in ("r001", "r011", "r015"):
    say(words(r + "-yes.pdf") == words(r + "-first.pdf"), r + " 「はい」で保存し直した中身は、初めのものと文字が同じ", "同じ", "違う")
    say(raw(r + "-afterlock.pdf") == raw(r + "-yes.pdf"), r + " 開いたままのときは、ファイルは前のまま", "前のまま", "替わった")
    say(words(r + ".pdf") == words(r + "-first.pdf"), r + " 放した後の保存は、正しい中身", "初めのものと文字が同じ", "違う")
sys.exit(1 if bad else 0)
