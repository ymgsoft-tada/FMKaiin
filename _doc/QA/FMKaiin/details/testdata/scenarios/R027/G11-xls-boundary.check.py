import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chkxls
sys.exit(chkxls.run(sys.argv[1], "boundary").finish())
