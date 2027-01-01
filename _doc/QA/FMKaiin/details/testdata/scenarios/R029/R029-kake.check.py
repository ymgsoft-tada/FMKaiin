# R029-kake: 振込先の登録が欠けた会費での総合振込（out\kake.xlsx）。引数は作業フォルダー
#   金額・合計・連番などは furi.py の check。銀行マスターに無い振込先の欄（QA-145）は、口座番号で行を探して見る。知らせの中身は driver.log から照らす
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
from furi import check
from fb import tsv, num
o = os.path.join(sys.argv[1], "out")
n, sh, R = check(os.path.join(o, "kake.xlsx"), "2026/12", None)
K = {num(r["CD_Kaihi"]): r for r in tsv(os.path.join(o, "kaihi.tsv"))}
# QA-145: 銀行か支店が銀行マスターに無い振込先は、銀行名・支店名を空欄で出す（銀行に渡すものなので、印も出さない）
def row(cd):
    no = K[cd]["Kaihi_BankKozaNo"]
    return [r for r in R if r["F"] is not None and str(r["F"]).strip() and int(float(r["F"])) == int(no)]
for cd in (40200, 40300, 41000):
    x = row(cd)
    got = [(r["C"] or "", r["D"] or "") for r in x]
    if x and all(g == ("", "") for g in got):
        print("ok  銀行名・支店名は空欄", cd)
    else:
        n += 1; print("NG 銀行マスターに無い振込先の銀行名・支店名（会費 %d） 期待 空欄 / 実際 %s" % (cd, got if x else "その口座番号の行が無い"))
# 知らせに並ぶ振込先。口座の登録が無い会費は入らない
log = open(os.path.join(sys.argv[1], "driver.log"), encoding="utf-8-sig").read()
shown = sorted({int(c) for c in re.findall(r"・(\d+) ", log)})
if shown == [40200, 40300, 41000]:
    print("ok  知らせに並ぶ会費", shown)
else:
    n += 1; print("NG 知らせに並ぶ会費 期待 [40200, 40300, 41000] / 実際", shown)
sys.exit(1 if n else 0)
