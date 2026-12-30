# G10-r007-fakenow の照らし。引数は作業フォルダー。PDF の 1 ページめの題が「令和01年分」で、欄の表示と同じか
import sys, os, re
import fitz
work = sys.argv[1]
ng = 0
shown = None
for line in open(os.path.join(work, "result", "result.log"), encoding="utf-8-sig"):
    m = re.match(r"ok \d+ show-text iTaishoYear\s+\[「(.*)」", line)
    if m:
        shown = m.group(1).replace(" ", "")
p = os.path.join(work, "out", "open.pdf")
title = "(PDF が無い)"
if os.path.exists(p):
    m = re.search(r"(\S+年分)\s*会費内訳", fitz.open(p)[0].get_text())
    title = m.group(1) if m else "(題が読めない)"
for name, want in (("題 ＝ 欄の表示", (shown or "") + "分"), ("題 ＝ 令和01年分", "令和01年分")):
    ok = want == title
    ng += 0 if ok else 1
    print("%s %s 期待 %s / 実際 %s" % ("ok" if ok else "NG", name, want, title))
print("ALL PASSED" if ng == 0 else "FAILED %d" % ng)
sys.exit(0 if ng == 0 else 1)
