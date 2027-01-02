# R010-amount の出力を確かめる。使い方: python R010-amount.check.py <作業フォルダー>（PyMuPDF の入った Python）
# 金額・合計は、R006・R015 の部品で DB と比べる。ここで足すのは、字の大きさと、欄からはみ出さないこと
import os
import re
import sys

import pymupdf

HERE = os.path.dirname(os.path.abspath(__file__))
for n in ("R006", "R015"):
    sys.path.insert(0, os.path.join(HERE, "..", n))
import r006_check  # noqa: E402
import r015_check  # noqa: E402

DESIGN = 8.25     # 金額の欄の字の大きさ（.rep）
MONTH = 27.0      # 月の欄の内側の幅（ポイント）
TOTAL = {"r010": 40.5, "r016": 43.0}  # 行の合計の欄


def amount_size(c, work, name):
    """明細と【合計】の金額が、1 行に並んでいて、字の大きさが「入るならそのまま、入らなければ入る大きさ」か。"""
    bad, seen = [], {}
    with pymupdf.open(os.path.join(work, "out", name + ".pdf")) as d:
        for no, p in enumerate(d, 1):
            spans = [s for b in p.get_text("dict")["blocks"] for ln in b.get("lines", []) for s in ln["spans"]]
            for s in spans:
                t = s["text"].strip()
                if "ゴシック" not in s["font"] and "Gothic" not in s["font"]:
                    continue
                if not re.search(r"\d", t) or not re.fullmatch(r"[-\d,…]+", t) or s["bbox"][0] < 154:
                    continue
                if not re.fullmatch(r"-?\d{1,3}(,\d{3})*", t):
                    bad.append((no, "途中で切れた金額", t))
                    continue
                room = TOTAL[name[:4]] if s["bbox"][2] > 529 else MONTH  # 右寄せなので、字の右端で欄を見分ける
                half = len(t) * 0.5
                want = DESIGN if half * DESIGN <= room else room / half
                if abs(s["size"] - want) > 0.05:
                    bad.append((no, "字の大きさ", t, round(s["size"], 2), round(want, 2)))
                seen.setdefault(len(t), set()).add(round(s["size"], 2))
    c.check(name + ": 金額が 1 行で、入る金額の字の大きさは変わらず、入らない金額だけが小さい", [], bad[:20])
    print("info %s: 字数ごとの字の大きさ %s" % (name, {k: sorted(v) for k, v in sorted(seen.items())}))


work = sys.argv[1]
c = r006_check.Checker(work, "boundary")
c.all_pdfs("r010-")
for n in ("r010-a2001", "r010-a2004"):
    amount_size(c, work, n)
x = r015_check.Ctx(work, "boundary")
x.choshu("r016-a2020")
c.check_wrap("r016-a2020")
amount_size(c, work, "r016-a2020")
ng = x.finish()
c.finish()
sys.exit(1 if ng or c.ng else 0)
