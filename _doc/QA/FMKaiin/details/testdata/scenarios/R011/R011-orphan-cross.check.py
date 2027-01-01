# R011-orphan-cross の照らし。引落の帳票の総合計が、引落データの和（マスターに無い会員・会費の行を含む）と同じか。
# 会員ごとの書類（請求書・年間の明細書・会費月別内訳）は、会員 ID 1 の合計に、マスターに無い会費の 4,321 円が入っているか。
# 使い方: python -B R011-orphan-cross.check.py <作業フォルダー>
import os, re, sys
try:
    import pymupdf as fitz
except ImportError:
    import fitz
W = sys.argv[1]; out = os.path.join(W, "out"); ng = 0
def tsv(name):
    rows = [l.rstrip("\r\n").split("\t") for l in open(os.path.join(out, name), encoding="utf-8-sig") if l.strip()]
    return rows[-1]
cnt, total = [int(float(x)) for x in tsv("sum-1212.tsv")]
k1 = int(float(tsv("kaiin1-1212.tsv")[0]))
def num(s): return int(s.replace(",", ""))
def text(name): return "\n".join(p.get_text() for p in fitz.open(os.path.join(out, name)))
def check(ok, what):
    global ng
    print(("ok " if ok else "NG ") + what); ng += 0 if ok else 1
print(f"引落データ 2026/12: {cnt} 件・{total:,} 円。会員 ID 1: {k1:,} 円")
for r in ("r011", "r012", "r013", "r014", "r017"):
    t = text(r + ".pdf")
    # 総合計の欄は、見出しの前か後ろに読める（帳票で違う）ので、両方を拾う
    vals = [num(v) for v in re.findall(r"([\d,]+)\s*\n\s*【総合計】", t) + re.findall(r"【総合計】\s*\n\s*([\d,]+)", t)]
    check(total in vals, f"{r} の総合計 ＝ 引落データの和 {total:,}（読めた値 {vals}）")
    check("＊会費不明＊" in t or r == "r014", f"{r} に「＊会費不明＊」の行がある")
    if r in ("r011", "r012", "r014"):
        check("（会員マスタなし ID:9999）" in t, f"{r} に会員マスターに無い会員の行がある")
t = text("r012.pdf"); check(f"{cnt}件" in t, f"r012 の件数 ＝ {cnt} 件")
for r in ("r006", "r015"):
    t = text(r + ".pdf").split("\n")
    check("＊会費不明＊" in t and "4,321" in t, f"{r} に「＊会費不明＊」4,321 円の行がある")
t = text("r015.pdf"); check(f"{k1:,}" in t, f"r015 の会員 ID 1 の合計 ＝ {k1:,}")
t = text("r016.pdf"); check("＊会費不明＊" in t, "r016 に「＊会費不明＊」の行がある")
print("まとめ NG の数:", ng)
sys.exit(1 if ng else 0)
