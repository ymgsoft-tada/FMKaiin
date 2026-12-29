"""R015・R016・R017 の PDF を読み、期待値と DB に照らす部品。PyMuPDF が要る。

pdf_rep.py は、R015 の見出しの位置を合わせられない（会費名が「欄の外」に出る）ので、ここでは
文字の位置（行の高さと列の x）で直接読む。列の境目は、Hikiotoshi.rep の欄の位置から決めた。
"""
import csv
import os
import re
import sys

import pymupdf

HERE = os.path.dirname(os.path.abspath(__file__))
QA = "d:/client/ymg_net4.6/Ishikai/FMKaiin/_doc/QA/FMKaiin/details"
NUM = re.compile(r"-?[\d,]+")


def num(s):
    s = s.replace(",", "").replace("円", "")
    return int(s) if re.fullmatch(r"-?\d+", s) else None


def lines(page):
    """語を、縦の位置（2pt 以内）で行にまとめる。[(y, [(x0, x1, 字)])]"""
    ws = sorted(page.get_text("words"), key=lambda w: (round(w[1]), w[0]))
    out = []
    for w in ws:
        if out and abs(out[-1][0] - w[1]) <= 2.5:
            out[-1][1].append((w[0], w[2], w[4]))
        else:
            out.append([w[1], [(w[0], w[2], w[4])]])
    for o in out:
        o[1].sort()
    return out


class Ng:
    def __init__(self):
        self.n = 0

    def check(self, label, exp, act):
        if exp == act:
            print("ok " + label)
        else:
            self.n += 1
            print("NG " + label + " : 期待 " + repr(exp)[:900] + " / 実際 " + repr(act)[:900])

    def finish(self):
        if self.n == 0:
            print("ALL PASSED")
        return self.n


def expected(dataset, name):
    with open(os.path.join(QA, "testdata", "expected", dataset, name + ".csv"), encoding="utf-8-sig") as f:
        return list(csv.DictReader(f))


# ---------------- R015 未入金者用請求書
def read_seikyu(path):
    """1 ページごとに dict(code, post, kikan, name, title, head, rows=[(会費コード, 名称, 金額)], total, page, bank, kozano, kozaname)"""
    pages = []
    for p in pymupdf.open(path):
        d = {"rows": [], "page": "", "total": None, "texts": []}
        ls = lines(p)
        for y, ws in ls:
            t = [w[2] for w in ws]
            d["texts"].append((round(y), " ".join(t)))
            j = " ".join(t)
            if "コード:" in t:
                d["code"] = t[t.index("コード:") + 1] if t.index("コード:") + 1 < len(t) else ""
            if t[0].startswith("〒"):
                d["post"] = t[0]
            if y < 60 and not t[0].startswith("〒") and ws[0][0] < 150:
                d.setdefault("addr", []).append(t[0])
            if 60 <= y < 120:
                if t[-1].endswith("様"):
                    d["name"] = t[-1]
                else:
                    d["kikan"] = j
            if "会費振込依頼" in t:
                d["title"] = t[0]
            if "指定日に引落" in j:
                d["head"] = j
            if 270 < y < 500 and ws[0][0] < 160 and re.fullmatch(r"-?\d+", t[0]):
                amt = num(t[-1]) if ws[-1][0] > 330 else None
                d["rows"].append((t[0], " ".join(w[2] for w in ws if 160 < w[0] < 330), amt))
            if re.sub(r"\s", "", t[0]) == "合計":
                d["total"] = num(t[-1]) if len(t) > 1 else None
            if t[0].startswith("金融機関名"):
                d["bank"] = j
            if t[0] == "口座番号":
                d["kozano"] = j
            if t[0] == "口座名義":
                d["kozaname"] = j
            if y > 720 and re.fullmatch(r"\d+/\d+", t[-1]):
                d["page"] = t[-1]
        pages.append(d)
    return pages


# ---------------- R016 年間会費徴収明細書
MONTH_X = [146 + 29 * i for i in range(12)]  # 欄の左（pt）。余白 676.8 twip = 33.84pt を足す
FIRST_BOTTOM, ROW_H = 242.0, 22.5  # 明細の 1 行めの語の下端と、行の高さ（Hikiotoshi.rep の Detail）
LEFT = 20.0  # PDF の上の左端（余白から印刷できない幅を引いた位置。出力を見て合わせた）


