# redo-K41-ctrl の出力を読む。使い方: python redo-K41-ctrl.check.py <作業フォルダー>（PyMuPDF が要る）
#   見るのは: FB データのヘッダー（1 行め）の委託者コード・口座番号に、見えない字（0x1E）が入るか。1 行の長さ（120 バイト）が崩れるか。請求書の口座番号
import os
import sys

import pymupdf as fitz

out = os.path.join(sys.argv[1], "out")
bad = 0


def say(ok, text, actual=""):
    # NG は「NG <確かめの名前> 期待 … / 実際 …」の形。名前には、流すたびに変わる値を入れない
    global bad
    print("ok " + text if ok else "NG " + text + " 期待 そのとおり / 実際 違う" + ("（" + actual + "）" if actual else ""))
    if not ok:
        bad += 1


b = open(os.path.join(out, "k41-fb.TXT"), "rb").read()
recs = b.split(b"\r\n")[:-1]
head = recs[0]
print("ヘッダー", len(head), "バイト", repr(head))
say(all(len(r) == 120 for r in recs), "どの行も 120 バイト", ",".join(sorted(set(str(len(r)) for r in recs))))
say(b"\x1e" not in head, "ヘッダーに見えない字（0x1E）が無い")
say(head[4:14].isdigit(), "委託者コード（5〜14 バイトめ）が数字だけ", repr(head[4:14]))
say(head[96:103].isdigit(), "口座番号（97〜103 バイトめ）が数字だけ", repr(head[96:103]))
d = fitz.open(os.path.join(out, "k41-r015.pdf"))
t = d[0].get_text()
d.close()
line = [x for x in t.split("\n") if "123456" in x]
print("請求書の口座の行", [repr(x) for x in line])
say(any("0123456" in x for x in line), "請求書の口座番号が 7 桁（0 埋め）で出る")
sys.exit(1 if bad else 0)
