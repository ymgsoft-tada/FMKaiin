import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import chkatena
sys.exit(chkatena.run(sys.argv[1], "G11-atena-boundary").finish())
