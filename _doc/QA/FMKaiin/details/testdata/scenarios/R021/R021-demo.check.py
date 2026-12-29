# R021-demo の出力を、テンプレートと DB から照らす。引数は作業フォルダー
import os, re, sys, zipfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R026"))
import r021lib, r026lib
work = sys.argv[1]; out = os.path.join(work, "out")
c = r026lib.Checker(); c.data = r021lib.Data(work)
for f in sorted(os.listdir(out)):
    m = re.match(r"demo-(\d+)-(\w+)\.xlsx$", f)
    if m:
        r021lib.check(c, work, os.path.join(out, f), int(m.group(1)), m.group(2))
def part(p):
    with zipfile.ZipFile(p) as z:
        return {n: z.read(n) for n in z.namelist() if n.startswith("xl/worksheets/")}
c.ck("D4 2 回出したシートの中身が同じ", True, part(os.path.join(out, "demo-10001-Henko.xlsx")) == part(os.path.join(out, "again-10001-Henko.xlsx")))
r021lib.check(c, work, os.path.join(out, "over.xlsx"), 10001, "Henko", label="上書きの「はい」の後")
c.ck(".xls と打つと .xlsx で保存される（中身は zip）", True, zipfile.is_zipfile(os.path.join(out, "ext.xlsx")))
sys.exit(1 if c.ng else 0)
