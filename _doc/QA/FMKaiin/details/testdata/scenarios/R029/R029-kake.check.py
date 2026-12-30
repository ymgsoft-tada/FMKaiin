# R029-kake: 振込先の登録が欠けた会費での総合振込（out\kake.xlsx）。引数は作業フォルダー
#   金額・合計・連番などは furi.py の check。分かっている銀行名とコードを出すこと（QA-145）は、口座番号で行を探して見る
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
from furi import check
from fb import tsv, num
o = os.path.join(sys.argv[1], "out")
n, sh, R = check(os.path.join(o, "kake.xlsx"), "2026/12", None)
K = {num(r["CD_Kaihi"]): r for r in tsv(os.path.join(o, "kaihi.tsv"))}
B = {}
for r in tsv(os.path.join(o, "bank.tsv")):
    B.setdefault(num(r["BCD_Code"]), r["BCD_Name"])
def row(cd):
    no = K[cd]["Kaihi_BankKozaNo"]
    x = [r for r in R if r["F"] is not None and str(r["F"]).strip() and int(float(r["F"])) == int(no)]
    return " ".join(str(r[c] or "") for r in x for c in "CDE"), len(x)
for cd, want, what in [(40300, B.get(num(K[40300]["Kaihi_BankCode"]), "?"), "支店だけ未登録の振込先に銀行名"), (40200, "7777", "マスターに無い銀行の振込先に銀行コード")]:
    text, cnt = row(cd)
    if cnt and want in text:
        print("ok ", what, cd, want)
    else:
        n += 1; print("NG %s（会費 %d） 期待 「%s」を含む / 実際 %s" % (what, cd, want, repr(text) if cnt else "その口座番号の行が無い"))
sys.exit(1 if n else 0)
