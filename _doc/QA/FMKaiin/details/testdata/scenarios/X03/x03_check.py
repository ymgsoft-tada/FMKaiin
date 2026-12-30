"""X03 1 年の業務の出力を、毎月の表の書き出し（out/mMM）から計算した期待値と、不変条件（product-model.md の INV-）に照らす。
使い方: python x03_check.py <作業フォルダー> [最後の月]（PyMuPDF の入った Python。QA の testdata/scenarios の下に置いて使う。
  ほかの場所から使うときは、環境変数 QA_SCEN に testdata/scenarios の場所を入れる）

期待値はアプリの結果からは作らない。その月の引落を作った直後の会員・会費設定・調整・会費マスターから、F020 の hiki.py で行を計算し、
金額の集め方は QaDb.cs（総合振込・納付書）と同じ決まりで足す。読むのは同じ回の担当の道具（R014・R036・R030・R015・R006）。
最後に「月ごとの表」を出す（月・作った行・全行の合計・口座分・FB・総合振込・依頼書・納付書・NG の数）。
"""
import collections
import contextlib
import io
import os
import re
import shutil
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
SCEN = os.environ.get("QA_SCEN") or os.path.join(HERE, "..")
if not os.path.isdir(os.path.join(SCEN, "R014")):  # 作業の写しから使うとき
    SCEN = "d:/client/ymg_net4.6/Ishikai/FMKaiin/_doc/QA/FMKaiin/details/testdata/scenarios"
for d in ("R014", "F020", "R015", "R006", "R030", "R036", os.path.join("..", "tools")):
    sys.path.insert(0, os.path.join(SCEN, d))
import fb  # noqa: E402
import hiki  # noqa: E402
import pdf_rep  # noqa: E402
import r006_check  # noqa: E402
import r014_check  # noqa: E402
import r015_lib  # noqa: E402
from xlsx_read import rd  # noqa: E402

WORK = sys.argv[1]
LAST = int(sys.argv[2]) if len(sys.argv) > 2 else 12
OUT = os.path.join(WORK, "out")
PAYNAME = {"1": "口座①", "2": "口座②", "3": "口座③", "9": "現金", "0": "支払方法なし"}
ISHISHIN, FEE_OTHER = 2304, 200  # QaDb.cs と同じ（医師信用組合は手数料 0、ほかの銀行は定額）


def load(d, t):
    """dump-sql の TSV を読む。空の欄は、hiki.py に合わせて NULL にする"""
    with open(os.path.join(d, t + ".tsv"), encoding="utf-8", newline="") as f:
        lines = f.read().split("\n")
    h = lines[0].split("\t")
    return [{k: (v if v != "" else "NULL") for k, v in zip(h, x.split("\t"))} for x in lines[1:] if x]


hiki.load = load
r014 = r014_check.Checker(WORK, "demo")
r014.kaiin, r014.month, r014.furikomi = {}, {}, {}
NG = {}  # 月 → NG の数
rows_by_month, fee_by_code = {}, {}
table = []


def tag(key, fn):
    n = r014.ng
    fn()
    NG[key] = NG.get(key, 0) + r014.ng - n


ck = r014.check


def i(x):
    return int(float(x)) if x not in ("NULL", "", None) else 0


