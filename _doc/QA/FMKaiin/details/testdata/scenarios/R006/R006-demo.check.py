# R006-demo の出力を確かめる。使い方: python R006-demo.check.py <作業フォルダー>（部品は r006_check.py）
import sys

import r006_check

c = r006_check.Checker(sys.argv[1], "demo")
c.all_pdfs()
c.same("r006-d1212", "r006-d1212-again", "同じ条件で 2 回")
c.same("r006-d-range", "r006-d-range-rev", "会員の逆順。INV-28")
c.split(["r006-d-lo", "r006-d-hi"], "r006-d1212")
c.split(["r006-d-u1", "r006-d-u2"], "r006-d1212", "月別会費内訳の不要と必要")
c.split(["r006-d-z33", "r006-d-z12"], "r006-d-zall", "在籍区分")
c.same("r006-d-zall", "r006-d-zrev", "在籍区分の逆順 3～1 は全部")
c.same("r007-d2026", "r007-d2026-again", "同じ年で、日付だけ違う")
c.same("r007-d-range", "r007-d-range-rev", "会員の逆順。INV-28")
c.split(["r007-d-lo", "r007-d-hi"], "r007-d2026")
c.split(["r007-d-u1", "r007-d-u2"], "r007-d2026", "月別会費内訳の不要と必要")
c.same("r007-d2026", "r007-d-zrev", "在籍区分の逆順")
c.same("r008-d-all", "r008-d-all-again", "同じ条件で 2 回")
c.same("r008-d-all", "r008-d-trev", "会費区分の逆順 3～1 は全部")
c.same("r008-d-code", "r008-d-code-rev", "会費の逆順")
c.check("r008-d-t1・t2・t3 の行 ＝ r008-d-all の行", c.parsed["r008-d-all"]["rows"], c.parsed["r008-d-t1"]["rows"] + c.parsed["r008-d-t2"]["rows"] + c.parsed["r008-d-t3"]["rows"])
c.same("r010-d2612", "r010-d2612-again", "同じ条件で 2 回")
c.same("r010-d-range", "r010-d-range-rev", "会員の逆順")
c.same("r010-d-iryo", "r010-d-iryo-rev", "医療機関の逆順")
c.inv43("r007-d2026", "r010-d2601")
c.inv43("r007-d2026-zall", "r010-d-zall")
c.finish()
