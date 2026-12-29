# iFAX のファイルを 1 バイトずつ読み、DB の書き出し（dump-sql の TSV）と比べる。 python ix.py <out> <ファイル> [グループコード…]
import sys, os, collections, re
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R036"))
from fb import tsv, num
def fit(s, w):
    b = b""
    for ch in s:
        e = ch.encode("cp932", "replace") if ord(ch) < 0x10000 else b"??"
        # サロゲートペアは 1 文字ずつ数えられる
        for x in ([e] if ord(ch) < 0x10000 else [b"?", b"?"]):
            if len(b) + len(x) > w: return b.ljust(w)
            b += x
    return b.ljust(w)
def main(o, path, groups):
    bad = []; b = open(path, "rb").read(); L = b.split(b"\r\n")
    if L[-1] != b"": bad.append("末尾が CRLF でない")
    L = L[:-1]
    if L[0] != b"#GLIST-D*:": bad.append(f"見出し {L[0]}")
    K = {r["ID_Kaiin"]: r for r in tsv(o+"/kaiin.tsv")}; F = {r["ID_Kaihi"]: r for r in tsv(o+"/kaihi.tsv")}; G = {r["ID_iFax"]: num(r["CD_iFax"]) for r in tsv(o+"/ifax.tsv")}; I = {r["ID_Iryokikan"]: r for r in tsv(o+"/irk.tsv")}
    E = []
    for r in tsv(o+"/kk.tsv"):
        k, f = K.get(r["ID_Kaiin"]), F.get(r["ID_Kaihi"])
        if not k or not f or k["Kaiin_TypeZaiseki"] == "3": continue
        g = G.get(f["Kaihi_BankIfax"])
        if g is None or (groups and g not in groups): continue
        s = k["Kaiin_FaxSofusaki"] == "True"; i = I.get(k["ID_Iryokikan"])
        fax = re.sub(r"\D", "", (i["IRK_Fax1"] if i else "") if s else k["Kaiin_Fax"]) or "9999999999"
        E.append((g, num(k["CD_Kaiin"]), f"{g:02d},{fax},".encode() + fit((i["IRK_Name"] if i else "").strip(), 20) + b"/" + fit(k["Kaiin_Name"].strip(), 34) + "様/".encode("cp932") + f"{num(k['CD_Kaiin']):06d}".encode()))
    E.sort(key=lambda x: x[:2])
    dec = lambda b: b.decode('cp932', 'replace')   # 同じ字に 2 つのコードがあるので、文字に戻して比べる
    if [dec(e[2]) for e in E] != [dec(b) for b in L[1:]]:
        bad.append(f"行 {len(L)-1} 期待 {len(E)}"); bad += [f"{a!r} 期待 {x[2]!r}" for a, x in zip(L[1:], E) if dec(a) != dec(x[2])][:5]
    ln = collections.Counter(len(x) - len(x.split(b",")[1]) for x in L[1:]); fx = collections.Counter(len(x.split(b",")[1]) for x in L[1:])
    print(path.split("/")[-1], len(L)-1, "行 グループごと", dict(collections.Counter(x[:2].decode() for x in L[1:])), "番号を除く長さ", dict(ln), "番号の桁", dict(fx), "完全に同じ行の重なり", sum(n-1 for n in collections.Counter(L[1:]).values()))
    print("  3 つに分かれない行（,）", sum(x.count(b",") != 2 for x in L[1:]), "（/）", sum(x[2:].count(b"/") != 2 for x in L[1:]), " '?' を含む行", sum(b"?" in x for x in L[1:]))
    for x in bad: print("  NG", x)
    if not bad: print("  ok すべての行が DB と一致")
    return not bad
if __name__ == "__main__": sys.exit(0 if main(sys.argv[1], sys.argv[2], [int(x) for x in sys.argv[3:]]) else 1)
