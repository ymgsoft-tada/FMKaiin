# xlsx をそのまま読む（Excel を使わない）。シートごとのセル（値・式・保存値）、印刷範囲、行の高さ、結合を返す
import sys, zipfile, re, html

def _attr(s, name):
    m = re.search(r'\b' + name + r'="([^"]*)"', s)
    return None if m is None else html.unescape(m.group(1))

def load(path):
    z = zipfile.ZipFile(path)
    names = z.namelist()
    ss = []
    if "xl/sharedStrings.xml" in names:
        x = z.read("xl/sharedStrings.xml").decode("utf-8")
        for si in re.findall(r"<si>(.*?)</si>", x, re.S):
            si = re.sub(r"<rPh.*?</rPh>", "", si, flags=re.S)
            ss.append(html.unescape("".join(re.findall(r"<t[^>]*>(.*?)</t>", si, re.S))))
    wb = z.read("xl/workbook.xml").decode("utf-8")
    rels = z.read("xl/_rels/workbook.xml.rels").decode("utf-8")
    rid = {_attr(r, "Id"): _attr(r, "Target") for r in re.findall(r"<Relationship [^>]*>", rels)}
    defined = {}
    for m in re.finditer(r'<definedName ([^>]*)>(.*?)</definedName>', wb, re.S):
        defined.setdefault(_attr(m.group(1), "localSheetId"), []).append((_attr(m.group(1), "name"), html.unescape(re.sub(r"<!\[CDATA\[(.*?)\]\]>", r"\1", m.group(2), flags=re.S))))
    sheets = []
    for i, s in enumerate(re.findall(r"<sheet [^>]*>", wb)):
        t = rid[_attr(s, "r:id")].lstrip("/")
        if not t.startswith("xl/"):
            t = "xl/" + t
        x = z.read(t).decode("utf-8")
        cells = {}
        for m in re.finditer(r'<c ([^>]*?)(/>|>(.*?)</c>)', x, re.S):
            a = m.group(1); body = m.group(3) or ""
            r = _attr(a, "r"); typ = _attr(a, "t")
            f = re.search(r"<f[^>]*>(.*?)</f>", body, re.S)
            v = re.search(r"<v>(.*?)</v>", body, re.S)
            isv = re.search(r"<is>(.*?)</is>", body, re.S)
            val = None
            if v is not None:
                val = html.unescape(v.group(1))
                if typ == "s":
                    val = ss[int(val)]
            elif isv is not None:
                val = html.unescape("".join(re.findall(r"<t[^>]*>(.*?)</t>", isv.group(1), re.S)))
            if val is None and f is None:
                continue
            cells[r] = {"v": val, "f": None if f is None else html.unescape(f.group(1)), "t": typ, "s": _attr(a, "s")}
        rows = {int(_attr(r, "r")): r for r in re.findall(r"<row [^>]*>", x)}
        merges = re.findall(r'<mergeCell ref="([^"]+)"', x)
        sheets.append({"name": _attr(s, "name"), "state": _attr(s, "state"), "cells": cells, "rows": rows,
                       "merges": merges, "defined": defined.get(str(i), []), "xml": x})
    return sheets

def colnum(c):
    n = 0
    for ch in c:
        n = n * 26 + ord(ch) - 64
    return n

def split(addr):
    m = re.match(r"([A-Z]+)(\d+)", addr)
    return m.group(1), int(m.group(2))

if __name__ == "__main__":
    for sh in load(sys.argv[1]):
        print("=== シート", sh["name"], sh["state"] or "", "定義", sh["defined"])
        print("結合", sh["merges"])
        for a, c in sorted(sh["cells"].items(), key=lambda kv: (split(kv[0])[1], colnum(split(kv[0])[0]))):
            print(a, repr(c["v"]), ("=" + c["f"]) if c["f"] else "")
