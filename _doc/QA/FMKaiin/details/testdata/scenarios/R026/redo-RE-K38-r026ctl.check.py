# -*- coding: utf-8 -*-
# redo-RE-K38-r026: 画面で入れた 2027 年 3 月の調整（市医B 7,000 円）が、市民病院会費請求の 3 月の欄に出るか。引数は作業フォルダー
import os, sys
w = sys.argv[1] if len(sys.argv) > 1 else ''
if not w or not os.path.isdir(w):
    sys.exit('作業フォルダーがありません')
sys.path.insert(0, r'd:\client\ymg_net4.6\Ishikai\FMKaiin\_doc\QA\FMKaiin\details\testdata\scenarios\R026')
import r026lib
def ov(rows):
    return [(cd, n, (v[:3] + [7000]) if cd == 10015 else v) for cd, n, v in rows]
c = r026lib.Checker()
r026lib.check(c, os.path.join(w, 'out', 're-k38-2026-3-Shi.xlsx'), 'demo', 2026, 3, 'Shi', override=ov)
sys.exit(1 if c.ng else 0)
