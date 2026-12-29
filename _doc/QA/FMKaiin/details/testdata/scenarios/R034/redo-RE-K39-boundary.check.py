# redo-RE-K39-boundary: 共通の r034names.py で照らす。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import importlib.util as _u; _s = _u.spec_from_file_location("r034names", os.path.join(os.path.dirname(os.path.abspath(__file__)), "redo-RE-r034names.py")); r034names = _u.module_from_spec(_s); _s.loader.exec_module(r034names)
sys.exit(r034names.run(sys.argv[1]))
