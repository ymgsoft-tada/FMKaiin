# R030-bank の出力を照らす。引数は作業フォルダー
# 内科医会（会費属性 7）の振込先を、会費マスターで口座番号 7654321 に変えて、2026/11 分を出す。
# 送金通知の口座を会費マスターから引くか、テンプレートを手で直す決まりにするかは決まっていない（QA-149。要確認）。そこで、今の動きを期待値にする:
#   総合振込は新しい口座（7654321）になり、振込依頼書の送金通知（裏の Excel で開いて計算した値）には、新しい口座が出ない
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.normpath(os.path.join(HERE, "..", "..", "..", "..", "..", "..", "..", "Test", "scenarios")))
import xlsdump
out = os.path.join(sys.argv[1], "out")
NEW = "7654321"
bad = 0
def ck(label, exp, act):
    global bad
    if exp == act:
        print("ok", label, act)
    else:
        bad += 1
        print("NG", label, "期待", exp, "/ 実際", act)
furi = xlsdump.load(os.path.join(out, "furi-202611.xlsx")).sheets[0]
ck("総合振込に新しい口座番号が出る", True, any(NEW in str(c.get("t", "")) or NEW in str(c.get("v", "")) for c in furi.cells.values()))
tsuchi = xlsdump.load(os.path.join(out, "irai-202611.xlsx")).sheet("送金通知")
ck("送金通知には新しい口座番号が出ない（今の動き。QA-149）", False, any(NEW in str(c.get("t", "")) or NEW in str(c.get("v", "")) for c in tsuchi.cells.values()))
sys.exit(1 if bad else 0)
