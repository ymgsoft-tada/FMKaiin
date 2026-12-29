# 年間の Excel の照合の本体。<組>.check.py から呼ぶ: chkxls.run(作業フォルダー, 組)
import datetime
import glob
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import g11lib as g  # noqa: E402


def run(work, sett, hiki_file="t_hikiotoshi.tsv", csv_check=True, quiet=True):
    out = os.path.join(work, "out")
    db = g.Db(out, hiki_file)
    ck = g.Ck(quiet=quiet)
    today = datetime.date.today()
    eyotei = {(int(r["年"]), int(r["会員コード"])): int(r["Excelの年額"]) for r in g.expected_csv(sett, "yotei_year.csv")} if csv_check else {}
    echoshu = {}
    if csv_check:
        for r in g.expected_csv(sett, "choshu_year.csv"):
            echoshu[(int(r["年"]), int(r["会員コード"]), int(r["支払方法"]))] = int(r["合計"])
    files = sorted(glob.glob(os.path.join(out, "*-*-*.xlsx")))
    print("ファイル", len(files))
    for f in files:
        m = re.match(r"(yotei|meisai)-(\d{4})-(\d{6})", os.path.basename(f))
        if not m:
            continue
        kind, year, cd = m.group(1), int(m.group(2)), int(m.group(3))
        k = db.by_cd[cd]
        label = "%s %d %06d" % (kind, year, cd)
        try:
            book = g.xls_load(f)
        except Exception as e:  # noqa: BLE001
            ck.check(label + " Excel で開ける", True, str(e))
            continue
        if kind == "yotei":
            det = db.yotei(k, year)
            ck.check(label + " シート名", ["%06d" % cd], book.names())
            tot = g.check_nenkan(ck, label, book.sheets[0], kind, k, db, year, det, today)
            if (year, cd) in eyotei:
                ck.check(label + " 年額 = 期待値 yotei_year の Excel の年額", eyotei[(year, cd)], tot)
        else:
            sheets = db.meisai(k, year)
            names = [("%06d_現金" % cd) if s == 9 else ("%06d_%d" % (cd, s)) for s in sheets]
            ck.check(label + " シート名", names, book.names())
            for s, sh in zip(sheets, book.sheets):
                tot = g.check_nenkan(ck, label + " 支払%d" % s, sh, kind, k, db, year, sheets[s], today, s)
                if (year, cd, s) in echoshu:
                    ck.check(label + " 支払%d 合計 = 期待値 choshu_year" % s, echoshu[(year, cd, s)], tot)
    return ck