def expect_month(m):
    ym = "2027/%02d" % m
    d = os.path.join(OUT, "m%02d" % m)
    exp = hiki.make(d, ym)
    act, raw = hiki.actual(d, ym)
    nz = lambda xs: [(a, b, i(c), str(e)) for a, b, c, e in xs]  # 金額は 0 と 0.0000 をそろえる
    ce, ca = collections.Counter(nz(exp)), collections.Counter(nz(act))
    ck("%s: 引落データ ＝ 会費設定・調整から計算した行（INV-01・INV-04。期待 %d 行）" % (ym, len(exp)), [], [("期待だけ", sorted((ce - ca).elements())), ("実際だけ", sorted((ca - ce).elements()))] if ce != ca else [])
    ck("%s: 年月は 1 日・支払方法 0 の行が無い（INV-07・INV-67）" % ym, [], [r["ID_Auto"] for r in raw if not r["Hiki_DateYM"].endswith("/01") or r["Hiki_Shiharai"] in ("0", "NULL")])
    fees = {r["CD_Kaihi"]: r for r in load(d, "t_kaihi")}
    fee_by_code[m] = fees
    kaiin = {int(r["CD_Kaiin"]): r for r in load(d, "t_kaiin")}
    rows = [(cd, str(code), i(cost), str(pay)) for cd, code, cost, pay in exp]
    rows_by_month[m] = (rows, kaiin, load(d, "t_kaiin_kaihi"), fees)
    per = {}
    for cd, code, cost, pay in rows:
        p = per.setdefault(cd, dict.fromkeys(PAYNAME.values(), 0))
        p[PAYNAME[pay]] += cost
    r014.kaiin[ym] = per
    tot = dict.fromkeys(PAYNAME.values(), 0)
    g = collections.OrderedDict()
    for cd, code, cost, pay in rows:
        tot[PAYNAME[pay]] += cost
        if pay in ("1", "2", "3"):
            g[(cd, pay)] = g.get((cd, pay), 0) + cost
    tot["FBの件数"] = sum(1 for v in g.values() if v > 0)
    tot["FBの金額"] = sum(v for v in g.values() if v > 0)
    tot["マイナスの合計"] = sum(v for v in g.values() if v < 0)
    tot["全行"] = sum(r[2] for r in rows)
    tot["口座分"] = sum(r[2] for r in rows if r[3] in ("1", "2", "3"))
    r014.month[ym] = tot
    # 総合振込: 会費属性 × 振込先。26→25、34→33 を合算。0 円の行は出さない
    fu = collections.OrderedDict()
    for cd, code, cost, pay in rows:
        if pay not in ("1", "2", "3"):
            continue
        f = fees[code]
        z = {26: 25, 34: 33}.get(i(f["Kaihi_Zokusei"]), i(f["Kaihi_Zokusei"]))
        no = f["Kaihi_BankKozaNo"].strip().lstrip("0") if f["Kaihi_BankKozaNo"] != "NULL" else ""
        has = i(f["Kaihi_BankCode"]) != 0 and no != ""
        key = (z, i(f["Kaihi_BankCode"]) if has else 0, i(f["Kaihi_BankCodeShiten"]) if has else 0, no if has else "")
        fu[key] = fu.get(key, 0) + cost
    r014.furikomi[ym] = [{"会費属性": k[0], "金額": v, "手数料": 0 if k[1] in (0, ISHISHIN) else FEE_OTHER} for k, v in fu.items() if v != 0]
    return rows, raw


# ---- 月ごと
prev_raw = {}
for m in range(1, LAST + 1):
    ym, t = "2027/%02d" % m, "2027%02d" % m
    print("## " + ym)
    res = {}
    tag(m, lambda: res.setdefault("x", expect_month(m)))
    rows, raw = res["x"]
    prev_raw[m] = {r["ID_Auto"]: tuple(r.values()) for r in raw}
    tag(m, lambda: r014.kakunin("k-" + t))
    tag(m, lambda: r014.kakunin("k-%s-koza" % t))
    tag(m, lambda: r014.grid(ym, "k-" + t))
    tag(m, lambda: r014.fb(ym, "k-%s-koza" % t))
    tag(m, lambda: r014.souhuri(ym, "k-%s-koza" % t))
    # FB を会員の画面の口座（その月の表）と 1 バイトずつ比べる（R036 の fb.py。INV-14）
    fbd = os.path.join(WORK, "_x03", "m%02d" % m)
    if not os.path.exists(os.path.join(OUT, "m00", "t_bank_code.tsv")):
        print("note m00/t_bank_code.tsv が無いので、fb.py の照合を飛ばす")
        table.append([ym, len(rows), r014.month[ym]["全行"], r014.month[ym]["口座分"], (r014.month[ym]["FBの件数"], r014.month[ym]["FBの金額"])])
        continue
    os.makedirs(fbd, exist_ok=True)
    for a, b in (("t_kaiin", "kaiin"), ("t_hikiotoshi", "hiki")):
        shutil.copy(os.path.join(OUT, "m%02d" % m, a + ".tsv"), os.path.join(fbd, b + ".tsv"))
    shutil.copy(os.path.join(OUT, "m00", "t_bank_code.tsv"), os.path.join(fbd, "bank.tsv"))
    buf = io.StringIO()
    with contextlib.redirect_stdout(buf):
        fb.check(fbd, os.path.join(OUT, "fb-%s.txt" % t), ym, "%02d25" % m)
    bad = [x.strip()[3:] for x in buf.getvalue().splitlines() if x.startswith("  NG ")]
    # 名義の使えない字（小書きのカナ）は、別の確かめに分ける。どちらも、期待は「違いが無い」
    small = [x for x in bad if re.search("使えない字 .[ｧｨｩｪｫｬｭｮｯ]", x)]
    tag(m, lambda: ck("FB %s: 全部の欄が、その月の会員の口座と引落データに一致（fb.py。名義の小書きのカナは次の確かめ）" % ym, [], [x for x in bad if x not in small]))
    tag(m, lambda: ck("FB %s: 口座名義に、FB データで使えない字（小書きのカナ）が無い（QA-159）" % ym, [], small))
    table.append([ym, len(rows), r014.month[ym]["全行"], r014.month[ym]["口座分"], (r014.month[ym]["FBの件数"], r014.month[ym]["FBの金額"])])

