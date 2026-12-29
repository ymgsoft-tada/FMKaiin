# R001-boundary の出力（R001〜R005 の PDF）を、DB の中身と突き合わせる。使い方: python R001-boundary.check.py <作業フォルダー>（部品は kaiin_rep.py）
import sys

import kaiin_rep

c = kaiin_rep.Checker(sys.argv[1], "boundary")
c.run_all()
for r in ("r001", "r002", "r003"):
    c.same(r + "-rev", r + "-fwd", "会員コードの逆順 ＝ 正順")
    c.same(r + "-def", r + "-again", "同じ条件で 2 回")
c.same("r005-rev", "r005-fwd", "医療機関コードの逆順 ＝ 正順")
c.same("r005-def", "r005-again", "同じ条件で 2 回")
c.finish()
