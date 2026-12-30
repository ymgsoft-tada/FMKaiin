# R030-pay0 の出力を照らす。引数は作業フォルダー
# 会員 1 人の日医の会費設定の支払方法を 0 にして 2027/01 を作る。支払方法 0 の会費を、どの出力に入れるのが正しいかは決まっていない（QA-148。要確認）。
# そこで、今の動きを期待値にする: 納付書（日医）には入り、振込依頼書の日医の行・総合振込・FB データには入らない。
# R030-check.py の期待値（expected/demo。支払方法 0 にしていないときの値）と比べると、次の 4 つが、支払方法 0 の分（10,500 円）だけ違う。ほかの違いは無い
import os, re, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import r030run
PAY0 = 10500
NOW = ["2027/01 行ごと", "2027/01 合計+行のない会費=口座分", "総合振込の合計=口座分", "FB"]
ngs, lines, count = r030run.run(sys.argv[1], "demo")
for l in lines:
    if not l.startswith("NG "):
        print(l)
got = {}
for l in ngs:
    m = re.match(r"^NG (.*?) 期待 (.*) 実際 (.*)$", l)
    got[m.group(1) if m else l[3:]] = (m.group(2), m.group(3)) if m else None
bad = 0
nums = lambda s: [float(x) for x in re.findall(r"-?\d+(?:\.\d+)?", s)]
for k in NOW:
    if k not in got:
        bad += 1
        print("NG 支払方法 0 の分を含まない（今の動き）: %s 期待 %d 円の違い / 実際 違いが無い" % (k, PAY0))
        continue
    e, a = got[k]
    ne, na = nums(e), nums(a)
    d = (na[-2] - na[-1]) if not ne else (ne[-1] - na[-1])
    if d == PAY0:
        print("ok 支払方法 0 の分を含まない（今の動き）: %s 期待 %s / 実際 %s" % (k, e, a))
    else:
        bad += 1
        print("NG 支払方法 0 の分を含まない（今の動き）: %s 期待 %d 円の違い / 実際 %s 円の違い" % (k, PAY0, d))
for k, v in got.items():
    if k not in NOW:
        bad += 1
        print("NG %s 期待 %s / 実際 %s" % (k, v[0], v[1]) if v else "NG " + k)
print("照合の NG %d 件" % bad)
sys.exit(1 if bad else 0)
