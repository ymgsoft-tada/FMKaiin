# R001-koza の出力（会員一覧表（銀行名）R002・会員情報 R001 の PDF）の口座の欄を照らす。使い方: python R001-koza.check.py <作業フォルダー>
#   期待値（正しい動き）:
#   ・口座番号が未登録の口座（会員 10002）に「0000000」と出さない（QA-012 の正しくは「空にする」）。支店コードが未登録の口座（会員 10006）に「000」と出さない
#   ・銀行か支店がマスターに無い口座（会員 10003・10004）も、登録のある口座番号は出し、引けない銀行名・支店名には印を出す（QA-009）。印は、支店が 10003・10004 の 2 件、銀行が 10004 の 1 件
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
    check(rep + " 未登録の支店コード（会員 10006）に 000 と出さない（QA-012）", "000" not in w, "0 件 / 実際 %d 件" % w.count("000"))
    for code, no in (("10003", "1000003"), ("10004", "1000004")):
        check(rep + " マスターに無い銀行・支店の会員 %s の口座番号が出る（QA-009）" % code, no in w, "%s がある / 実際 無い" % no)
    for mark, want in (("＊銀行不明＊", 1), ("＊支店不明＊", 2)):
        got = sum(x.count(mark) for x in w)
        check(rep + " マスターに無い銀行・支店の印「%s」の数（QA-009）" % mark, got == want, "%d 件 / 実際 %d 件" % (want, got))

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
