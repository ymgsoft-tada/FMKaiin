# G4-F020-qa001-chain: 打ち間違えて直して作った 2027/01・2027/02 の、FB データと徴収明細書（Excel）を期待値と比べる。引数は作業フォルダー
#   期待値は testdata/expected/demo（アプリの結果からは作らない）
import csv, os, re, sys, zipfile
import xml.etree.ElementTree as ET

W = sys.argv[1]
O = os.path.join(W, "out")
EXP = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "expected", "demo")
ng = False
def ck(name, ok, detail):
    global ng
    print(("ok " if ok else "NG ") + name + " " + detail)
    ng = ng or not ok
def exp(n):
    with open(os.path.join(EXP, n), encoding="utf-8-sig", newline="") as f:
        return list(csv.DictReader(f))

month = {r["月度"]: r for r in exp("hikiotoshi_month.csv")}
kaiin = {(r["月度"], int(r["会員コード"])): r for r in exp("hikiotoshi_kaiin.csv")}

# ---- FB データ（全銀の口座振替。1 件 120 バイト。トレーラーは 8 で始まり、件数 6 桁・金額 12 桁）
for ym, d in (("2027/01", "0125"), ("2027/02", "0225")):
    p = os.path.join(O, "fb-%s.TXT" % ym.replace("/", "-"))
    if not os.path.exists(p):
        ck("FB " + ym, False, "期待 ファイルがある / 実際 無い"); continue
    recs = [r for r in open(p, "rb").read().split(b"\r\n") if r]
    head = [r for r in recs if r[:1] == b"1"]
    data = [r for r in recs if r[:1] == b"2"]
    trl = [r for r in recs if r[:1] == b"8"]
    ck("FB %s の長さ" % ym, all(len(r) == 120 for r in recs), "期待 すべて 120 バイト")
    ck("FB %s のヘッダーの引落日" % ym, len(head) == 1 and head[0][54:58] == d.encode(), "期待 %s / 実際 %s" % (d, head[0][54:58] if head else None))
    n, amt = len(data), sum(int(r[80:90]) for r in data)
    en, ea = int(month[ym]["FBの件数"]), int(month[ym]["FBの金額"])
    ck("FB %s の件数" % ym, n == en, "期待 %d / 実際 %d" % (en, n))
    ck("FB %s の金額" % ym, amt == ea, "期待 %d / 実際 %d" % (ea, amt))
    if trl:
        ck("FB %s のトレーラー" % ym, int(trl[0][1:7]) == en and int(trl[0][7:19]) == ea, "期待 %d 件・%d 円 / 実際 %s" % (en, ea, trl[0][1:19]))

# ---- 徴収明細書（Excel）。支払方法ごとのシートの、明細の行の 1 月（B）・2 月（C）の和
NS = {"m": "http://schemas.openxmlformats.org/spreadsheetml/2006/main",
      "r": "http://schemas.openxmlformats.org/officeDocument/2006/relationships"}
def book(p):
    z = zipfile.ZipFile(p)
    ss = []
    if "xl/sharedStrings.xml" in z.namelist():
        for si in ET.fromstring(z.read("xl/sharedStrings.xml")).findall("m:si", NS):
            ss.append("".join(t.text or "" for t in si.iter("{%s}t" % NS["m"])))
    rel = {r.get("Id"): r.get("Target") for r in ET.fromstring(z.read("xl/_rels/workbook.xml.rels"))}
    out = {}
    for sh in ET.fromstring(z.read("xl/workbook.xml")).find("m:sheets", NS):
        t = rel[sh.get("{%s}id" % NS["r"])].lstrip("/")
        t = t if t.startswith("xl/") else "xl/" + t
        cells = {}
        for c in ET.fromstring(z.read(t)).iter("{%s}c" % NS["m"]):
            v = c.find("m:v", NS)
            isv = c.find("m:is", NS)
            if c.get("t") == "s" and v is not None:
                val = ss[int(v.text)]
            elif c.get("t") == "inlineStr" and isv is not None:
                val = "".join(x.text or "" for x in isv.iter("{%s}t" % NS["m"]))
            else:
                val = v.text if v is not None else None
            cells[c.get("r")] = val
        out[sh.get("name")] = cells
    return out
def num(v):
    try: return float(v)
    except (TypeError, ValueError): return 0.0
COL = {"1": "口座①", "2": "口座②", "3": "口座③", "現金": "現金"}
for cd in (10001, 10002):
    p = os.path.join(O, "meisai-2027-%06d.xlsx" % cd)
    if not os.path.exists(p):
        ck("明細書 %06d" % cd, False, "期待 ファイルがある / 実際 無い"); continue
    b = book(p)
    seen = set()
    for name, cells in b.items():
        s = name.split("_")[-1]
        if s not in COL: continue
        seen.add(COL[s])
        last = None
        for r in range(16, 200):
            if cells.get("A%d" % r) == "【合計】":
                last = r; break
        if last is None:
            ck("明細書 %06d %s" % (cd, name), False, "期待 【合計】の行がある"); continue
        for col, ym in (("B", "2027/01"), ("C", "2027/02")):
            got = sum(num(cells.get("%s%d" % (col, r))) for r in range(16, last))
            e = num(kaiin[(ym, cd)][COL[s]])
            ck("明細書 %06d %s の %s" % (cd, name, ym), got == e, "期待 %d / 実際 %d（明細の行の和）" % (e, got))
            tv = cells.get("%s%d" % (col, last))
            if tv is not None:
                ck("明細書 %06d %s の %s 【合計】" % (cd, name, ym), num(tv) == e, "期待 %d / 実際 %s" % (e, tv))
    for c in ("口座①", "口座②", "口座③", "現金"):
        if num(kaiin[("2027/01", cd)][c]) > 0:
            ck("明細書 %06d の %s のシート" % (cd, c), c in seen, "期待 ある")
sys.exit(1 if ng else 0)
