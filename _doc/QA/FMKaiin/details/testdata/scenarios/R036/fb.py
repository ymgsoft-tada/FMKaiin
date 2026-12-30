# 全銀（預金口座振替・120 バイト）のファイルを 1 バイトずつ読み、DB の書き出し（dump-sql の TSV）と比べる。
# 使い方: python fb.py <作業フォルダーの out> <FB のファイル> <月度 yyyy/MM> <MMDD>
import csv, sys, os, collections
csv.field_size_limit(10**8)
def tsv(p):
    with open(p, encoding="utf-8") as f:
        L = f.read().split("\n")
    h = L[0].split("\t"); return [dict(zip(h, r.split("\t"))) for r in L[1:] if r and len(r.split("\t")) == len(h)]
OKCH = set(b"0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ ()-./\\,") | set(range(0xA6, 0xA7)) | set(range(0xB1, 0xE0)) | {0xA2, 0xA3}
F_HEAD = [("区分",1,"N"),("種別",2,"N"),("コード区分",1,"N"),("委託者コード",10,"N"),("委託者名",40,"C"),("引落日",4,"N"),("銀行",4,"N"),("銀行名",15,"C"),("支店",3,"N"),("支店名",15,"C"),("種目",1,"N"),("口座",7,"N"),("ダミー",17,"S")]
F_DATA = [("区分",1,"N"),("銀行",4,"N"),("銀行名",15,"C"),("支店",3,"N"),("支店名",15,"C"),("ダミー",4,"S"),("種目",1,"N"),("口座",7,"N"),("名義",30,"C"),("金額",10,"N"),("新規",1,"N"),("顧客",20,"N"),("結果",1,"S"),("ダミー2",8,"S")]
F_TRAIL = [("区分",1,"N"),("件数",6,"N"),("金額",12,"N"),("済件数",6,"N"),("済金額",12,"N"),("不能件数",6,"N"),("不能金額",12,"N"),("ダミー",65,"S")]
F_END = [("区分",1,"N"),("ダミー",119,"S")]
def cut(r, F):
    o, d = 0, {}
    for n, w, k in F: d[n] = r[o:o+w]; o += w
    assert o == 120, o
    return d
def parse(path, bad):
    b = open(path, "rb").read()
    if not b.endswith(b"\r\n"): bad.append("末尾が CRLF でない")
    recs = b.split(b"\r\n")[:-1]
    if any(b"\n" in r or b"\r" in r for r in recs): bad.append("CRLF 以外の改行")
    if b[:3] == b"\xef\xbb\xbf": bad.append("BOM")
    for i, r in enumerate(recs):
        if len(r) != 120: bad.append(f"{i+1} 行め {len(r)} バイト")
    kinds = "".join(chr(r[0]) for r in recs)
    if kinds != "1" + "2" * (len(recs) - 3) + "89": bad.append("区分の並び " + kinds[:5] + "…" + kinds[-3:])
    out = []
    for i, r in enumerate(recs):
        F = {49: F_HEAD, 50: F_DATA, 56: F_TRAIL, 57: F_END}[r[0]]
        if len(r) != 120: out.append(None); continue
        d = cut(r, F); out.append(d)
        for n, w, k in F:
            v = d[n]
            if k == "N" and not v.isdigit(): bad.append(f"{i+1} 行め {n} が数字でない {v!r}")
            if k == "S" and v.strip(b" "): bad.append(f"{i+1} 行め {n} が空白でない {v!r}")
            if k == "C":
                x = bytes(c for c in v if c not in OKCH)
                if x: bad.append(f"字種 {i+1} 行め {n}「{v.decode('cp932','replace').rstrip()}」使えない字 {x.decode('cp932','replace')!r}")
                if v.startswith(b" ") and v.strip(): bad.append(f"{i+1} 行め {n} が左詰めでない")
    return b, out
