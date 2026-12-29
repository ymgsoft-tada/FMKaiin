import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ix import main
o = os.path.join(sys.argv[1], "out"); sys.exit(0 if main(o, os.path.join(o, "num.txt"), []) else 1)
