# 各種医会等申請書（R021〜R025）の xlsx を、ファイルを直に読んで、テンプレートと DB（作業フォルダーの Data.db を読むだけ）から照らす
#   期待: 書き込むセルだけが変わり、ほかはテンプレートのまま。基本会費の行 ＝ 会費マスターの 12 か月の和（INV-46。高齢用の市医は 1 月の月額）
#   ○ ＝ 会員の会費設定。グループ会費（会員ごとに 1 つ）は、変更の書式で名称と 1 月の月額
import os, re, subprocess, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R026"))
import xraw

PS32 = r"C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe"

STD = [12000, 13000, 13001, 15000, 21000, 22000, 23000, 23001, 25000, 25001, 31001, 32001, 35001]
KEN = [12000, 13000, 13001, 15000, 14001, 16001, 21000, 22000, 23000, 23001, 25000, 25001, 24001, 26001, 31001, 32001, 35001, 35121]
KOR = [12010, 13010, 15010, 21010, 22010, 23010, 25010, 31001, 32011, 35011, 35111]
C4 = STD + [35101]
# 書式: テンプレート, 宛名の行(1 始まり。無しは None), 基本の先頭行, コード, 月額のコード, 医会の先頭行, 俳句, 将棋, グループ, グループの名称と金額を書くか
LAYOUT = {
    "Nyukai": ("KaihiShinseiNyukai.xlsx", 2, 11, STD, [], 26, None, None, 46, False),
    "NyukaiKenshui": ("KaihiShinseiNyukaiKenshui.xlsx", None, 10, KEN, [], 30, None, None, None, False),
    "Henko": ("KaihiShinseiHenko.xlsx", 2, 10, STD, [], 25, 45, 46, 47, True),
    "HenkoKorei": ("KaihiShinseiHenkoKorei.xlsx", 2, 10, KOR, [31001, 32011, 35011, 35111], 23, 43, 44, 45, True),
    "Henko4joC": ("KaihiShinseiHenko4joC.xlsx", 2, 10, C4, [], 26, 46, 47, 48, True),
}
# 医会の行（テンプレートの並び）に当たる会費属性
IKAI = [[4, 33], [5], [7], [8], [9], [10], [11], [12], [13], [14], [15], [16], [18], [17], [6], [34], [32], [19], [20], []]
HAIKU, SHOGI = 36, 37
GROUP = list(range(21, 32)) + [41]

