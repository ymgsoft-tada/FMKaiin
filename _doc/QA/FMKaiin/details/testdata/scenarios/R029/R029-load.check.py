import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from furi import check
o=os.path.join(sys.argv[1],"out"); n=0
for f,ym,s in [('l202611', '2026/11', 'load'), ('l202610', '2026/10', 'load')]: n+=check(os.path.join(o,f+".xlsx"),ym,s)[0]
sys.exit(1 if n else 0)
