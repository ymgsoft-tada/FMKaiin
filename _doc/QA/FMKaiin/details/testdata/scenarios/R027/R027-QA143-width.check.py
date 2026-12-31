# -*- coding: utf-8 -*-
# R027-QA143-width の照らし。引数は作業フォルダー
#   表示の文字は裏の Excel で開いて見る（g11lib）。列の幅・1 ページに収める設定・印刷範囲は .xlsx を直接読む
import os
import re
import sys
import zipfile
import xml.etree.ElementTree as ET

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import g11lib as g  # noqa: E402

NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
# ひな形の列の幅（月の列・合計の列）
TEMPLATE = {"yotei": (7.3984375, 9.69921875), "meisai": (7.3984375, 10.0)}
# ファイルごとの、シートの順の (月の列が広がるか, 合計の列が広がるか)
EXPECT = {
    "meisai-5001": [(False, False), (True, False), (True, True), (False, False)],
    "meisai-2005": [(True, True), (False, False)],
    "yotei-103": [(True, True)],
    "yotei-5001": [(False, False)],
}
ck = g.Ck()
for name, wides in EXPECT.items():
    path = os.path.join(sys.argv[1], "out", name + ".xlsx")
    book = g.xls_load(path)
    ck.check(name + " シートの数", len(wides), len(book.sheets))
    z = zipfile.ZipFile(path)
    ref = {r.get("Id"): r.get("Target") for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))}
    ids = [s.get("{http://schemas.openxmlformats.org/officeDocument/2006/relationships}id") for s in ET.fromstring(z.read("xl/workbook.xml")).iter(NS + "sheet")]
    for i, (sh, wide) in enumerate(zip(book.sheets, wides)):
        label = name + " " + sh.name
        root = ET.fromstring(z.read("xl/" + ref[ids[i]].replace("/xl/", "")))
        width = {}
        for c in root.iter(NS + "col"):
            for n in range(int(c.get("min")), min(int(c.get("max")), 15) + 1):
                width[n] = round(float(c.get("width")), 4)
        month, total = [round(w, 4) for w in TEMPLATE[name.split("-")[0]]]
        months = {width[n] for n in range(2, 14)}
        print("   " + label, "月の列", sorted(months), "合計の列", width[14])
        ck.check(label + " 月の 12 列は同じ幅", 1, len(months))
        ck.check(label + " 月の列が広がる", wide[0], min(months) > month)
        ck.check(label + " 合計の列が広がる", wide[1], width[14] > total)
        if wide == (False, False):
            ck.check(label + " ひな形と同じ幅", ({month}, total), (months, width[14]))
        fit = root.find(NS + "sheetPr/" + NS + "pageSetUpPr")
        ck.check(label + " 1 ページに収める設定", "1", fit.get("fitToPage") if fit is not None else None)
        rows = max(int(re.sub(r"\D", "", a)) for a, c in sh.cells.items() if c.get("t"))
        ck.check(label + " 印刷範囲が最後の行まである", True, sh.print_area is not None and int(sh.print_area.split("$")[-1]) >= rows)
        ck.check(label + " 「#」で出るセル", [], sorted(a for a, c in sh.cells.items() if str(c.get("t", "")).startswith("#"))[:12])
sys.exit(ck.finish())
