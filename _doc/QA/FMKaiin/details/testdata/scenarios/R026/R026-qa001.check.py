# R026-qa001: 調整の年月が 2027/02/28 でも、2027 年 2 月の調整（現金 6,000 円）が請求に出るか。引数は作業フォルダー
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r026lib
c = r026lib.Checker(); out = os.path.join(sys.argv[1], "out")
r026lib.check(c, os.path.join(out, "qa001-2026-3-Shi.xlsx"), "demo", 2026, 3, "Shi")
sys.exit(1 if c.ng else 0)
