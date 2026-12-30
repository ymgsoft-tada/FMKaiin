# G11-atena-csv の出力を照らす。引数は作業フォルダー
#   期待値は AppAtenaLabelCsvFile の注記と g11atena.csv_line と同じ決まり: CSV の 1 件は 1 行のまま（値の中の改行は取り除く）、値の前後の空白は落とす、
#   カンマか " を含む値だけ "…" で囲む。宛名ラベル（PDF）には、住所の改行の後の「二行目」も出る（台帳 QA-136 の「正しくは」）
import csv, io, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R027"))
import g11lib as g  # noqa: E402
out = os.path.join(sys.argv[1], "out")
ck = g.Ck()
b = open(os.path.join(out, "nl.csv"), "rb").read()
ck.check("CSV の BOM", b"\xef\xbb\xbf", b[:3])
t = b[3:].decode("utf-8")
ck.check("CSV の改行は CRLF だけ（値の中の改行が残らない）", t.count("\n"), t.count("\r\n"))
rows = list(csv.reader(io.StringIO(t.replace("\r\n", "\n"))))
head = rows[0]
col = {n: i for i, n in enumerate(head)}
nl = [r for r in rows[1:] if any("藤沢市改行" in v for v in r)]
ck.check("住所に改行を入れた会員は 1 行", 1, len(nl))
if nl:
    ck.check("住所1 は改行を取り除いた値", "藤沢市改行二行目", nl[0][col["住所1"]])
    ck.check("住所2 のタブは残る", "タブ\t入り", nl[0][col["住所2"]])
sp = [r for r in rows[1:] if any("前後に空白" in v for v in r)]
ck.check("氏名の前後に空白を入れた会員は 1 行", 1, len(sp))
if sp:
    ck.check("会員名は前後の空白を落とした値", "前後に空白", sp[0][col["会員名"]])
import pymupdf  # noqa: E402
text = "".join(p.get_text() for p in pymupdf.open(os.path.join(out, "nl.pdf")))
ck.check("宛名ラベルに、住所の改行の後の「二行目」も出る（QA-136）", True, "二行目" in text)
sys.exit(ck.finish())
