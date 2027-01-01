# R004-heisetsu-match の出力（医療機関情報 R004 と会員情報 R001 の PDF）の併設施設の欄を照らす。使い方: python R004-heisetsu-match.check.py <作業フォルダー>
#   期待値は正しい動き（シナリオの先頭）。会員情報の併設施設は 1 行の欄なので、長い名称は帳票の部品が末尾を「…」にする（QA-111 の決まり）。2 つの帳票は「…」の前までを比べる
#   PDF の読み取りは ../../tools/pdf_rep.py（PyMuPDF が要る）
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
import pdf_rep  # noqa: E402
import pymupdf  # noqa: E402

work = sys.argv[1]
report = os.path.join(work, "system", "report")
ng = 0
BASE = "長い併設施設の名称の例"
LONG60 = (BASE * 6)[:60]
LONG255 = (BASE * 30)[:254] + "終"
EXPECT = {
    "20001": "介護施設　その他",
    "20002": "介護施設",
    "20003": "その他",
    "20004": "",
    "20005": "その他：" + LONG60,
    "20006": "介護施設　その他：" + LONG255,
}


def check(name, ok, expect, actual):
    global ng
    if ok:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + repr(expect) + " / 実際 " + repr(actual))


def read(pdf, rep, name):
    res = []
    for p in pdf_rep.read(os.path.join(work, "out", pdf), os.path.join(report, rep), name):
        v = dict(p.fields)
        v.update(p.rows[0] if p.rows else {})
        res.append(({k: pdf_rep.norm(x) for k, x in v.items()}, p.outside))
    return res


joho = {}
for i in range(6):
    for v, outside in read("r004-%d.pdf" % i, "IryoKikan.rep", "IryoKikan"):
        joho[v.get("F_Code", "")] = v
        check("医療機関情報 %s: 併設施設が欄からはみ出さない" % v.get("F_Code"), not [o for o in outside if o[0] == "F_Heisetsu"], [], outside)


def beside(words, label):
    """会員情報の、見出し（label）と同じ段の、右の欄の文字。右の半分に別の見出しがある段では使わない。"""
    w = [x for x in words if x[4] == label][0]
    mid = (w[1] + w[3]) / 2
    return "".join(x[4] for x in sorted(words) if x[0] > w[2] and x[1] < mid < x[3])


# 会員情報は、欄の位置が pdf_rep の見込みとずれるので、見出しの右の文字を読む
kaiin = {}
with pymupdf.open(os.path.join(work, "out", "r001.pdf")) as doc:
    for page in doc:
        words = page.get_text("words")
        for name in [v["F_Name"] for v in joho.values() if v["F_Name"] in [pdf_rep.norm(x[4]) for x in words]]:
            kaiin.setdefault(name, pdf_rep.norm(beside(words, "併設施設")))

for code, want in EXPECT.items():
    v = joho.get(code)
    check("医療機関 %s の医療機関情報の PDF がある" % code, v is not None, "ある", "無い（%s）" % ",".join(sorted(joho)))
    if v is None:
        continue
    a = v.get("F_Heisetsu", "")
    check("医療機関情報 %s の併設施設（QA-113）" % code, a == pdf_rep.norm(want), pdf_rep.norm(want), a)
    b = kaiin.get(v.get("F_Name", ""))
    check("会員情報に、%s の施設の会員がいる" % code, b is not None, "いる", "いない")
    same = b is not None and (a == b or (b.endswith("…") and a.startswith(b[:-1])))
    check("%s の併設施設が、医療機関情報と会員情報で同じ（QA-113）" % code, same, a, b)

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
