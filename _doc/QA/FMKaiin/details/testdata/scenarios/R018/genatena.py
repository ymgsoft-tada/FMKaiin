# 宛名ラベル（F031・R018〜R020・R035）のシナリオと、照合の条件（<名前>.cases.json）を作る。
# 使い方: python genatena.py <組 demo|boundary|load>
import json
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sett = sys.argv[1]
name = "G11-atena-%s" % sett
DEST = {"kaiin": "rdoKaiin", "ikai": "rdoIkai", "iryo": "rdoIryo"}


def case(cid, dest, paper=0, row=1, col=1, copies=1, pdf=True, csv=False, extra=None, cond=None, empty=False):
    return dict(id=cid, dest=dest, paper=paper, row=row, col=col, copies=copies, pdf=pdf, csv=csv, extra=extra or [], cond=cond or {}, empty=empty)


if sett == "demo":
    C = [
        case("ikai-12", "ikai", 0, csv=True),
        case("ikai-20a", "ikai", 1),
        case("ikai-20b", "ikai", 2),
        case("kaiin-12", "kaiin", 0, csv=True),
        case("kaiin-20a", "kaiin", 1),
        case("kaiin-20b", "kaiin", 2),
        case("iryo-12", "iryo", 0, csv=True),
        case("iryo-20a", "iryo", 1),
        case("iryo-20b", "iryo", 2),
        case("kaiin-12-r6c2x3", "kaiin", 0, 6, 2, 3),
        case("kaiin-20b-r5c4x2", "kaiin", 2, 5, 4, 2),
        case("kaiin-20a-r3c3", "kaiin", 1, 3, 3),
        case("kaiin-shisetsu-zaiseki", "kaiin", 0, csv=True, extra=["set chkAllShisetsu checked:true", "set chkIdo checked:false"],
             cond=dict(all_shisetsu=True, zaiseki=[1])),
        case("kaiin-ido", "kaiin", 0, extra=["set chkAllShisetsu checked:false", "set chkIdo checked:true", "set chkZaiseki checked:false"],
             cond=dict(zaiseki=[2])),
        case("kaiin-range", "kaiin", 0, csv=True, extra=["set chkZaiseki checked:true", "set iKaiinFrom index:2", "set iKaiinTo index:9"],
             cond=dict(cd_from_idx=2, cd_to_idx=9)),
        case("kaiin-range-rev", "kaiin", 0, csv=True, extra=["set iKaiinFrom index:9", "set iKaiinTo index:2"], cond=dict(cd_from_idx=9, cd_to_idx=2), empty=True),
        case("iryo-all", "iryo", 0, csv=True, extra=["set iKaiinFrom index:-1", "set iKaiinTo index:-1", "set chkTaikaiNozoku checked:false"],
             cond=dict(except_taikai=False)),
        case("iryo-range", "iryo", 0, extra=["set chkTaikaiNozoku checked:true", "set iIryoFrom index:1", "set iIryoTo index:3"],
             cond=dict(iryo_from_idx=1, iryo_to_idx=3)),
        case("ikai-dupoff", "ikai", 0, csv=True, extra=["set iIryoFrom index:-1", "set iIryoTo index:-1", "click btnDupOff"], cond=dict(off="dup")),
        case("ikai-search-off", "ikai", 0, csv=True, extra=["click btnOutOn", "type iSearch 内科", "click btnOutOff", "show-value lblCount.Text", "click btnSearchClear"],
             cond=dict(off="search:内科")),
        case("ikai-all", "ikai", 0, extra=["click btnOutOn", "set rdoIkaiAll checked:true"], cond=dict(ikai_all=True), empty=True),
        case("zero", "ikai", 0, csv=True, extra=["set rdoIkaiAny checked:true", "click btnIkaiClear"], cond=dict(zokusei=[]), empty=True),
        case("kaiin-12-again", "kaiin", 0, extra=["set chkZaiseki checked:true", "set chkIdo checked:true"]),
    ]
elif sett == "boundary":
    C = [case("kaiin-12", "kaiin", 0, csv=True), case("kaiin-20a", "kaiin", 1), case("kaiin-20b", "kaiin", 2),
         case("ikai-12", "ikai", 0, csv=True), case("iryo-12", "iryo", 0, csv=True), case("iryo-20b", "iryo", 2),
         case("kaiin-shisetsu", "kaiin", 2, csv=True, extra=["set chkAllShisetsu checked:true"], cond=dict(all_shisetsu=True))]
else:
    C = [case("kaiin-12", "kaiin", 0, csv=True), case("ikai-12", "ikai", 0, csv=True), case("iryo-20b", "iryo", 2, csv=True),
         case("kaiin-12-again", "kaiin", 0)]

L = ["# F031 宛名ラベルの画面から、R018〜R020（PDF）と R035（CSV）を出す（%s）。照らすのは %s.check.py（条件は %s.cases.json）" % (sett, name, name),
     "#db qa-%s" % sett, "#timeout %d" % (900 if sett != "load" else 3000), "wait-long FormLogin2 300"]
L += [x for x in open(os.path.join(HERE, "dumps.inc"), encoding="utf-8").read().split("\n") if x]
L += ["login 1 mihon", "wait-long FormMain2 300", "click navHikiotoshi", "res", "tick", "click btnRepAtenaLabel", "wait-long FormOutAtenaLabel2 300", "tick", "show-value lblCount.Text"]
for c in C:
    L += ["# ---- " + c["id"], "set %s checked:true" % DEST[c["dest"]]]
    L += c["extra"]
    L += ["set cmbPaper index:%d" % c["paper"]]
    for fld, v in (("numRow", c["row"]), ("numCol", c["col"]), ("numCopy", c["copies"])):
        L += ["type %s %d" % (fld, v), "press Tab"]
    L += ["expect-value numRow.Value %d" % c["row"], "expect-value numCol.Value %d" % c["col"], "expect-value numCopy.Value %d" % c["copies"],
          "show-value lblCount.Text", "dump-table dvGrid out\\%s.grid.tsv" % c["id"]]
    if c["pdf"]:
        if c["empty"]:
            L += ["key F9", "msgbox OK 出力するデータがありません", "wait FormOutAtenaLabel2"]
        else:
            L += ["tick", "key F9", "wait-long FormReportPreview2 900", "tick", "show-value repInfo.MaxPage", "click btnSave",
                  "filedialog out\\%s.pdf" % c["id"], "wait-long FormReportPreview2 900", "tick", "close", "wait FormOutAtenaLabel2"]
    if c["csv"]:
        L += ["key F7", "filedialog out\\%s.csv" % c["id"], "wait-long FormLogView2 300", "dump-table Table out\\%s.csv.log.tsv" % c["id"], "click btnClose", "wait FormOutAtenaLabel2"]
L += ["res", "key F12", "wait FormMain2", "res"]
open(os.path.join(HERE, name + ".txt"), "w", encoding="utf-8", newline="\n").write("\n".join(L) + "\n")
json.dump(C, open(os.path.join(HERE, name + ".cases.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(name, len(C))