# ---- 振込依頼書（INV-32・34）と納付書（INV-36・37・39）
def koza_by_attr(rows, fees):
    e = collections.Counter()
    for cd, code, cost, pay in rows:
        if pay in ("1", "2", "3"):
            n = i(fees[code]["Kaihi_Zokusei"])
            e[25 if n == 26 else n] += cost
    return e


m00 = os.path.join(OUT, "m00")
dec = [r for r in load(m00, "t_hikiotoshi") if r["Hiki_DateYM"].startswith("2026/12")]
fees0 = {r["ID_Kaihi"]: r for r in load(m00, "t_kaihi")}
dec_rows = [(0, fees0[r["ID_Kaihi"]]["CD_Kaihi"], i(r["Hiki_Cost"]), r["Hiki_Shiharai"]) for r in dec]
attr_month = {0: koza_by_attr(dec_rows, {r["CD_Kaihi"]: r for r in fees0.values()})}
for m in range(1, LAST + 1):
    attr_month[m] = koza_by_attr(rows_by_month[m][0], rows_by_month[m][3])


def num(x):
    return None if x in (None, "") else float(x)


for m in range(1, LAST + 1):
    ym, t = "2027/%02d" % m, "2027%02d" % m

    def irai():
        o = rd(os.path.join(OUT, "irai-%s.xlsx" % t))[0]
        c = o["振込依頼書"][0]
        for k in range(0, m + 1):
            col = chr(65 + 7 + k)
            e = attr_month[k]
            exp = {n: float(e[n]) for n in range(1, 41)}
            act = {r - 4: num(c.get(col + str(r), (None,))[0]) for r in range(5, 45)}
            label = "2026/12" if k == 0 else "2027/%02d" % k
            ck("振込依頼書 %s の %s の列 ＝ その月の口座分の属性ごとの和（前の月は作った時と同じ。INV-29）" % (ym, label), {}, {n: (exp[n], act[n]) for n in exp if exp[n] != act[n]})
        col = chr(65 + 7 + m)
        tot = sum(num(c.get(col + str(r), (None,))[0]) or 0 for r in range(5, 45))
        extra = num(c.get("Y5", (None,))[0]) or 0
        ck("振込依頼書 %s: 当月の合計 ＋ 行の無い会費の引落 ＝ 総合振込の合計（口座分。INV-32）" % ym, float(r014.month[ym]["口座分"]), tot + extra)
        # 年合計の式は、開いたときに Excel が計算し直す（fullCalcOnLoad）。保存された値は 0 なので、式の形を見る
        ck("振込依頼書 %s: 年合計の式が 1〜12 月の和（前年 12 月を含まない。INV-34）" % ym, "SUM(I5:T5)", (c.get("U5") or (None, ""))[1])
        fee = sum(num(c.get("V%d" % r, (None,))[0]) or 0 for r in range(5, 45))
        fuf = sum(x["手数料"] for x in r014.furikomi[ym])
        print("note 振込依頼書 %s: 手数料 依頼書 %s / 総合振込 %s（INV-33 は要確認 ⑥）" % (ym, fee, fuf))

    tag(m, irai)
    rows, kaiin, kk, fees = rows_by_month[m]
    byid = {r["ID_Kaihi"]: r for r in fees.values()}
    sett = collections.defaultdict(set)
    cd_of = {r["ID_Kaiin"]: int(r["CD_Kaiin"]) for r in kaiin.values()}
    for s in kk:
        sett[cd_of[s["ID_Kaiin"]]].add(byid[s["ID_Kaihi"]]["CD_Kaihi"])
    zok = {1: "日医", 2: "県医", 3: "市医"}
    for z in (1, 2, 3):
        def nof(z=z):
            o = rd(os.path.join(OUT, "nof-%s-%d.xlsx" % (t, z)))[0]
            ck("納付書 %s-%d: シートの名前" % (ym, z), ["2027年%d月" % m], list(o))
            c = list(o.values())[0][0]
            a, r = [], 6
            while c.get("D%d" % r, (None, None))[1] is None and r < 300:
                if c.get("A%d" % r, (None,))[0]:
                    a.append((c["A%d" % r][0].strip("　"), num(c["B%d" % r][0]), num(c["C%d" % r][0]), num(c["D%d" % r][0])))
                r += 1
            tr = lambda s: s[2:] if s.startswith(zok[z]) else s
            kb, adj = collections.Counter(), collections.Counter()
            g = collections.OrderedDict()
            for cd, code, cost, pay in rows:
                f = fees[code]
                if i(f["Kaihi_Zokusei"]) != z:
                    continue
                if f["Kaihi_KaihiType"] == "1":
                    x = g.setdefault(code, [set(), 0])
                    if code in sett[cd]:
                        x[0].add(cd)
                    x[1] += cost
                elif cost != 0:
                    adj[(f["Kaihi_Name"], cost)] += 1
            for code, (mem, s) in g.items():
                if code.endswith("9999") and s == 0:
                    continue
                kb[(tr(fees[code]["Kaihi_Name"]), float(i(fees[code]["Kaihi_GetsugakuCost%d" % m])), float(len(mem)), float(s))] += 1
            ac = collections.Counter(a)
            ea = sorted((float(c1), float(n), float(c1 * n)) for (nm, c1), n in adj.items())
            ck("納付書 %s-%d: 会員区分の行（名称・月額・会員数・金額。INV-37）" % (ym, z), [], sorted((kb - collections.Counter({k: v for k, v in ac.items()})).elements()))
            ck("納付書 %s-%d: 調整金の行（1 件の金額・件数・金額。INV-39）" % (ym, z), ea, sorted(x[1:] for x in (ac - kb).elements()))
            ck("納付書 %s-%d: 合計 ＝ 会費属性が同じ会費の全行の和（現金も含む。INV-36）" % (ym, z), float(sum(r[2] for r in rows if i(fees[r[1]]["Kaihi_Zokusei"]) == z)), sum(x[3] or 0 for x in a))
        tag(m, nof)

