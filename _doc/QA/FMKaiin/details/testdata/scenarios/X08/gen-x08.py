# X08 の、今日をずらして流すシナリオを作る（担当 XB、2026-12-30-2 の回）。使い方: python gen-x08.py <出力のフォルダー> <R016-2019.txt>
#   X08-at-<yyyymmdd>.txt: fake-now でその日にして、今日で決まる画面の初めの値を、cross/X08.md の表の式で求めた値と比べる
#   X08-r016-at-<yyyymmdd>.txt: 改元の年の年間会費徴収明細書を、対象年を打たずに（初めの値＝今日のまま）出す。照らすのは X08-r016-at.check.py
import datetime as dt
import os
import sys

out = sys.argv[1]
r016 = sys.argv[2]

def shoribi(y, m):
    y2, m2 = (y + 1, 1) if m == 12 else (y, m + 1)
    d = dt.date(y2, m2, 15)
    if d.weekday() == 5:
        d += dt.timedelta(days=2)
    elif d.weekday() == 6:
        d += dt.timedelta(days=1)
    return d

def ymd(d):
    return d.strftime("%Y/%m/%d")

DATES = ["2027/01/31", "2027/03/31", "2027/12/31", "2028/02/29", "2019/04/30", "2019/05/01"]

YM_FORMS = [
    ("navHikiotoshi", "btnRepHikiotoshiKakunin", "FormOutHikiotoshiKakunin2", "iTaishoYM"),
    ("navHikiotoshi", "btnRepHikiMeisai", "FormOutHikiotoshiKaiinMeisai2", "iTaishoYM"),
    ("navHikiotoshi", "btnRepHikiIkaiMeisai", "FormOutHikiotoshiIkaiMeisai2", "iTaishoYM"),
    ("navHikiotoshi", "btnRepHikiIkaiShukei", "FormOutHikiotoshiIkaiShukei2", "iTaishoYM"),
    ("navHikiotoshi", "btnRepHikiKozaShukei", "FormOutHikiotoshiKozaShukei2", "iTaishoYM"),
    ("navHikiotoshi", "btnRepSeikyuMinyukin", "FormOutSeikyuMinyukin2", "iTaishoYM"),
    ("navKaiin", "btnRepKaihiUchiwakeMonth", "FormOutKaihiUchiwakeMonth2", "iTaishoYM"),
    ("navKaiin", "btnRepKaihiYoteiYear", "FormOutKaihiYoteiYear2", "iTaishoYM"),
    ("navKaiin", "btnXlsNenkanChoshu", "FormOutExcelNenkanChoshu2", "iYear"),
]

