# X08-r007-era の照らし。引数は作業フォルダー。3 つの PDF の題が同じかを見る
import sys, os, re
import fitz
if len(sys.argv) < 2 or not sys.argv[1]:
    print("NG 作業フォルダーがありません"); sys.exit(2)
work = sys.argv[1]
titles = {}
for name in ("t2019", "e0430", "e0501"):
    p = os.path.join(work, "out", name + ".pdf")
    if not os.path.exists(p):
        print("NG", name, "PDF がない"); sys.exit(1)
    text = fitz.open(p)[0].get_text()
    m = re.search(r"(\S+年分)\s*会費内訳", text)
    titles[name] = m.group(1) if m else "(題が読めない)"
    print(name, titles[name])
ok = len(set(titles.values())) == 1
print("OK 題は同じ" if ok else "NG 同じ 2019 年分の題が、出した日や打ち方で変わる")
sys.exit(0 if ok else 1)
