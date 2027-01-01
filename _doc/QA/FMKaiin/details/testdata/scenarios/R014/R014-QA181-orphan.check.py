# R014-QA181-orphan の出力（引落金額確認表の表と PDF、会員別引落明細表の表）を照らす。使い方: python R014-QA181-orphan.check.py <作業フォルダー>（Python には PyMuPDF が要る）
#   期待値は正しい動き（シナリオの先頭）
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "tools"))
import pdf_rep  # noqa: E402

work = sys.argv[1]
ng = 0
CASH = ("9999", "999", "0000000")
NONE = ("", "", "")


def check(name, ok, expect, actual):
    global ng
    if ok:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + repr(expect)[:900] + " / 実際 " + repr(actual)[:900])


def orphan(i):
    return "（会員マスタなし ID:%d）" % i


def tsv(name):
    with open(os.path.join(work, "out", name + ".tsv"), encoding="utf-8-sig") as f:
        d = [line.rstrip("\r\n").split("\t") for line in f]
    return [dict(zip(d[0], r)) for r in d[1:]]


def num(s):
    return int(float(s.replace(",", ""))) if s else None


# 会員マスターに無い会員の行（氏名の欄, 銀行・支店・口座番号, 金額）
O9998 = [(orphan(9998), NONE, 50), ("", NONE, 300)]
O9999 = [(orphan(9999), NONE, 5778), ("", CASH, 200)]
ONLY02 = [(orphan(9000), NONE, 1)]
for n in range(1, 18):
    # ID 9016 の 2 行めは、2 ページめの先頭なので、氏名をもう一度出す
    ONLY02 += [(orphan(9000 + n), NONE, 10 * n), (orphan(9016) if n == 16 else "", CASH, 1000 + n)]
MULTI = [(orphan(9000), NONE, 1)]
for n in range(1, 18):
    MULTI += [(orphan(9000 + n), NONE, 10 * n), ("", CASH, 1000 + n)]
MULTI += [(orphan(9997), NONE, 70), (orphan(9998), NONE, 50), ("", NONE, 300), (orphan(9999), NONE, 6778), ("", CASH, 200)]
MEMBER = [("010001", 1234), ("010002", 2000)]
CASES = {
    "k-01": (MEMBER, O9998 + O9999),
    "k-03": ([], [(orphan(9997), NONE, 70), (orphan(9999), NONE, 1000)]),
    "k-multi": (MEMBER, MULTI),
    "k-cash": (MEMBER[1:], [(orphan(9999), CASH, 200)]),
    "k-range": (MEMBER, []),
    "k-from": (MEMBER[1:], []),
    "k-02": ([], ONLY02),
}
total = {}
for name, (member, orphans) in CASES.items():
    try:
        rows = tsv(name)
    except OSError:
        check(name + ": 出力がある", False, "ある", "無い")
        continue
    data = [r for r in rows if r["F_ID_Kaiin"] not in ("", "-2")]
    tot = [r for r in rows if r["F_ID_Kaiin"] == "-2"]
    got = [(r["F_CD_Kaiin"], num(r["F_costHiki"])) for r in data[:len(member)]]
    check(name + ": 会員マスターにある会員の行（先に、コードの順）", got == member, member, got)
    got = [(r["F_Kaiin_Name"], (r["F_Kaiin_BankCode"], r["F_Kaiin_BankShitenCode"], r["F_Kaiin_BankKozaNo"]), num(r["F_costHiki"])) for r in data[len(member):]]
    if name == "k-multi":  # ページの先頭の行に出る氏名は k-02 で見るので、ここでは外して比べる
        got = [("" if r["F_Line"] == "0" and i > 0 and r["F_ID_Kaiin"] == data[len(member) + i - 1]["F_ID_Kaiin"] else g[0],) + g[1:] for i, (g, r) in enumerate(zip(got, data[len(member):]))]
    check(name + ": 会員マスターに無い会員の行（QA-181）", got == orphans, orphans, got)
    bad = [r for r in data[len(member):] if r["F_CD_Kaiin"] + r["F_Kaiin_BankName"] + r["F_Kaiin_BankShitenName"] + r["F_Kaiin_BankKozaType"] + r["F_Kaiin_BankKozaNameKana"] != ""]
    check(name + ": 会員マスターに無い会員のコード・銀行名・支店名・口座区分・名義は空", bad == [], [], bad)
    want = (len(member) + len(orphans), sum(r[1] for r in member) + sum(r[2] for r in orphans))
    got = [(num(r["F_Kaiin_BankKozaNo"].replace("件", "")), num(r["F_costHiki"])) for r in tot]
    check(name + ": 総合計の件数と金額（QA-181）", got == [want], [want], got)
    total[name] = got[0][1] if got else None

    # PDF にも同じ行が出て、氏名が欄に収まっている
    pages = pdf_rep.read(os.path.join(work, "out", name + ".pdf"), os.path.join(work, "system", "report", "Hikiotoshi.rep"), "14_HikiotoshiKakunin")
    names = [pdf_rep.norm(r.get("FldKaiinName", "")) for p in pages for r in p.rows]
    want = [pdf_rep.norm(r["F_Kaiin_Name"]) for r in rows]
    check(name + ": PDF の氏名の欄が、表と同じ", [x for x in names if x] == [x for x in want if x], [x for x in want if x], [x for x in names if x])
    check(name + ": PDF の欄からはみ出した字が無い", not any(p.outside for p in pages), [], [p.outside for p in pages])
    check(name + ": ページの先頭の行に氏名がある", all(pdf_rep.norm(p.rows[0].get("FldKaiinName", "")) != "" or "総合計" in "".join(p.rows[0].values()) for p in pages), "ある", "無いページがある")

for k, m in (("k-01", "m-01"), ("k-02", "m-02"), ("k-multi", "m-multi")):
    rows = [r for r in tsv(m) if re.search("総合計|総計", r["F_Ikai_Name"])]
    got = [num(r["F_costHiki"]) for r in rows]
    check("%s の総合計が、会員別引落明細表（%s）と同じ（INV-20）" % (k, m), len(got) == 1 and got[0] == total.get(k), got, total.get(k))

print("まとめ NG の数: %d" % ng)
sys.exit(1 if ng else 0)
