# R001〜R005 の帳票のシナリオを作る: python gen.py <組 demo|boundary|load> <出力の .txt>
# 出力条件の一覧は、同じ名前の .cond.json に書く（check が読む）
import json, sys
ds, out = sys.argv[1], sys.argv[2]
L, C = [], {}
def w(*a): L.extend(a)
W = "wait-long FormReportPreview2 600"

def kaiin_cond(z, frm, to):
    w("set chkZaiseki checked:%s" % ("true" if 1 in z else "false"),
      "set chkIdo checked:%s" % ("true" if 2 in z else "false"),
      "set chkTaikai checked:%s" % ("true" if 3 in z else "false"),
      "set iKaiinFrom index:%d" % frm, "show-value iKaiinFrom.Text",
      "set iKaiinTo index:%d" % to, "show-value iKaiinTo.Text")

def out_pdf(name, rep, cond, cap=True, msg=False):
    if msg:
        w("key F9", "msgbox OK 条件に合う", "")
        C[name] = dict(cond, rep=rep, msg=True)
        return
    w("key F9", W, "show-value repInfo.MaxPage")
    if cap:
        w("sleep 1000", "capture %s" % name)
    w("click btnSave", "filedialog out\\%s.pdf" % name, W, "close")
    C[name] = dict(cond, rep=rep)

def kaiin_set(form, rep, pre, n):
    big = ds == "load"
    conds = [("def", [1, 2], -1, -1), ("all", [1, 2, 3], -1, -1), ("tai", [3], -1, -1),
             ("from", [1, 2, 3], 2, -1), ("to", [1, 2, 3], -1, 5), ("rev", [1, 2, 3], 5, 2), ("fwd", [1, 2, 3], 2, 5),
             ("one", [1, 2, 3], 3, 3), ("again", [1, 2], -1, -1)]
    if big:
        conds = [("def", [1, 2], -1, -1), ("all", [1, 2, 3], -1, -1), ("lo", [1, 2, 3], -1, 899), ("hi", [1, 2, 3], 900, -1)]
    for tag, z, f, t in conds:
        name = "%s-%s" % (pre, tag)
        w("# " + name)
        kaiin_cond(z, f, t)
        out_pdf(name, rep, dict(z=z, frm=f, to=t), cap=tag in ("def", "all"))
        w("wait " + form)
    w("# %s-none 在籍区分を 1 つも選ばない" % pre)
    kaiin_cond([], -1, -1)
    out_pdf(pre + "-none", rep, dict(z=[], frm=-1, to=-1), msg=True)
    w("wait " + form)

QA = {"demo": "QA-113", "boundary": "QA-028 QA-113 QA-114 QA-116"}  # 照らしで NG になる見込みの台帳の番号（先頭の #qa）
w("# R001-%s 会員情報・会員一覧表・医療機関情報・医療機関一覧表を、%s のデータで出す。照らすのは R001-%s.check.py（部品は kaiin_rep.py）" % (ds, ds, ds),
  "#   期待値は正しい動き（kaiin_rep.py の先頭）。DB の表は、流す前に dump-tables.sh で <UITEST_WORK>/_tables/%s に書き出しておく" % ds,
  "#need tables %s" % ds)
SPEC = {"boundary": "QA-028"}  # 要確認で、いまの動きを期待値にしている番号（#spec-open。kaiin_rep.py の as_pdf）
if ds in QA:
    w("#qa " + QA[ds])
if ds in SPEC:
    w("#spec-open " + SPEC[ds])
w("#db qa-%s" % ds, "#timeout 3000", "login 1 mihon", "wait FormMain2", "click navKaiin", "res")
# 会員情報
w("click btnRepKaiinJoho", "wait FormOutKaiinJoho2")
kaiin_set("FormOutKaiinJoho2", "R001", "r001", 0)
w("res", "key F12", "wait FormMain2")
# 会員一覧表（銀行名）・（参加医会）
w("click btnRepKaiinList", "wait FormOutKaiinList2", "set rdoBank checked:true")
kaiin_set("FormOutKaiinList2", "R002", "r002", 0)
w("set rdoIkai checked:true")
kaiin_set("FormOutKaiinList2", "R003", "r003", 0)
w("res", "key F12", "wait FormMain2")
# 医療機関情報
nk = {"demo": 6, "boundary": 17, "load": 400}[ds]
idx = list(range(nk)) if ds != "load" else [0, 1, 2, 199, 399]
w("click btnRepIryoKikanJoho", "wait FormOutIryoKikan2")
for i in idx:
    name = "r004-%d" % i
    w("# " + name, "set iIryo index:%d" % i, "show-value iIryo.Text")
    out_pdf(name, "R004", dict(idx=i), cap=(i in (0, 1)))
    w("wait FormOutIryoKikan2")
w("# r004-empty 医療機関を選ばずに F9", "set iIryo index:-1", "key F9", "expect-tooltip 空欄", "sleep 500", "msgbox-none", "res", "key F12", "wait FormMain2")
# 医療機関一覧表
w("click btnRepIryoKikanList", "wait FormOutIryoKikan2")
conds = [("def", True, -1, -1, -1), ("all", False, -1, -1, -1), ("from", False, 2, -1, -1), ("to", False, -1, 4, -1),
         ("rev", False, 4, 2, -1), ("fwd", False, 2, 4, -1), ("kumi0", False, -1, -1, 0), ("kumi10", False, -1, -1, 10), ("kumi1tai", True, -1, -1, 1), ("again", True, -1, -1, -1)]
if ds == "load":
    conds = [("def", True, -1, -1, -1), ("all", False, -1, -1, -1), ("kumi0", False, -1, -1, 0), ("kumi10", True, -1, -1, 10)]
for tag, tai, f, t, k in conds:
    name = "r005-" + tag
    w("# " + name, "set chkTaikaiNozoku checked:%s" % ("true" if tai else "false"),
      "set iIryoFrom index:%d" % f, "show-value iIryoFrom.Text", "set iIryoTo index:%d" % t, "show-value iIryoTo.Text",
      "set iKumiCode index:%d" % k, "show-value iKumiCode.Text")
    out_pdf(name, "R005", dict(tai=tai, frm=f, to=t, kumi=k), cap=tag in ("def", "all"))
    w("wait FormOutIryoKikan2")
w("res", "key F12", "wait FormMain2", "res")
open(out, "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
json.dump(C, open(out[:-4] + ".cond.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(len(C), "outputs")
