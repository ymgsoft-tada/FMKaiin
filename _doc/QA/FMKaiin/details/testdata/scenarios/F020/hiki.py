"""引落データの全行を、会費設定・調整・会費マスターから計算した行と 1 行ずつ比べる部品（F020・F021）。
読むのは QaJet dump で書き出した表（base = 操作の前、after = 操作の後）。アプリの結果からは期待値を作らない。
使い方: python hiki.py <base の表のフォルダー> <after の表のフォルダー> <作った月 2027/01,2027/02> [会員コード,…（個別再作成したときだけ）]
"""
import csv, os, sys
from collections import Counter, defaultdict

def load(d, t):
    with open(os.path.join(d, t + ".tsv"), encoding="utf-8", newline="") as f:
        lines = f.read().split("\n")
    h = lines[0].split("\t")
    return [dict(zip(h, x.split("\t"))) for x in lines[1:] if x]

def make(d, ym, only=None):
    """期待する行の並び [(会員コード, 会費コード, 金額, 支払方法)]。支払方法は会費設定の行ごと（QA-002 の会員は差になる）"""
    fee = {r["ID_Kaihi"]: r for r in load(d, "t_kaihi")}
    st, ch = defaultdict(list), defaultdict(list)
    for r in load(d, "t_kaiin_kaihi"): st[r["ID_Kaiin"]].append(r)
    for r in load(d, "t_kaiin_chosei"): ch[r["ID_Kaiin"]].append(r)
    out, m = [], int(ym[5:7])
    for k in sorted(load(d, "t_kaiin"), key=lambda r: int(r["CD_Kaiin"])):
        cd = int(k["CD_Kaiin"])
        if only and cd not in only: continue
        leave = k["Kaiin_DateTaikai"]
        target = k["Kaiin_TypeZaiseki"] != "3" or (leave != "NULL" and ym <= leave[:7])
        rows = []
        if target:
            for s in st[k["ID_Kaiin"]]:
                rows.append([cd, int(fee[s["ID_Kaihi"]]["CD_Kaihi"]), fee[s["ID_Kaihi"]]["Kaihi_GetsugakuCost%d" % m], s["KaihiShiharai"], False])
        n = len(rows)
        for c in ch[k["ID_Kaiin"]]:
            if c["KCS_DateYM"][:7] != ym: continue
            code = int(fee[c["ID_Kaihi"]]["CD_Kaihi"])
            hit = [r for r in rows[:n] if r[1] == code]
            if hit and not any(r[4] for r in hit):
                hit[0][2:] = [c["KCS_Cost"], c["KCS_Shiharai"], True]
            else:
                rows.append([cd, code, c["KCS_Cost"], c["KCS_Shiharai"], True])
        out += [(r[0], r[1], "0" if r[2] == "NULL" else r[2], r[3]) for r in rows]  # 月額が空の会費は 0 円
    return out

def actual(d, ym, only=None):
    cd = {r["ID_Kaiin"]: int(r["CD_Kaiin"]) for r in load(d, "t_kaiin")}
    fee = {r["ID_Kaihi"]: int(r["CD_Kaihi"]) for r in load(d, "t_kaihi")}
    rows = [r for r in load(d, "t_hikiotoshi") if r["Hiki_DateYM"][:7] == ym and (not only or cd[r["ID_Kaiin"]] in only)]
    rows.sort(key=lambda r: int(r["ID_Auto"]))
    return [(cd[r["ID_Kaiin"]], fee.get(r["ID_Kaihi"], -1), r["Hiki_Cost"], r["Hiki_Shiharai"]) for r in rows], rows

def main():
    base, after, months = sys.argv[1], sys.argv[2], [m for m in sys.argv[3].split(",") if m]
    only = [int(x) for x in sys.argv[4].split(",")] if len(sys.argv) > 4 else None
    ng = 0
    def ck(label, ok, more=""):
        nonlocal ng
        ng += not ok
        print(("ok " if ok else "NG ") + label + (" : " + more if not ok else ""))
    for ym in months:
        e, (a, raw) = make(after, ym, only), actual(after, ym, only)
        ce, ca = Counter(e), Counter(a)
        ck("%s: 期待 %d 行・%s 円と、1 行ずつ同じ" % (ym, len(e), sum(float(r[2]) for r in e if r[2] != "NULL")), ce == ca, "期待だけ %s / 実際だけ %s" % (sorted((ce - ca).elements())[:12], sorted((ca - ce).elements())[:12]))
        ck("%s: 並びも同じ（会員コード順、会費設定の順）" % ym, [x[:3] for x in e] == [x[:3] for x in a])
        ck("%s: 月の 1 日、備考は空" % ym, all(r["Hiki_DateYM"][8:] == "01 00:00:00" and r["Hiki_Memo"] == "NULL" for r in raw))
    cd = {r["ID_Kaiin"]: int(r["CD_Kaiin"]) for r in load(after, "t_kaiin")}
    hb, ha = load(base, "t_hikiotoshi"), load(after, "t_hikiotoshi")
    rest = lambda rows: {r["ID_Auto"]: tuple(r.values()) for r in rows if r["Hiki_DateYM"][:7] not in months or (only and cd[r["ID_Kaiin"]] not in only)}
    b, a = rest(hb), rest(ha)
    d = [(b.get(k), a.get(k)) for k in sorted(set(b) | set(a), key=int) if b.get(k) != a.get(k)]
    ck("作った所のほかの %d 行は、最終更新まで 1 つも変わらない" % len(b), not d, "違い %d 件 %s" % (len(d), d[:8]))
    ids = Counter(r["ID_Hikiotoshi"] for r in ha)
    ck("引落データの ID に重複が無い", max(ids.values()) == 1, str([k for k, v in ids.items() if v > 1][:5]))
    for t in ("t_kaiin", "t_kaiin_kaihi", "t_kaiin_chosei", "t_kaihi"):
        ck(t + " は変わらない", load(base, t) == load(after, t))
    return ng

if __name__ == "__main__":
    sys.exit(1 if main() else 0)
