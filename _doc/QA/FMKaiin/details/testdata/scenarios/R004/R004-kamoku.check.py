# R004-kamoku の出力（医療機関情報 R004 と医療機関一覧表 R005 の PDF）の診療科目を、DB の表と照らす。使い方: python R004-kamoku.check.py <作業フォルダー>
#   期待値（正しい動き）: 診療科マスタにある科目だけを、コードの順に、すき間なく、10 個まで出す（QA-182）
#   ・医療機関情報は「コード　名称」。「診療科目」に○のある科目は、後ろに「 *」が付く。残りの欄は空
#   ・医療機関一覧表は、「診療科目」に○のある科目のコードだけ。5 つめの後で改行する
#   期待値は、シナリオが書き出した out/*.tsv から作る。PDF の読み取りは ../../tools/pdf_rep.py（PyMuPDF が要る）
import io
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
import pdf_rep  # noqa: E402

work = sys.argv[1]
out = os.path.join(work, "out")
rep = os.path.join(work, "system", "report", "IryoKikan.rep")
norm = pdf_rep.norm
LIMIT = 10
ng = 0


def check(name, expect, actual):
    global ng
    if expect == actual:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + repr(expect) + " / 実際 " + repr(actual))


def table(name):
    with io.open(os.path.join(out, name), encoding="utf-8-sig") as f:
        rows = [s.rstrip("\r\n").split("\t") for s in f if s.strip("\r\n") != ""]
    return [dict(zip(rows[0], r)) for r in rows[1:]]


master = {r["ID_Shinryoka"]: (int(r["SRK_Code"]), r["SRK_Name"]) for r in table("master.tsv")}
links = table("link.tsv")
expect = {}
for r in table("irk.tsv"):
    mine = [(master[x["ID_Shinryoka"]], x["Chk_Shinryoka"] == "True") for x in links
            if x["ID_Iryokikan"] == r["ID_Iryokikan"] and x["ID_Shinryoka"] in master]
    mine.sort(key=lambda a: a[0][0])
    joho = ["%02d　%s%s" % (c, n, " *" if chk else "") for (c, n), chk in mine][:LIMIT]
    expect[r["IRK_Code"]] = ([norm(s) for s in joho] + [""] * (LIMIT - len(joho)), ["%02d" % c for (c, n), chk in mine if chk][:LIMIT])

for i in range(6):
    page = pdf_rep.read(os.path.join(out, "kamoku-joho-%d.pdf" % i), rep, "IryoKikan")[0]
    values = dict(page.fields)
    values.update(page.rows[0])
    code = norm(values["F_Code"])
    check("医療機関情報 %s の診療科目" % code, expect[code][0], [norm(values.get("F_Kamoku%d" % n, "")) for n in range(LIMIT)])

seen = 0
for page in pdf_rep.read(os.path.join(out, "kamoku-list.pdf"), rep, "IryoKikanList"):
    for row in page.rows:
        code = norm(row["FldShisetsuCode"])
        if code == "":
            continue
        seen += 1
        # 上の段と下の段の字は左からの位置でまとめて返るので、段の順ではなく、出ているコードの集まりで比べる
        check("医療機関一覧表 %s の診療科目" % code, sorted(expect[code][1]), sorted(row["FldKamoku0"].split()))
check("医療機関一覧表に出た医療機関の数", len(expect), seen)
print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
