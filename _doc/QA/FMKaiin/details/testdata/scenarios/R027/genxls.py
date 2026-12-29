# 年間の Excel（R027 予定通知書・R028 徴収明細書）のシナリオを作る。
# 使い方: python genxls.py <dump の out フォルダー> <組 demo|boundary|load> <年,年> [会員コードの絞り込み,…]
# 会員は「退会者を含める」を付けた一覧（会員コードの順）の位置で選ぶ。データの無い会員は「対象となるデータがありません」を受ける
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import g11lib as g  # noqa: E402

out, sett, years = sys.argv[1], sys.argv[2], [int(y) for y in sys.argv[3].split(",")]
only = set(int(x) for x in sys.argv[4].split(",")) if len(sys.argv) > 4 else None
db = g.Db(out)
members = sorted(db.kaiin, key=lambda r: int(r["CD_Kaiin"]))
name = "G11-xls-%s" % sett
L = ["# R027・R028 年間の Excel を、会員ごと・年ごとに出す（%s）。照らすのは %s.check.py" % (sett, name),
     "#   期待値は、シナリオの先頭で書き出した表から g11lib.py が計算する（同じ会費が 2 行の会員は、行ごとの支払方法が正しいとする。QA-002）",
     "#db qa-%s" % sett, "#timeout %d" % (600 + 25 * len(years) * 2 * (len(only) if only else len(members))), "wait-long FormLogin2 300"]
L += [x for x in open(os.path.join(HERE, "dumps.inc"), encoding="utf-8").read().split("\n") if x]
L += ["dump-sql out\\t_hikiotoshi.tsv SELECT ID_Hikiotoshi, ID_Kaiin, ID_Kaihi, Hiki_DateYM, Hiki_Cost, Hiki_Shiharai FROM t_hikiotoshi WHERE Hiki_DateYM >= #%d/01/01# AND Hiki_DateYM < #%d/01/01# ORDER BY ID_Hikiotoshi" % (min(years), max(years) + 1)]
L += ["login 1 mihon", "wait-long FormMain2 300", "click navKaiin", "click btnXlsNenkanChoshu", "wait FormOutExcelNenkanChoshu2", "set chkTaikai checked:true", "res"]
plan = []
for kind, rdo in (("yotei", "rdoYotei"), ("meisai", "rdoJisseki")):
    L.append("set %s checked:true" % rdo)
    for y in years:
        L += ["type iYear %d" % y, "press Tab", "expect-value iYear.Value.Year %d" % y]
        for i, k in enumerate(members):
            cd = int(k["CD_Kaiin"])
            if only is not None and cd not in only:
                continue
            has = db.yotei(k, y) if kind == "yotei" else db.meisai(k, y)
            L += ["set iKaiinFrom index:%d" % i, "expect-value iKaiinFrom.SelectedValue %s" % k["ID_Kaiin"], "tick", "key F11"]
            if has:
                f = "out\\%s-%d-%06d.xlsx" % (kind, y, cd)
                L += ["filedialog " + f, "sleep 800", "wait-long FormOutExcelNenkanChoshu2 300", "tick", "expect-file %s exists" % f]
                plan.append((kind, y, cd))
            else:
                L += ["msgbox OK 対象となるデータがありません", "wait FormOutExcelNenkanChoshu2"]
L += ["res", "key F12", "wait FormMain2"]
open(os.path.join(HERE, name + ".txt"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
print(name, len(plan), "files")
