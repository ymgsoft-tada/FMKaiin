# G13-atena-nl20 の出力を照らす。引数は作業フォルダー。ラベルに「藤沢市改行」と「二行目」の両方が出るか（QA-136 の「正しくは」）
import os, sys
import pymupdf
out = os.path.join(sys.argv[1], "out")
ng = 0
for f in ("nl20a.pdf", "nl20b.pdf"):
    text = "".join(p.get_text() for p in pymupdf.open(os.path.join(out, f)))
    for word in ("藤沢市改行", "二行目"):
        ok = word in text
        print(("ok " if ok else "NG ") + f + " ラベルに「" + word + "」が出る")
        ng += 0 if ok else 1
print("照合 NG %d 件" % ng)
sys.exit(1 if ng else 0)
