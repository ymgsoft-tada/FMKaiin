# G4-F023-ops: 全グループと 45 のファイルの行数を期待値と比べ、上書きと開かれているファイルへの保存の後の中身を見る。引数は作業フォルダー
import csv, os, sys
O = os.path.join(sys.argv[1], "out")
EXP = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "expected", "boundary", "ifax.csv")
with open(EXP, encoding="utf-8-sig", newline="") as f:
    exp = {r["iFAXグループ"]: int(r["件数"]) for r in csv.DictReader(f)}
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok
def rd(n):
    p = os.path.join(O, n)
    return open(p, "rb").read() if os.path.exists(p) else None
def lines(b):
    return 0 if b is None else len([x for x in b.split(b"\r\n") if x.strip() and not x.startswith(b"#")])  # 先頭の #GLIST の行は数えない
a = rd("all.txt")
ck("全グループの行数", lines(a) == sum(exp.values()), "期待 %d / 実際 %d" % (sum(exp.values()), lines(a)))
b = rd("ow-before.txt")
ck("45 の行数", lines(b) == exp["45"], "期待 %d / 実際 %d" % (exp["45"], lines(b)))
ck("上書きの「いいえ」", b is not None and rd("ow-no.txt") == b, "期待 保存の前と同じ")
y = rd("ow-yes.txt")
ck("上書きの「はい」", y is not None and lines(y) == sum(exp.values()), "期待 全グループの行数 %d / 実際 %d" % (sum(exp.values()), lines(y)))
lb, la = rd("lk-before.txt"), rd("lk-after.txt")
ck("開かれているファイル", lb is not None and la == lb, "期待 保存できず、保存の前と同じ")
sys.exit(1 if ng else 0)
