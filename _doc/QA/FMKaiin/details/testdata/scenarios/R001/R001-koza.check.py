# R001-koza の出力（会員一覧表（銀行名）R002・会員情報 R001 の PDF）の口座の欄を照らす。使い方: python R001-koza.check.py <作業フォルダー>
#   期待値（正しい動き）:
#   ・口座番号が未登録の口座（会員 10002）に「0000000」と出さない（QA-012 の正しくは「空にする」）
#   ・銀行か支店がマスターに無い口座（会員 10003・10004）も、登録のある口座番号は出す（QA-009 の正しくは「登録のある値は出し、引けない銀行名・支店名だけを空にする」）
#     口座番号は、デモ用のデータの値（10003 は 1000003、10004 は 1000004）
#   Python には PyMuPDF が要る（../../tools/pdf_rep.py と同じ）
import os
import sys

import pymupdf

work = sys.argv[1]
ng = 0


def words(pdf):
    with pymupdf.open(pdf) as doc:
        return [w[4] for page in doc for w in page.get_text("words")]


def check(name, ok, detail):
    global ng
    if ok:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + detail)


for rep in ("koza-r002", "koza-r001"):
    pdf = os.path.join(work, "out", rep + ".pdf")
    if not os.path.exists(pdf):
        check(rep + " の PDF がある", False, "ある / 実際 無い")
        continue
    w = words(pdf)
    check(rep + " 未登録の口座番号に 0000000 と出さない（QA-012）", "0000000" not in w, "0 件 / 実際 %d 件" % w.count("0000000"))
    for code, no in (("10003", "1000003"), ("10004", "1000004")):
        check(rep + " マスターに無い銀行・支店の会員 %s の口座番号が出る（QA-009）" % code, no in w, "%s がある / 実際 無い" % no)

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