for s in DATES:
    t = dt.datetime.strptime(s, "%Y/%m/%d")
    first = ymd(t.replace(day=1))
    L = []
    a = L.append
    a("# X08-at-%s 今日を %s 10:00 にずらして（fake-now）、今日で決まる画面の初めの値を、cross/X08.md の表の式の値と比べる（gen-x08.py で作る）" % (t.strftime("%Y%m%d"), s))
    a("#   期待値: 年月の欄は今日の月の 1 日、FB の引落日は今月の 25 日、処理日は翌月 15 日（土日は次の月曜）、年会費内訳書は今年の 12/31、年間会費徴収明細書は今日")
    a("#   市民病院会費の期がいつもⅠ期、年が暦の年なのは、いまの動きを期待にしてある（QA-079 は要確認）")
    a("#qa QA-079 QA-134 QA-085")
    a("#spec-open QA-079")
    a("#db qa-demo")
    a("#timeout 900")
    a("wait FormLogin2")
    a("fake-now %s 10:00:00" % s)
    a("culture")
    a("login 1 mihon")
    a("wait-long FormMain2 120")
    a("click navHikiotoshi")
    a("click btnHikiotoshi")
    a("wait FormHikiotoshi2")
    a("must expect-value iDateYM.Value %s" % first)
    a("show-text iDateYM")
    a("key F12")
    a("wait FormMain2")
    a("click btnCreateBankFile")
    a("wait FormCreateBankFile2")
    a("must expect-value iDateYM.Value %s" % first)
    a("must expect-value iDate.Value %s" % ymd(t.replace(day=25)))
    a("key F12")
    a("wait FormMain2")
    for btn, form in (("btnXlsFurikomi", "FormOutExcelFurikomi2"), ("btnXlsFurikomiIrai", "FormOutExcelFurikomiIrai2"), ("btnXlsNofusho", "FormOutExcelNofusho2")):
        a("click %s" % btn)
        a("wait %s" % form)
        a("must expect-value iDateYM.Value %s" % first)
        a("must expect-value iDate.Value %s" % ymd(shoribi(t.year, t.month)))
        a("key F12")
        a("wait FormMain2")
    a("click btnRepChosyuMeisaiYear")
    a("wait FormOutChosyuMeisaiYear2")
    a("show-value iTaishoYear.Value")
    a("show-text iTaishoYear")
    a("must expect-value iTaishoYear.Value.Year %d" % t.year)
    a("must expect-value iTaishoYear.Value.Month %d" % t.month)
    a("must expect-value iTaishoYear.Value.Day %d" % t.day)
    # 年の形で打つと 1 月 1 日（PeriodEdge の始まり）。うるう日の今日に前の年を打っても 2/28 にならない（前の QA-001 の起き方）
    a("type iTaishoYear %d" % (t.year - 1))
    a("press Tab")
    a("must expect-value iTaishoYear.Value.Year %d" % (t.year - 1))
    a("must expect-value iTaishoYear.Value.Month 1")
    a("must expect-value iTaishoYear.Value.Day 1")
    a("key F12")
    a("wait FormMain2")
    for nav, btn, form, ctl in YM_FORMS:
        a("click %s" % nav)
        a("click %s" % btn)
        a("wait %s" % form)
        a("must expect-value %s.Value %s" % (ctl, first))
        a("key F12")
        a("wait FormMain2")
    a("click navKaiin")
    a("click btnRepKaihiUchiwakeYear")
    a("wait FormOutKaihiUchiwakeYear2")
    a("show-text iTaishoYear")
    a("must expect-value iTaishoYear.Value.Year %d" % t.year)
    a("must expect-value iTaishoYear.Value.Month 12")
    a("must expect-value iTaishoYear.Value.Day 31")
    a("type iTaishoYear %d" % (t.year - 1))
    a("press Tab")
    a("must expect-value iTaishoYear.Value.Year %d" % (t.year - 1))
    a("must expect-value iTaishoYear.Value.Month 12")
    a("must expect-value iTaishoYear.Value.Day 31")
    a("key F12")
    a("wait FormMain2")
    a("click btnXlsShiminByoin")
    a("wait FormOutExcelShimingyoinKaihi2")
    a("must expect-value iYear.Value %s" % first)
    a("show-text iYear")
    a("must expect-value iPeriod.SelectedValue 1")
    a("key F12")
    a("wait FormMain2")
    # 年月の欄に年月を打つ: 月の 1 日になる（PeriodEdge の始まり）。今日が月末でも、打った月に無い日にならない
    a("click navHikiotoshi")
    a("click btnXlsFurikomi")
    a("wait FormOutExcelFurikomi2")
    a("type iDateYM 2027/02")
    a("press Tab")
    a("must expect-value iDateYM.Value 2027/02/01")
    a("must expect-value iDate.Value 2027/03/15")
    a("type iDateYM 1")
    a("press Tab")
    a("show-value iDateYM.Value")
    a("show-value iDate.Value")
    a("key F12")
    a("wait FormMain2")
    with open(os.path.join(out, "X08-at-%s.txt" % t.strftime("%Y%m%d")), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(L) + "\n")

# 改元の年の年間会費徴収明細書（初めの値のまま出す）
src = open(r016, encoding="utf-8").read().splitlines()
sqls = [x for x in src if x.startswith("sql ")]
for s in ("2019/04/30", "2019/05/01"):
    t = dt.datetime.strptime(s, "%Y/%m/%d")
    L = ["# X08-r016-at-%s 今日を %s にずらして、年間会費徴収明細書を、対象年を打たずに（初めの値＝今日の日時のまま）出す（gen-x08.py で作る。データの足し方は R016-2019 と同じ）" % (t.strftime("%Y%m%d"), s),
         "#   期待値: 003301（2019/04/30 入会）は 1〜3 月、003302（2019/05/01 入会）は 1〜4 月が空欄。見出しは 2019年分。照らすのは X08-r016-at.check.py",
         "#qa QA-134", "#db qa-boundary", "#timeout 600"] + sqls + [
         "wait FormLogin2", "fake-now %s 10:00:00" % s, "culture", "login 1 mihon", "wait FormMain2",
         "click navHikiotoshi", "click btnRepChosyuMeisaiYear", "wait FormOutChosyuMeisaiYear2",
         "show-value iTaishoYear.Value", "show-text iTaishoYear",
         "set iKaiinFrom index:35", "show-value iKaiinFrom.Text", "set iKaiinTo index:36", "show-value iKaiinTo.Text",
         "key F9", "wait-long FormReportPreview2 180", "show-value repInfo.MaxPage", "click btnSave",
         "filedialog out\\e-2019-open.pdf", "wait-long FormReportPreview2 300", "close", "wait FormOutChosyuMeisaiYear2",
         "key F12", "wait FormMain2"]
    with open(os.path.join(out, "X08-r016-at-%s.txt" % t.strftime("%Y%m%d")), "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(L) + "\n")
