# R001-qa111: 会員情報（10001）の PDF の異動情報の欄を読む。引数は作業フォルダー
#   7 件: 7 行とも出て、字は 5 ポイント以上（直す前は約 1.5 ポイント）
#   12 件: 字は 5 ポイント以上。先頭に「…」の行があり、いちばん新しい異動（令和08年11月05日）が残り、いちばん古い異動（平成27年04月01日）は省かれる
#   根拠: チェックリストの QA-111 の修正の記録（利用者が了解した動き）
import os, sys
import pymupdf

W = sys.argv[1]
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok

def ido_lines(pdf):
    """「異動情報」の見出しの下、左の列（x < 100。右の列のふりがなを除く）で、次の見出し「所属施設名」より上の行"""
    spans = []
    pg = pymupdf.open(pdf)[0]
    for b in pg.get_text("dict")["blocks"]:
        for l in b.get("lines", []):
            for s in l["spans"]:
                if s["text"].strip():
                    spans.append((s["bbox"][0], s["bbox"][1], s["size"], s["text"].strip()))
    top = [s for s in spans if s[3] == "異動情報"]
    bottom = [s for s in spans if s[3] == "所属施設名"]
    if not top or not bottom:
        return None
    return sorted([s for s in spans if s[0] < 100 and top[0][1] < s[1] < bottom[0][1] - 5], key=lambda s: s[1])

a = ido_lines(os.path.join(W, "out", "r001-ido7.pdf"))
ck("7 件: 欄が読める", a is not None, "")
if a:
    ck("7 件: 行の数", len(a) == 7, "期待 7 / 実際 %d" % len(a))
    ck("7 件: 字の大きさが 5 ポイント以上", all(s[2] >= 5 for s in a), "実際 %s" % sorted({round(s[2], 2) for s in a}))
    ck("7 件: 「…」が無い", not any(s[3] == "…" for s in a), "")
b = ido_lines(os.path.join(W, "out", "r001-ido12.pdf"))
ck("12 件: 欄が読める", b is not None, "")
if b:
    ck("12 件: 字の大きさが 5 ポイント以上", all(s[2] >= 5 for s in b), "実際 %s" % sorted({round(s[2], 2) for s in b}))
    ck("12 件: 先頭が「…」", b[0][3] == "…", "実際 " + b[0][3])
    ck("12 件: 最後がいちばん新しい異動", b[-1][3].startswith("令和08年11月05日"), "実際 " + b[-1][3])
    ck("12 件: いちばん古い異動は省かれる", not any(s[3].startswith("平成27年04月01日") for s in b), "")
sys.exit(1 if ng else 0)