# ---- 前の月は、後の操作で変わらない（INV-02・INV-29）
final = os.path.join(OUT, "final")
if os.path.isdir(final):
    fr = load(final, "t_hikiotoshi")
    for m in range(1, LAST + 1):
        now = {r["ID_Auto"]: tuple(r.values()) for r in fr if r["Hiki_DateYM"].startswith("2027/%02d" % m)}
        tag(m, lambda: ck("2027/%02d: 年の終わりの引落データ ＝ 作った直後（後の操作で変わらない。INV-02・INV-29）" % m, prev_raw[m], now))

# ---- 年の終わり
year = {}
if LAST == 12 and os.path.isdir(final):
    print("## 年の終わり")
    tag("年", lambda: r014.kakunin("k-2027all"))
    def months():
        parts = ["k-2027%02d" % m for m in range(1, 13)]
        s_ = lambda n: sum(r[6] for r in r014.table[n])
        ck("k-2027all の総合計 ＝ 1 か月ずつの和（INV-26）", sum(s_(n) for n in parts), s_("k-2027all"))
        ck("k-2027all の会員ごとの金額 ＝ 1 か月ずつの和", dict(collections.Counter({k: v for n in parts for k, v in r014.per_kaiin(n).items()}) + collections.Counter()) if False else
           {k: sum(r014.per_kaiin(n).get(k, 0) for n in parts) for k in r014.per_kaiin("k-2027all")}, r014.per_kaiin("k-2027all"))
        add = collections.Counter()
        for n in parts:
            for r in r014.table[n]:
                add[(r[0],) + r[1:6]] += r[6]
        whole = collections.Counter()
        for r in r014.table["k-2027all"]:
            whole[(r[0],) + r[1:6]] += r[6]
        d = sorted(set(k for k in set(add) | set(whole) if add[k] != whole[k]))
        print("note k-2027all の口座の欄は出力した時の会員の口座。月の途中で口座を変えた会員は、1 か月ずつの和と口座ごとには合わない: %s" % [(k, add[k], whole[k]) for k in d])
    tag("年", months)
    # 12 か月の実績（会員 × 支払方法 × 月）
    km = {int(r["CD_Kaiin"]): r for r in load(final, "t_kaiin")}
    act = collections.defaultdict(lambda: [0] * 12)
    for m in range(1, 13):
        for cd, code, cost, pay in rows_by_month[m][0]:
            act[(cd, pay)][m - 1] += cost
    per = collections.Counter()
    for (cd, pay), v in act.items():
        per[cd] += sum(v)

    def blank(cd, mm):
        """product-model の ⑦: 対象年が入会の年なら入会月より前、退会の年（在籍区分が退会）なら退会月より後を数えない"""
        k = km[cd]
        j, q = k["Kaiin_DateNyukai"], k["Kaiin_DateTaikai"]
        if j[:4] == "2027" and mm < int(j[5:7]):
            return True
        return k["Kaiin_TypeZaiseki"] == "3" and q[:4] == "2027" and mm > int(q[5:7])

    def r016():
        pages = r015_lib.read_choshu(os.path.join(OUT, "y-2027.pdf"))
        got, gotm, bad = collections.Counter(), collections.defaultdict(lambda: [0] * 12), []
        for p in pages:
            cd = int(p["code"])
            got[cd] += p.get("totaldisp") or 0
            for nm, ms, tot in p["rows"]:
                if sum(x or 0 for x in ms) != (tot or 0):
                    bad.append((cd, nm, "行の和", ms, tot))
                for k, x in enumerate(ms):
                    gotm[cd][k] += x or 0
            ct = p.get("coltotal")
            if ct and [sum((r[1][k] or 0) for r in p["rows"]) for k in range(12)] != [x or 0 for x in ct[1]]:
                bad.append((cd, "列の和", ct[1]))
            if ct and ct[2] != p.get("totaldisp"):
                bad.append((cd, "【合計】と年間徴収金額", ct[2], p.get("totaldisp")))
        ck("R016: 行の和・列の和・年間徴収金額がそろう（INV-42）", [], bad)
        want7 = collections.Counter()
        wantm = collections.defaultdict(lambda: [0] * 12)
        for (cd, pay), v in act.items():
            for k, x in enumerate(v):
                if not blank(cd, k + 1):
                    want7[cd] += x
                    wantm[cd][k] += x
        ck("R016: 会員ごとの年間徴収金額 ＝ 12 か月の引落の和から ⑦ の月を除いたもの（帳票の決まり）", {k: v for k, v in want7.items() if v}, {k: v for k, v in got.items() if v})
        ck("R016: 会員ごと・月ごとの金額 ＝ その月の引落の和（⑦ の月を除く）", {k: v for k, v in wantm.items() if any(v)}, {k: v for k, v in gotm.items() if any(v)})
        diff = {cd: (per[cd], got.get(cd, 0)) for cd in per if per[cd] != got.get(cd, 0)}
        print("note R016 と 12 か月の引落の和の違い（INV-41。要確認 ⑦）: %s" % diff)
        year["R016"] = (sum(got.values()), diff)

    tag("年", r016)

    def r007():
        c6 = r006_check.Checker(WORK)
        c6.read("r007-2027")
        r014.ng += c6.ng
        tot = c6.parsed["r007-2027"]["totals"]
        ck("R007 の年額 ＝ 12 か月の引落の和（会員ごと。INV-44）", {k: v for k, v in per.items() if v}, {k: v for k, v in tot.items() if v})
        year["R007"] = sum(tot.values())

    tag("年", r007)
    year["実績"] = sum(per.values())

print("")
print("| 月 | 作った行 | 全行の合計 | 口座分 | FB（件・円） | NG |")
print("|---|---|---|---|---|---|")
for r in table:
    m = int(r[0][5:])
    print("| %s | %d | %s | %s | %d 件 %s | %d |" % (r[0], r[1], format(r[2], ","), format(r[3], ","), r[4][0], format(r[4][1], ","), NG.get(m, 0)))
if year:
    print("年: 12 か月の和 %s / R016 %s / R007 %s / NG %d" % (format(year["実績"], ","), format(year["R016"][0], ","), format(year["R007"], ","), NG.get("年", 0)))
r014.finish()
