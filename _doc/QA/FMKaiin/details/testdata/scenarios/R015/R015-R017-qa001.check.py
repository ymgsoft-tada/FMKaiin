# R015-R017-qa001 の出力を確かめる（期待値は正しい動き。台帳 QA-001 の「正しくは」と testdata/expected/demo）。使い方: python R015-R017-qa001.check.py <作業フォルダー>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r015_lib as g  # noqa: E402

ng = g.Ng()
w = sys.argv[1]
pdf = lambda n: os.path.join(w, "out", n + ".pdf")
month = {r["月度"]: int(r["合計"]) for r in g.expected("demo", "hikiotoshi_month")}
total = lambda n: [r[10] for r in g.read_koza(pdf(n))[0] if r[1] == "total"][0]
ng.check("F030 複数月の開始で年を打ち間違えて直した 2026/10～12 の総合計（QA-001）", month["2026/10"] + month["2026/11"] + month["2026/12"], total("q-k-from-typo"))
ng.check("F030 複数月の終了で年を打ち間違えて直した 2026/10～12 の総合計", month["2026/10"] + month["2026/11"] + month["2026/12"], total("q-k-to-typo"))
ys = g.read_choshu(pdf("q-y-typo"))
ng.check("F029 年を打ち間違えて直した 2026 年分: 年の表示", {"2026年分"}, {d.get("year") for d in ys})
# 2027/01 を打ち間違えて作り、作り直した後（二重に数えない。QA-001）
ng.check("R017 2027/01 単月（二重の後）", month["2027/01"], total("q-k-0101-double"))
ng.check("R017 2027/01～02（二重の後。2027/01/31 の行を数えない）", month["2027/01"], total("q-k-0102-double"))
ng.check("R017 2026/12～2027/01（二重の後）", month["2026/12"] + month["2027/01"], total("q-k-1201-double"))
s = {int(d["code"]): d["total"] for d in g.read_seikyu(pdf("q-s-0101-double"))}
e = {int(r["会員コード"]): int(r["合計"]) for r in g.expected("demo", "hikiotoshi_kaiin") if r["月度"] == "2027/01"}
ng.check("R015 2027/01（二重の後）の会員ごとの合計", e, s)
y = {}
for d in g.read_choshu(pdf("q-y-2027-double")):
    y[int(d["code"])] = y.get(int(d["code"]), 0) + (d.get("totaldisp") or 0) if d["page"] in ("", "1/2", "1/3") else y.get(int(d["code"]), 0)
ng.check("R016 2027 年分（二重の後）の会員ごとの総額 ＝ 2027/01 の引落", e, y)
sys.exit(1 if ng.finish() else 0)