def num(s): return int(float(s)) if s not in ("", None) else None
def check(out, path, ym, mmdd, bank_id=None):
    bad, info = [], []
    b, R = parse(path, bad)
    kaiin = {r["ID_Kaiin"]: r for r in tsv(out + "/kaiin.tsv")}
    banks = {(num(r["BCD_Code"]), num(r["BCD_CodeShiten"])): r for r in tsv(out + "/bank.tsv")}
    bname = {}
    for (c, s), r in sorted(banks.items()): bname.setdefault(c, r["BCD_NameFurigana"])
    H = [r for r in tsv(out + "/hiki.tsv") if r["Hiki_DateYM"][:7] == ym]
    G = collections.OrderedDict()
    for r in H:
        s = num(r["Hiki_Shiharai"])
        if s in (1, 2, 3): G[(r["ID_Kaiin"], s)] = G.get((r["ID_Kaiin"], s), 0) + num(r["Hiki_Cost"])
    exp = sorted([(num(kaiin[k]["CD_Kaiin"]), s, c, kaiin[k]) for (k, s), c in G.items() if c > 0], key=lambda x: x[:2])
    D = R[1:-2]
    if len(D) != len(exp): bad.append(f"件数 {len(D)} 期待 {len(exp)}")
    for d, (cd, s, c, k) in zip(D, exp):
        if d is None: continue
        t = lambda n: d[n].decode("cp932")
        E = {"顧客": f"{cd:020d}", "金額": f"{c:010d}", "銀行": f"{num(k[f'Kaiin_BankCode{s}']):04d}", "支店": f"{num(k[f'Kaiin_BankShitenCode{s}']):03d}",
             "種目": k[f"Kaiin_BankKozaType{s}"], "口座": k[f"Kaiin_BankKozaNo{s}"].rjust(7, "0"), "名義": k[f"Kaiin_BankKozaName{s}"].ljust(30)[:30],
             "銀行名": bname.get(num(k[f"Kaiin_BankCode{s}"]), "").ljust(15)[:15], "支店名": (banks.get((num(k[f"Kaiin_BankCode{s}"]), num(k[f"Kaiin_BankShitenCode{s}"]))) or {"BCD_NameShitenFurigana": ""})["BCD_NameShitenFurigana"].ljust(15)[:15], "新規": "0"}
        for n, v in E.items():
            if t(n) != v: bad.append(f"会員 {cd} 支払 {s} {n}: 出力 {t(n)!r} 期待 {v!r}")
    h, tr = R[0], R[-2]
    tot = sum(int(d["金額"]) for d in D if d)
    if int(tr["件数"]) != len(D) or int(tr["金額"]) != tot: bad.append("トレーラーが合わない")
    if tot != sum(x[2] for x in exp): bad.append("合計が DB と合わない")
    if any(int(tr[n]) for n in ("済件数", "済金額", "不能件数", "不能金額")): bad.append("済・不能が 0 でない")
    if h["引落日"].decode() != mmdd: bad.append("引落日 " + h["引落日"].decode())
    print(f"{os.path.basename(path)}: {len(b)} バイト {len(R)} レコード データ {len(D)} 件 {tot:,} 円 / ヘッダー " + "|".join(v.decode("cp932").rstrip() for v in h.values()))
    dup = collections.Counter((d["銀行"], d["支店"], d["種目"], d["口座"]) for d in D if d)
    print("  同じ口座に 2 件以上:", [(b"-".join(k).decode(), n) for k, n in dup.items() if n > 1][:5])
    for x in bad: print("  NG", x)
    if not bad: print("  ok すべての欄が DB と一致")
    return not bad
def check_expected(path, csvpath, ym):
    """FB のデータの件数と、会員ごとの金額を、期待値の CSV（testdata/expected/<組>/hikiotoshi_kaiin.csv。流した後の DB ではない）と比べる。
    check() は流した後の DB と比べるので、アプリが作った引落データの行が誤っていても、FB がその行と合っていれば NG にならない（会員 5001、QA-002）。
    期待値は、会員×口座（支払 1〜3）の合計が 0 円より多いものを 1 件とする（check() と同じ決まり）。FB の中では口座の番号が分からないので、
    同じ会員の件は、金額の並びで比べる"""
    bad = []
    b, R = parse(path, bad)
    bad = []  # 字の形の NG は check() が出すので、ここでは件数と金額だけを見る
    exp = collections.defaultdict(list)
    with open(csvpath, encoding="utf-8-sig", newline="") as f:
        for r in csv.DictReader(f):
            if r["月度"] != ym: continue
            for col in ("口座①", "口座②", "口座③"):
                if int(r[col]) > 0: exp[int(r["会員コード"])].append(int(r[col]))
    got = collections.defaultdict(list)
    for d in R[1:-2]:
        if d is not None: got[int(d["顧客"])].append(int(d["金額"]))
    for cd in sorted(set(got) | set(exp)):
        g = sorted(got.get(cd, [])); e = sorted(exp.get(cd, []))
        if g != e: bad.append(f"期待値 会員 {cd} の金額: 出力 {g} 期待 {e}")
    tot = sum(sum(v) for v in got.values()); etot = sum(sum(v) for v in exp.values())
    if tot != etot: bad.append(f"期待値 合計: 出力 {tot} 期待 {etot}")
    print(f"{os.path.basename(path)}: 期待値の CSV と比べた {sum(len(v) for v in exp.values())} 件 {etot:,} 円")
    for x in bad: print("  NG", x)
    if not bad: print("  ok 件数と金額が期待値と一致")
    return not bad
if __name__ == "__main__":
    a = sys.argv; sys.exit(0 if check(a[1], a[2], a[3], a[4]) else 1)
