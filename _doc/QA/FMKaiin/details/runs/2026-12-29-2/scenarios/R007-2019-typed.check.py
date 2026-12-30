# R007-2019-typed の照らし。引数は作業フォルダー。3 つの PDF の題が、どれも「令和01年分」かを見る
import sys, os, re
import pymupdf
if len(sys.argv) < 2 or not sys.argv[1]:
    print("NG 作業フォルダーがありません"); sys.exit(2)
work = sys.argv[1]
ng = 0
for name in ("t2019", "tH31", "tR1"):
    p = os.path.join(work, "out", name + ".pdf")
    if not os.path.exists(p):
        print("NG", name, "PDF がない"); ng += 1; continue
    text = pymupdf.open(p)[0].get_text()
    m = re.search(r"(\S+年分)\s*会費内訳", text)
    title = m.group(1) if m else "(題が読めない)"
    ok = title == "令和01年分"
    print("ok" if ok else "NG", name, title)
    ng += 0 if ok else 1
print("ALL PASSED" if ng == 0 else "FAILED %d" % ng)
sys.exit(0 if ng == 0 else 1)
