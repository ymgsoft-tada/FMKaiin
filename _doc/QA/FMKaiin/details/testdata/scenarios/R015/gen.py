"""R015〜R017 の台本の、帳票を 1 つ出す部分を作る部品。gen.py の関数を、シナリオごとの mk-*.py から呼ぶ。"""

KAIIN_SQL = "SELECT MAX(CD_Kaiin) FROM (SELECT TOP {n} CD_Kaiin FROM t_kaiin ORDER BY CD_Kaiin)"


def kaiin(field, idx):
    if idx is None:
        return ["set %s index:-1" % field]
    return ["set %s index:%d" % (field, idx), "show-sql " + KAIIN_SQL.format(n=idx + 1), "show-value %s.Text" % field]


def combo(field, idx):
    if idx is None:
        return ["set %s index:-1" % field]
    return ["set %s index:%d" % (field, idx), "show-value %s.Text" % field]


def out(name, form, nodata=False):
    if nodata:
        return ["key F9", "msgbox OK 出力するデータがありません", "wait " + form]
    return ["key F9", "wait-long FormReportPreview2 180", "show-value repInfo.MaxPage", "click btnSave",
            "filedialog out\\%s.pdf" % name, "wait-long FormReportPreview2 300", "close", "wait " + form]


def seikyu(name, ym, kf=None, kt=None, sf=None, st=None, nodata=False):
    r = ["", "# " + name, "set iTaishoYM " + ym]
    r += kaiin("iKaiinFrom", kf) + kaiin("iKaiinTo", kt) + combo("iShiharaiFrom", sf) + combo("iShiharaiTo", st)
    return r + out(name, "FormOutSeikyuMinyukin2", nodata)


def choshu(name, y, kf=None, kt=None, zf=None, zt=None, irf=None, irt=None, nodata=False):
    r = ["", "# " + name, "set iTaishoYear " + y]
    r += kaiin("iKaiinFrom", kf) + kaiin("iKaiinTo", kt) + combo("iZaisekiFrom", zf) + combo("iZaisekiTo", zt)
    r += combo("iIryoFrom", irf) + combo("iIryoTo", irt)
    return r + out(name, "FormOutChosyuMeisaiYear2", nodata)


def koza(name, ym, ymto=None, nodata=False):
    r = ["", "# " + name]
    if ymto:
        r += ["set rdoFukusu checked:true", "set iTaishoYM " + ym, "set iTaishoYMTo " + ymto]
    else:
        r += ["set rdoTangetsu checked:true", "set iTaishoYM " + ym]
    return r + out(name, "FormOutHikiotoshiKozaShukei2", nodata)


def open_form(btn, form):
    return ["", "key F12", "wait FormMain2", "click " + btn, "wait " + form]


def create_month(ym):
    """引落データの画面で、その月を作る（作成の確認に「はい」）。"""
    return ["", "# 引落データを作る " + ym, "click btnHikiotoshi", "wait FormHikiotoshi2", "set iDateYM " + ym,
            "wait FormHikiotoshi2", "key F5", "msgbox Yes", "msgbox OK", "wait FormHikiotoshi2",
            "show-value iTotalCount.Value", "show-value iTotalCost.Value", "key F12", "wait FormMain2"]


def write(path, head, body):
    with open(path, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(head + body) + "\n")
