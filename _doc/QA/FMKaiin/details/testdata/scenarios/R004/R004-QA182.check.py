# R004-QA182 の出力（医療機関情報 R004 と医療機関一覧表 R005 の PDF）に、登録していない科目が出ていないかを照らす。
# 使い方: python R004-QA182.check.py <作業フォルダー>
#   期待値（正しい動き）: 科目が空の行は出さない。20001 に出るのは「03 循環器内科」だけ
import os
import sys

import pymupdf

out = os.path.join(sys.argv[1], "out")
ng = 0


def lines(name):
    with pymupdf.open(os.path.join(out, name)) as doc:
        return [s.strip() for page in doc for s in page.get_text().splitlines()]


def check(name, ok, expect, actual):
    global ng
    if ok:
        print("ok " + name)
    else:
        ng += 1
        print("NG " + name + " 期待 " + expect + " / 実際 " + actual)


joho = [s for s in lines("joho.pdf") if "内科" in s and "クリニック" not in s]
check("医療機関情報の診療科目は、循環器内科だけ（QA-182）", joho == ["03　循環器内科 *"], "03　循環器内科 *", "、".join(joho))
wrong = [s for s in lines("list.pdf") if s.startswith("03　01")]
check("医療機関一覧表の診療科目に、01 が足されていない（QA-182）", len(wrong) == 0, "03", "、".join(wrong))
print("まとめ NG の数: %d" % ng)
