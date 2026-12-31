# R005-addr の出力（医療機関一覧表の PDF）の住所を照らす。使い方: python R005-addr.check.py <作業フォルダー>
#   切れた字も文字としては取れるので、字の大きさと位置で見る。期待値の根拠は R005-addr.txt の先頭
#   行の位置は、同じ行の施設コードの字から決める（余白設定で動いた量に左右されない）
import os
import re
import sys

import pymupdf

HERE = os.path.dirname(os.path.abspath(__file__))
SIZE = 8.25                      # 設計した字の大きさ
LEFT, WIDTH = 6535 / 20, 3409 / 20   # 住所の欄（IryoKikan.rep の FldAdd。ポイント）
CODE_LEFT = (15 + 50) / 20       # 施設コードの字の左の端
CODE_MIDDLE = (275 - 30) / 2 / 20    # 施設コードの字の縦の中央（行の上の端から）
HEIGHT = (550 - 30) / 20         # 住所の欄の、字を置ける高さ
ASCENT = 220 / 256               # ＭＳ ゴシックの、字の上の端から基線まで
ng = 0


def check(name, ok, detail=""):
    global ng
    ng += 0 if ok else 1
    print(("ok " if ok else "NG ") + name + ("" if ok else " " + str(detail)))


def middle(s):
    return s["origin"][1] - s["size"] * (ASCENT - 0.5)


def close(a, b, slack=0.15):
    return abs(a - b) <= slack


# 住所は、シナリオの UPDATE から読む
rows = {}
with open(os.path.join(HERE, "R005-addr.txt"), encoding="utf-8") as f:
    for a, b, code in re.findall(r"IRK_Addr1 = (NULL|'[^']*'), IRK_Addr2 = (NULL|'[^']*') WHERE IRK_Code = (\d+)", f.read()):
        rows[code] = tuple("" if v == "NULL" else v[1:-1] for v in (a, b))

seen = {}
with pymupdf.open(os.path.join(sys.argv[1], "out", "r005-addr.pdf")) as doc:
    for page in doc:
        spans = [s for b in page.get_text("dict")["blocks"] for l in b.get("lines", []) for s in l["spans"] if s["text"].strip()]
        for c in [s for s in spans if s["text"].strip() in rows]:
            left, top = c["origin"][0] - CODE_LEFT, middle(c) - CODE_MIDDLE
            lines = {}
            for s in spans:
                if left + LEFT <= s["origin"][0] < left + LEFT + WIDTH and top - 1 <= middle(s) < top + 27.5:
                    lines.setdefault(round(s["origin"][1], 1), []).append(s)
            seen[c["text"].strip()] = [dict(text="".join(s["text"] for s in sorted(v, key=lambda s: s["origin"][0])).strip(), size=max(s["size"] for s in v),
                                            right=max(s["bbox"][2] for s in v) - left - LEFT, middle=middle(v[0]) - top)
                                       for _, v in sorted(lines.items())]


def wide(text):
    return sum(0.5 if ord(ch) < 0x100 or 0xFF61 <= ord(ch) <= 0xFF9F else 1 for ch in text) * SIZE > WIDTH - 5


for code, (a, b) in sorted(rows.items()):
    got = seen.get(code)
    if got is None:
        check(code + ": 行がある", False)
        continue
    name = "%s（上 %d 字・下 %d 字）: " % (code, len(a), len(b))
    norm = lambda s: re.sub(r"\s+", "", s)
    check(name + "字が全部ある", norm("".join(g["text"] for g in got)) == norm(a + b), [g["text"] for g in got])
    check(name + "欄の中に収まる", all(g["right"] <= WIDTH + 0.1 and g["middle"] - g["size"] / 2 >= -0.1 and g["middle"] + g["size"] / 2 <= HEIGHT + 0.1 for g in got),
          [(round(g["right"], 1), round(g["middle"], 1), round(g["size"], 2)) for g in got])
    if b:
        want = [(t, m) for t, m in ((a, HEIGHT / 2 - SIZE / 2), (b, HEIGHT / 2 + SIZE / 2)) if t]
        check(name + "段ごとに 1 行で、位置は 2 行を縦の中央に置いたときと同じ", len(got) == len(want) and all(close(g["middle"], m) for g, (_, m) in zip(got, want)),
              [(g["text"], round(g["middle"], 2)) for g in got])
        check(name + "幅に入らない段だけが小さい", len(got) == len(want) and all((g["size"] < SIZE - 0.1) if wide(t) else close(g["size"], SIZE, 0.05) for g, (t, _) in zip(got, want)),
              [round(g["size"], 2) for g in got])
    elif a:
        check(name + "縦の中央に出る", close(sum(g["middle"] for g in got) / len(got), HEIGHT / 2), [round(g["middle"], 2) for g in got])
        check(name + "字の大きさは、60 字までは変わらない", all(close(g["size"], 6 if len(a) > 60 else SIZE, 0.05) for g in got), [round(g["size"], 2) for g in got])

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