def db(work, sqls):
    qf = os.path.join(work, "g10-q.sql"); of = os.path.join(work, "g10-q.out")
    open(qf, "w", encoding="utf-8").write("\n".join(sqls) + "\n")
    subprocess.run([PS32, "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-File", os.path.join(HERE, "q.ps1"),
                    "-Db", os.path.join(work, "Data.db"), "-SqlFile", qf, "-Out", of], check=True, timeout=300,
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    res = []; cur = None
    for line in open(of, encoding="utf-8").read().splitlines():
        if line.startswith("## "):
            cur = []; res.append(cur)
        elif line.startswith("ERR"):
            raise RuntimeError(line)
        elif cur is not None:
            cur.append(line.split("\t"))
    return res

class Data:
    def __init__(self, work):
        k, kk, m = db(work, [
            "SELECT k.CD_Kaiin, k.Kaiin_Name, i.IRK_Tsusho FROM t_kaiin k LEFT JOIN t_iryokikan i ON k.ID_Iryokikan=i.ID_Iryokikan",
            "SELECT k.CD_Kaiin, h.CD_Kaihi FROM (t_kaiin_kaihi kk INNER JOIN t_kaiin k ON kk.ID_Kaiin=k.ID_Kaiin) INNER JOIN t_kaihi h ON kk.ID_Kaihi=h.ID_Kaihi ORDER BY kk.ID_Auto",
            "SELECT CD_Kaihi, Kaihi_KaihiType, Kaihi_Zokusei, Kaihi_Name, " + ", ".join(f"Kaihi_GetsugakuCost{i}" for i in range(1, 13)) + " FROM t_kaihi",
        ])
        self.kaiin = {int(r[0]): (r[1], r[2]) for r in k}
        self.kk = {}
        for r in kk:
            self.kk.setdefault(int(r[0]), []).append(int(r[1]))
        self.m = {int(r[0]): {"type": int(r[1]), "zok": int(r[2]), "name": r[3], "cost": [float(x) if x != "" else 0 for x in r[4:16]]} for r in m}

def num(v):
    if v is None or v == "":
        return None
    try:
        f = float(v)
        return int(f) if f == int(f) else f
    except ValueError:
        return v

def col(c):
    return "ABCDEFGHI"[c]

def expected(d, code, typ):
    tpl, ratena, rkihon, codes, monthly, rikai, rhaiku, rshogi, rgroup, wgroup = LAYOUT[typ]
    name, tsusho = d.kaiin[code]
    e = {}
    t = (tsusho or "").strip()
    e["A1"] = ("　" + t) if t else ""
    if ratena:
        e[f"B{ratena}"] = f"{name}　先生"
    for i, cd in enumerate(codes):
        if cd in d.m:
            cost = d.m[cd]["cost"]
            e[f"D{rkihon + i}"] = num(cost[0] if cd in monthly else sum(cost))
    dropped = []; groups = []
    for cd in d.kk.get(code, []):
        k = d.m[cd]
        if k["type"] == 1:
            if cd in codes:
                e[f"E{rkihon + codes.index(cd)}"] = "○"
            else:
                dropped.append(cd)
        elif k["type"] == 2:
            z = k["zok"]
            hit = [i for i, zs in enumerate(IKAI) if z in zs]
            if hit:
                e[f"E{rikai + hit[0]}"] = "○"
            elif z == HAIKU and rhaiku:
                e[f"E{rhaiku}"] = "○"
            elif z == SHOGI and rshogi:
                e[f"E{rshogi}"] = "○"
            elif z in GROUP and rgroup:
                e[f"E{rgroup}"] = "○"; groups.append(cd)
                if wgroup:
                    e[f"C{rgroup}"] = k["name"]; e[f"D{rgroup}"] = num(k["cost"][0])
            else:
                dropped.append(cd)
        else:
            dropped.append(cd)
    return tpl, e, dropped, groups

def check(c, work, path, code, typ, label=None):
    label = label or os.path.basename(path)
    d = c.data
    tpl, e, dropped, groups = expected(d, code, typ)
    rgroup, wgroup = LAYOUT[typ][8], LAYOUT[typ][9]
    multi = len(groups) > 1 and wgroup
    if multi:
        # グループ会費が 2 つ以上: 組グループの行の名称と額は、下で別に確かめる（QA-139）
        e.pop(f"C{rgroup}", None); e.pop(f"D{rgroup}", None)
    T = xraw.load(os.path.join(work, "system", "excel", tpl))[0]
    sheets = xraw.load(path)
    c.ck(f"{label} シートは 1 枚で、名前は会員コード", [f"{code:06d}"], [s["name"] for s in sheets])
    O = sheets[0]
    tv = {a: x["v"] for a, x in T["cells"].items()}
    ov = {a: x["v"] for a, x in O["cells"].items()}
    diffs = []
    for a in sorted(set(tv) | set(ov) | set(e), key=lambda a: (xraw.split(a)[1], xraw.colnum(xraw.split(a)[0]))):
        want = e[a] if a in e else tv.get(a)
        got = ov.get(a)
        if multi and a in (f"C{rgroup}", f"D{rgroup}"):
            continue
        if num(want) != num(got) and not (want in (None, "") and got in (None, "")):
            diffs.append((a, want, got))
    c.ck(f"{label} 書き込んだセルとテンプレートのままのセル", [], diffs)
    pa = lambda s: [v for n, v in s["defined"] if n == "_xlnm.Print_Area"]
    c.ck(f"{label} 印刷範囲がテンプレートと同じ", [p.split("!")[1] for p in pa(T)], [p.split("!")[1] for p in pa(O)])
    c.ck(f"{label} 結合がテンプレートと同じ", sorted(T["merges"]), sorted(O["merges"]))
    if multi:
        # 2 つなら、名称と額を会費コードの順に 2 段で書く。3 つ以上なら「（1 つめの名称）　他」と、合わせた額（QA-139 の決まり）
        gs = sorted(set(groups))
        names = [d.m[cd]["name"] for cd in gs]; costs = [d.m[cd]["cost"][0] for cd in gs]
        if len(gs) == 2:
            want = ("\n".join(names), "\n".join(f"{int(x):,}" for x in costs))
        else:
            want = (names[0] + ("　他" if len(gs) > 2 else ""), num(sum(costs)))
        got = (str(ov.get(f"C{rgroup}") or "").replace("\r", ""), ov.get(f"D{rgroup}"))
        c.ck(f"{label} 組グループの行に、グループ会費 {len(gs)} 件がすべて出る", want, (got[0], num(got[1])))
    print("info", label, "書式に行の無い会費（○が付かない）", dropped, "グループ", groups)
