# R006-F016-qa076: dump-form の書き出しから、対象年月（iTaishoYM）と同じ行に「～」の欄が無く、範囲の行（会員・在籍区分・医療機関）に 1 つずつあることを見る。引数は作業フォルダー
#   根拠: チェックリストの QA-076 の修正方針 (1)（対象年月の右の「～」を消す。ほかの範囲の「～」は残す）
import os, re, sys

W = sys.argv[1]
rows = {}
for line in open(os.path.join(W, "out", "F016-form.txt"), encoding="utf-8-sig"):
    k, _, v = line.rstrip("\r\n").partition("\t")
    rows[k] = v

def box(name):
    m = re.match(r"\{X=(-?\d+),Y=(-?\d+),Width=(\d+),Height=(\d+)\}", rows.get(name + ".Bounds", ""))
    return tuple(map(int, m.groups())) if m else None

tilde = [k[:-5] for k, v in rows.items() if k.endswith(".Text") and v.strip() == "～"]
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok

ym = box("iTaishoYM")
ck("対象年月の欄がある", ym is not None, "iTaishoYM.Bounds=" + rows.get("iTaishoYM.Bounds", "無い"))
if ym:
    same = [n for n in tilde if box(n) and abs(box(n)[1] - ym[1]) < ym[3] // 2]
    ck("対象年月の行に「～」が無い", not same, "期待 0 個 / 実際 %d 個 %s" % (len(same), same))
for row in ("lblKaiin", "lblZaiseki", "lblIryo"):
    b = box(row)
    hit = [n for n in tilde if b and box(n) and abs(box(n)[1] - b[1]) < b[3] // 2]
    ck(row + " の行の「～」", len(hit) == 1, "期待 1 個 / 実際 %d 個 %s" % (len(hit), hit))
sys.exit(1 if ng else 0)
