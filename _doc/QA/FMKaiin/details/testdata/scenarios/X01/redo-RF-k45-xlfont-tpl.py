# K-45: 出力の書体を、テンプレートの書体と、セルごとに比べる。使い方: python xlfont-tpl.py <出力.tsv> <テンプレート.tsv> <出力のシート>=<テンプレートのシート>
#   どちらも XlFont.exe の all で書き出したもの。出力は std の読み（Excel の決まり）、テンプレートは std と raw の両方と比べる
import collections
import sys


def load(p, sheet):
    m = {}
    for line in open(p, encoding="utf-8"):
        if line.startswith("#"):
            continue
        c = line.rstrip("\n").split("\t")
        if c[0] == sheet:
            m[c[1]] = (c[2], c[3], c[4])
    return m


so, st = sys.argv[3].split("=")
o, t = load(sys.argv[1], so), load(sys.argv[2], st)
cnt = collections.Counter()
ex = {}
for k in o:
    if k not in t:
        cnt["テンプレートに無いセル"] += 1
        continue
    a = o[k][1]
    s, r = t[k][1], t[k][2]
    key = ("std と同じ" if a == s else "") + ("・" if a == s and a == r else "") + ("raw と同じ" if a == r else "")
    key = key or "どちらとも違う"
    cnt[key] += 1
    if a != s:
        ex.setdefault((s, a), []).append(k)
print(sys.argv[1].split("\\")[-1], dict(cnt))
for (s, a), ks in sorted(ex.items(), key=lambda x: -len(x[1])):
    print("  テンプレート %s → 出力 %s: %d セル（%s）" % (s, a, len(ks), " ".join(ks[:6])))
