# R004-iryo の出力（医療機関情報 R004 の PDF）の併設施設・組名・開設主体の欄を照らす。使い方: python R004-iryo.check.py <作業フォルダー>
#   期待値（正しい動き。2026-12-29 の回の reports/R004.md の「正しくは」）:
#   ・併設施設は、会員情報（R001）と同じく、チェックのとおりに「介護施設」「その他：名称」を出す（QA-113）。その他の名称は、その他がオンのときだけ
#   ・組コードが 0・開設主体が空の医療機関（20005）は、組名と開設主体を空にする（QA-114）
#   医療機関ごとの値は、シナリオの sql で書き換えた値と、デモ用のデータの 20006（介護施設とその他がオン、名称「訪問看護」）
#   医療機関情報の PDF は、欄の医療機関コードで見分ける（シナリオの index と医療機関の並びに頼らない）
#   R005（QA-116 の住所の切れ）と R001 の PDF は、切れた字も文字としては取れることがあるので、ここでは照らさない（絵で見る）
#   PDF の読み取りは ../../tools/pdf_rep.py（PyMuPDF が要る）
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
import pdf_rep  # noqa: E402

work = sys.argv[1]
rep = os.path.join(work, "system", "report", "IryoKikan.rep")
norm = pdf_rep.norm
ng = 0

EXPECT = {
    "20002": {"F_Heisetsu": "その他：訪問看護"},
    "20003": {"F_Heisetsu": ""},
    "20004": {"F_Heisetsu": "その他"},
    "20005": {"F_Kumimei": "", "F_Kaisetsu": ""},
    "20006": {"F_Heisetsu": "介護施設　その他：訪問看護"},
}
LABEL = {"F_Heisetsu": "併設施設（QA-113）", "F_Kumimei": "組名（QA-114）", "F_Kaisetsu": "開設主体（QA-114）"}


def check(name, ok, expect, actual):
    global ng
    if ok:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + expect + " / 実際 " + actual)


seen = {}
for i in range(6):
    pdf = os.path.join(work, "out", "iryo-r004-%d.pdf" % i)
    if not os.path.exists(pdf):
        check("iryo-r004-%d の PDF がある" % i, False, "ある", "無い")
        continue
    pages = pdf_rep.read(pdf, rep, "IryoKikan")
    p = pages[0] if pages else None
    row = p.rows[0] if p and p.rows else {}
    values = dict(p.fields) if p else {}
    values.update(row)
    get = (lambda v: lambda f: norm(v.get(f, "")))(values)
    seen[get("F_Code")] = get

for code, exp in EXPECT.items():
    get = seen.get(code)
    check("医療機関 %s の医療機関情報の PDF がある" % code, get is not None, "ある", "無い（出した PDF のコード: %s）" % ",".join(sorted(seen)))
    if get is None:
        continue
    for f, v in exp.items():
        a = get(f)
        check("医療機関 %s の %s" % (code, LABEL[f]), a == norm(v), repr(v), repr(a))

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
