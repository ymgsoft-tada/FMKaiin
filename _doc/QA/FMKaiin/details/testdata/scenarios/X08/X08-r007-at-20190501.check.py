# X08-r007-era の照らし。引数は作業フォルダー。PDF の 1 ページめの題の元号と年が、出したときの欄の表示と同じかを見る
#   欄の表示は result/result.log の show-text iTaishoYear の行（シナリオの (a)(b)(c) の順）。2019 年分は「令和01年分」も見る
#   違えば「NG <確かめの名前> 期待 … / 実際 …」
import sys, os, re
import fitz
if len(sys.argv) < 2 or not sys.argv[1]:
    print("NG 作業フォルダーがありません"); sys.exit(2)
work = sys.argv[1]
ng = 0


def check(name, want, got):
    global ng
    if want == got:
        print("ok %s 期待 %s / 実際 %s" % (name, want, got))
    else:
        print("NG %s 期待 %s / 実際 %s" % (name, want, got))
        ng += 1


shown = []
log = os.path.join(work, "result", "result.log")
if os.path.exists(log):
    for line in open(log, encoding="utf-8-sig"):
        m = re.match(r"ok \d+ show-text iTaishoYear\s+\[「(.*)」", line)
        if m:
            shown.append(m.group(1).replace(" ", "").replace("\u3000", ""))
for i, (name, fixed) in enumerate((("open", None), ("t2019", "令和01年分"), ("tH31", "令和01年分"))):
    p = os.path.join(work, "out", name + ".pdf")
    if not os.path.exists(p):
        check("%s: PDF がある" % name, True, False)
        continue
    text = fitz.open(p)[0].get_text()
    m = re.search(r"(\S+年分)\s*会費内訳", text)
    title = m.group(1) if m else "(題が読めない)"
    want = (shown[i] + "分") if i < len(shown) else "(欄の表示が記録に無い)"
    check("%s: 題の元号と年 ＝ 欄の表示" % name, want, title)
    if fixed:
        check("%s: 2019 年分の題" % name, fixed, title)
print("ALL PASSED" if ng == 0 else "FAILED %d" % ng)
sys.exit(0 if ng == 0 else 1)
