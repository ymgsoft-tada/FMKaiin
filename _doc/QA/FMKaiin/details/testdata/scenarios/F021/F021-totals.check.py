"""F021-totals: 編集して登録した後の、画面・帳票・FB・総合振込の額を、編集前の期待値（expected/demo）に編集の分を足した額と比べる。"""
import csv, os, re, sys, zipfile
import xml.etree.ElementTree as ET
QA = os.environ.get("QA_DETAILS") or os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..")
work, ng = sys.argv[1], 0
def ck(label, e, a):
    global ng
    ng += e != a
    print("ok " + label if e == a else "NG %s : 期待 %r / 実際 %r" % (label, e, a))
def tsv(n):
    x = [l.split("\t") for l in open(os.path.join(work, "out", n), encoding="utf-8").read().split("\n") if l]
    return [dict(zip(x[0], r)) for r in x[1:]]
N = lambda s: int(float(s or 0))
K = ["口座①", "口座②", "口座③", "現金"]
exp = {int(r["会員コード"]): {k: int(r[k]) for k in K} for r in csv.DictReader(open(os.path.join(QA, "testdata/expected/demo/hikiotoshi_kaiin.csv"), encoding="utf-8-sig")) if r["月度"] == "2026/12"}
for cd, k, d in [(10001, "口座①", 12345 - 10500 - 2000), (10001, "現金", 2500), (10002, "口座①", 500), (10003, "口座①", -60500), (10005, "口座①", -10500 - 8650 * 2), (10012, "口座②", 1234567)]:
    exp[cd][k] += d
per = {c: sum(v.values()) for c, v in exp.items()}
total = sum(per.values())
ck("画面の一覧の会員ごとの額", per, {int(r["CD_Kaiin"]): N(r["F_Hiki_CostTotal"]) for r in tsv("grid.tsv")})
cur, got = None, {}
for r in tsv("kaiinmeisai.tsv"):
    if r["F_CD_Ikai"] not in ("", "0"):
        if N(r["F_CD_Kaiin"]): cur = N(r["F_CD_Kaiin"])
        got[cur] = got.get(cur, 0) + N(r["F_costHiki"])
ck("会員別引落明細表の会員ごとの和", per, got)
cur, got = None, {}
for r in tsv("ikaimeisai.tsv"):  # 同じ会員・会費の 2 行めは、会員コードと氏名が空で出る
    if r["F_CD_Kaiin"]: cur = N(r["F_CD_Kaiin"])
    if r["F_DateYMHiki"].endswith("月"): got[cur] = got.get(cur, 0) + N(r["F_costHiki"])
ck("医会別明細表の会員ごとの和", per, got)
s = [r for r in tsv("ikaishukei.tsv")]
ck("医会別集計表の合計", total, sum(N(r["F_costHiki"]) for r in s if r["F_CD_Kaihi"]))
s = tsv("kozashukei.tsv")
ck("口座別集計表の合計", total, sum(N(r["F_costHiki"]) for r in s if r["F_Kaihi_BankCode"] or (r["F_Kaihi_Name"] and "計" not in r["F_Kaihi_Name"])))
cur, got = None, {}
for r in tsv("kakunin.tsv"):
    if r["F_CD_Kaiin"]: cur = N(r["F_CD_Kaiin"])
    if "総合計" in "".join(r.values()) or N(r["F_ID_Kaiin"]) <= 0: continue  # 総合計の行
    got.setdefault(cur, []).append(N(r["F_costHiki"]))
z = lambda xs: [x for x in xs if x]
ck("確認表の会員 × 支払方法の額", {c: z(v.values()) for c, v in exp.items()}, {c: z(v) for c, v in got.items()})
recs = [x.decode("cp932") for x in open(os.path.join(work, "out", "fb.txt"), "rb").read().split(b"\r\n") if x]
fb = [(int(x[91:111]), int(x[80:90])) for x in recs if x[0] == "2"]
want = [(c, v[k]) for c, v in sorted(exp.items()) for k in K[:3] if v[k] > 0]
ck("FB の明細（0 円以下は外れる）", want, fb)
t = [x for x in recs if x[0] == "8"][0]
ck("FB のトレーラー", (len(want), sum(x[1] for x in want)), (int(t[1:7]), int(t[7:19])))
ns = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
z = zipfile.ZipFile(os.path.join(work, "out", "furikomi.xlsx"))
cell = {c.get("r"): c.findtext(ns + "v") for c in ET.fromstring(z.read("xl/worksheets/sheet1.xml")).iter(ns + "c")}
i, s = 4, 0
while cell.get("B%d" % i): s += N(cell["I%d" % i]); i += 1
ck("総合振込の合計 ＝ 口座①〜③の全行（マイナスも足す。QA-034）", sum(v[k] for v in exp.values() for k in K[:3]), s)
sys.exit(1 if ng else 0)
