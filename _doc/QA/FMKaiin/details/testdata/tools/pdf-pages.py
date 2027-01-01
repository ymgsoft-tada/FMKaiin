# 本体は、共通の検査の道具（qa-common スキルの tools/core/pdf-pages.py）。ここは、それを呼ぶだけ。使い方は、本体の先頭の説明
import os
import runpy
import sys

root = os.environ.get("QA_COMMON_TOOLS") or os.path.join(os.path.expanduser("~"), ".claude", "skills", "qa-common", "tools")
real = os.path.join(root, "core", "pdf-pages.py")
if not os.path.exists(real):
    print("共通の検査の道具がありません: " + real, file=sys.stderr)
    sys.exit(2)
sys.argv[0] = real
runpy.run_path(real, run_name="__main__")
