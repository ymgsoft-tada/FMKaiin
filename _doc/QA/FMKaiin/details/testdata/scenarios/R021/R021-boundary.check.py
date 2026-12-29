# R021-boundary の出力を、テンプレートと DB から照らす。引数は作業フォルダー
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R026"))
import r021lib, r026lib
work = sys.argv[1]; out = os.path.join(work, "out")
c = r026lib.Checker(); c.data = r021lib.Data(work)
n = 0
for f in sorted(os.listdir(out)):
    m = re.match(r"bnd-(\d+)-(\w+)\.xlsx$", f)
    if m:
        r021lib.check(c, work, os.path.join(out, f), int(m.group(1)), m.group(2)); n += 1
c.ck("出したファイルの数", 12, n)
sys.exit(1 if c.ng else 0)
