# R018-QA136-nl の出力（宛名ラベルの PDF と CSV）を照らす。使い方: python R018-QA136-nl.check.py <作業フォルダー>（Python には PyMuPDF が要る）
#   期待値は正しい動き（シナリオの先頭）。CSV は、改行を取り除いて続ける今の決まり（AppAtenaLabelCsvFile の注記）のまま
import csv
import io
import os
import sys

import pymupdf

out = os.path.join(sys.argv[1], "out")
ng = 0
LABEL = {
    "kaiin": ["改行Ａ一 改行Ａ二", "改行Ａ三 改行Ａ四", "改行Ｂ一 改行Ｂ二", "改行Ｂ三", "改行Ｃ一 改行Ｃ二", "改行Ｃ三", "改行なし１　Ｄ一  Ｄ二", "  Ｄ三", "改行Ｅ三", "施設改行一 施設改行二", "施設改行三 施設改行四"],
    "iryo": ["施設改行一 施設改行二", "施設改行三 施設改行四"],
}
CSV = {
    "kaiin": {"010001": ("改行Ａ一改行Ａ二", "改行Ａ三改行Ａ四"), "010002": ("改行Ｂ一改行Ｂ二", "改行Ｂ三"), "010003": ("改行Ｃ一  改行Ｃ二", "改行Ｃ三"),
              "010004": ("改行なし１　Ｄ一  Ｄ二", "Ｄ三"), "010005": ("", "改行Ｅ三"), "010006": ("施設改行一施設改行二", "施設改行三施設改行四")},
    "iryo": {"20001": ("施設改行一施設改行二", "施設改行三施設改行四")},
}


def check(name, ok, expect, actual):
    global ng
    if ok:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + repr(expect) + " / 実際 " + repr(actual))


for kind, lines in LABEL.items():
    for paper in range(3):
        with pymupdf.open(os.path.join(out, "%s-%d.pdf" % (kind, paper))) as doc:
            got = [s.rstrip("\n") for page in doc for s in page.get_text().splitlines()]
        for want in lines:
            key = want.strip()[:4]
            check("%s-%d ラベルの住所「%s」（QA-136）" % (kind, paper, want), want in got, want, [g for g in got if key in g])
    with open(os.path.join(out, kind + ".csv"), encoding="utf-8-sig", newline="") as f:
        rows = list(csv.DictReader(io.StringIO(f.read())))
    col = "会員コード" if kind == "kaiin" else "所属医療機関コード"
    for code, want in CSV[kind].items():
        got = [(r["住所1"], r["住所2"]) for r in rows if r[col] == code]
        check("%s.csv %s の住所（今までと同じ）" % (kind, code), got == [want], [want], got)

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