def read_choshu(path):
    """1 ページごとに dict(code, year, bank, shiten, rows=[(名称, [12 か月: int か None], 行の合計)], coltotal=[...], total, totaldisp, page)"""
    pages = []
    for p in pymupdf.open(path):
        d = {"rows": [], "page": "", "texts": []}
        last = None
        for y, ws in lines(p):
            t = [w[2] for w in ws]
            d["texts"].append((round(y), " ".join(t)))
            if t[0] == "コード:":
                d["code"] = t[1] if len(t) > 1 else ""
            elif any(re.fullmatch(r"\d{4}年分", x) for x in t):
                d["year"] = [x for x in t if re.fullmatch(r"\d{4}年分", x)][0]
            elif t[0] == "引落銀行名":
                d["bank"] = " ".join(t[1:])
                last = "bank"
            elif t[0] == "支店名":
                d["shiten"] = " ".join(t[1:])
                last = "shiten"
            elif 100 < y < 160 and ws[0][0] > 400 and last in ("bank", "shiten") and not t[0].startswith("※"):
                d[last] += " ".join(t)
            elif t[0] == "年間徴収金額":
                pass
            elif re.fullmatch(r"-?[\d,]+円", t[-1]) and y > 600:
                d["totaldisp"] = num(t[-1])
            elif 225 < y < 600 or t[0] == "【合計】":
                continue  # 明細と【合計】は、下で欄ごとに読む
            elif y > 780 and re.fullmatch(r"\d+/\d+", t[0]):
                d["page"] = t[0]
        # 明細の行は 22.5pt ごと。字が 2 段に折り返すことがあるので、語の下端で行を決め、欄の中は上から順につなぐ
        bands = {}
        for w in p.get_text("words"):
            if not (224 < w[3] < 600):
                continue
            k = round((w[3] - FIRST_BOTTOM) / ROW_H)
            xc = (w[0] + w[2]) / 2 - LEFT
            col = "name" if xc < 146 else "total" if xc >= 494 else int((xc - 146) // 29)
            bands.setdefault(k, {}).setdefault(col, []).append((w[1], w[0], w[4]))
        for k in sorted(bands):
            cells = {c: "".join(x[2] for x in sorted(v)) for c, v in bands[k].items()}
            row = (cells.get("name", ""), [num(cells[i]) if i in cells else None for i in range(12)], num(cells["total"]) if "total" in cells else None)
            if k == 15 or row[0] == "【合計】":
                d["coltotal"] = row
            elif k < 15:
                d["rows"].append(row)
        pages.append(d)
    return pages


# ---------------- R017 引落口座別集計表
def read_koza(path):
    """全ページの行を並べて返す: [(page, kind, gun, 名称, 銀行コード, 銀行名, 支店コード, 支店名, 口座番号, 名義, 金額)]。kind は row・sub・total"""
    out, heads = [], []
    for no, p in enumerate(pymupdf.open(path), 1):
        h = {}
        for y, ws in lines(p):
            t = [w[2] for w in ws]
            if y < 80:
                for i, s in enumerate(t):
                    if s.startswith("対象年月"):
                        h["ym"] = "".join(t[i:])
                continue
            if y > 525:
                h["foot"] = " ".join(t)
                continue
            amt = num(t[-1])
            if "【小計】" in t[0] or "【小計】" in "".join(t):
                out.append((no, "sub") + ("",) * 8 + (amt,))
                continue
            if "【総合計】" in "".join(t):
                out.append((no, "total") + ("",) * 8 + (amt,))
                continue
            col = {}
            for x0, x1, s in (ws[:-1] if amt is not None else ws):
                x = x0 - LEFT
                k = ("gun" if x < 50 else "name" if x < 211 else "bcode" if x < 261 else "bname" if x < 361
                     else "scode" if x < 411 else "sname" if x < 501 else "kno" if x < 551 else "kname")
                col[k] = (col.get(k, "") + " " + s).strip()
            if amt is None and out and out[-1][1] == "row" and out[-1][0] == no:
                prev = list(out.pop())
                for i, k in enumerate(("gun", "name", "bcode", "bname", "scode", "sname", "kno", "kname"), 2):
                    prev[i] = prev[i] + col.get(k, "")
                out.append(tuple(prev))
                continue
            out.append((no, "row", col.get("gun", ""), col.get("name", ""), col.get("bcode", ""), col.get("bname", ""),
                        col.get("scode", ""), col.get("sname", ""), col.get("kno", ""), col.get("kname", ""), amt))
        heads.append(h)
    return out, heads


def tsv(path):
    with open(path, encoding="utf-8") as f:
        data = [l.rstrip("\n").split("\t") for l in f]
    return [dict(zip(data[0], r)) for r in data[1:]]
