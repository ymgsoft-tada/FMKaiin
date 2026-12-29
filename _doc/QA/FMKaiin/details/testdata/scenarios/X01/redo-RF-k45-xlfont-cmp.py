# K-45: XlFont.exe の出力（<名>.101.tsv と <名>.110.tsv）を、セルごとに比べる。使い方: python xlfont-cmp.py <フォルダー>
#   1.1.0 の書体が、1.0.1 の std の読み・raw の読みのどちらと同じかを数え、違うものを種類ごとに並べる
import collections
import glob
import os
import sys

d = sys.argv[1]
total = collections.Counter()
diffs = collections.Counter()
where = {}
for f101 in sorted(glob.glob(os.path.join(d, "*.101.tsv"))):
    name = os.path.basename(f101)[:-8]
    def load(p):
        m = {}
        for line in open(p, encoding="utf-8"):
            if line.startswith("#"):
                continue
            c = line.rstrip("\n").split("\t")
            m[(c[0], c[1])] = (c[2], c[3], c[4])
        return m
    a, b = load(f101), load(os.path.join(d, name + ".110.tsv"))
    cnt = collections.Counter()
    for k in sorted(set(a) | set(b)):
        if k not in a or k not in b:
            cnt["片方だけ"] += 1
            continue
        v, std, raw = a[k]
        new = b[k][1]
        if new == std:
            cnt["std と同じ"] += 1
        elif new == raw:
            cnt["raw と同じ"] += 1
        else:
            cnt["違う"] += 1
            key = (name.split("--")[1].rsplit("-", 1)[0], std, new)
            diffs[key] += 1
            where.setdefault(key, "%s %s!%s「%s」" % (name, k[0], k[1], v))
    total.update(cnt)
    print("%-40s %s" % (name, dict(cnt)))
print("== 合計", dict(total))
print("== 違うもの（帳票、1.0.1 std → 1.1.0、セル数、例）")
for (rep, std, new), n in sorted(diffs.items()):
    print("%s\t%s → %s\t%d\t%s" % (rep, std, new, n, where[(rep, std, new)]))
