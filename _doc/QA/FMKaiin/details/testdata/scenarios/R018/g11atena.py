# 宛名ラベル（R018〜R020 の PDF、R035 の CSV）の期待値と読み取り。
# 期待値は、dump-sql の表（out/t_*.tsv）から、ここで組み立てる（ReportAtenaLabel を呼ばない）。
# 面の位置は .rep の欄の位置から決め、印字の位置が動いていれば、ページの上で測ったずれとして差し引く（ずれは別に返すので、呼ぶ側で比べる）。
import os
import re
import xml.etree.ElementTree as ET

import sys

sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "R027"))
import g11lib as g  # noqa: E402

SRC = os.path.join(g.SRC_ROOT, "FMKaiin")
REP = SRC + "/bin/Debug/system/report/"
PAPERS = [("AtenaLabel.rep", 6, 2), ("AtenaLabel20A.rep", 5, 4), ("AtenaLabel20B.rep", 5, 4)]
FIELDS = ["Post", "AddA", "AddB", "Shisetsu", "Name", "Code"]


def _enum():
    s = open(SRC + "/XApp_enumKbn.cs", encoding="cp932").read()
    vals = {}
    for m in re.finditer(r"public enum (\w+)\s*\{(.*?)\}", s, re.S):
        for n, v in re.findall(r"(\w+)\s*=\s*(-?\d+)", m.group(2)):
            vals[(m.group(1), n)] = int(v)
    def dic(name):
        d = {}
        for e, n, t in re.findall(r"%s\.Add\(\(int\)(\w+)\.(\w+),\s*\"([^\"]*)\"\)" % name, s):
            d[vals[(e, n)]] = t
        return d
    return dic("DTypeKaiin"), dic("DKaihiZokusei")


TYPE_KAIIN, ZOKUSEI = _enum()
IKAI_LIST = sorted(k for k in ZOKUSEI if k not in (0, 1, 2, 3))


def rows(db, dest, zaiseki=(1, 2), cd_from=None, cd_to=None, kbns=None, all_shisetsu=False, zokusei=None, ikai_all=False,
         iryo_from=None, iryo_to=None, except_taikai=True):
    """一覧・ラベル・CSV の 1 行ずつ（dict）。dest は kaiin / ikai / iryo"""
    out = []
    if dest == "iryo":
        for r in sorted(db.irk.values(), key=lambda r: g.num(r["IRK_Code"])):
            c = g.num(r["IRK_Code"])
            if iryo_from is not None and c < iryo_from or iryo_to is not None and c > iryo_to:
                continue
            if except_taikai and r["IRK_TaikaiKbn"] == "False":
                continue
            code = "%05d" % c
            out.append(dict(key="I" + code, owner="I" + code, iryo=True, ikai="", kcode="", kname="", kbn="", sofu="", icode=code,
                            iname=r["IRK_Tsusho"], dest="施設", post=r["IRK_Post"], a=r["IRK_Addr1"], b=r["IRK_Addr2"],
                            shisetsu=r["IRK_Tsusho"], atena="", keisho="御中"))
        return out
    zok = list(IKAI_LIST if zokusei is None else zokusei)
    if not zaiseki or (dest == "ikai" and not zok) or (kbns is not None and not kbns):
        return out
    own = {}
    for kk in db.kk:
        if g.num(kk["KaihiTypeIkai"]) == 4 and int(kk["ID_Kaihi"]) in db.kaihi:
            own.setdefault(int(kk["ID_Kaiin"]), set()).add(g.num(db.kaihi[int(kk["ID_Kaihi"])]["Kaihi_Zokusei"]))
    def ok(k):
        c = int(k["CD_Kaiin"])
        if g.num(k["Kaiin_TypeZaiseki"]) not in zaiseki:
            return False
        if cd_from is not None and c < cd_from or cd_to is not None and c > cd_to:
            return False
        if kbns is not None and g.num(k["Kaiin_TypeKaiin"]) not in kbns:
            return False
        if dest == "ikai" and ikai_all and not all(z in own.get(int(k["ID_Kaiin"]), set()) for z in zok):
            return False
        return True
    def make(k, z):
        idk = int(k["ID_Kaiin"])
        ik = db.irk.get(g.num(k["ID_Iryokikan"])) if k["ID_Iryokikan"] not in ("", "0") else None
        shis = k["Kaiin_BunshoSofusaki"] == "True"
        d = dict(key=("K%d_%d" % (idk, z)) if dest == "ikai" else "K%d" % idk, owner="K%d" % idk, iryo=False,
                 ikai=ZOKUSEI.get(z, "") if dest == "ikai" else "", kcode="%06d" % int(k["CD_Kaiin"]), kname=k["Kaiin_Name"],
                 kbn=TYPE_KAIIN.get(g.num(k["Kaiin_TypeKaiin"]), ""), sofu="施設" if shis else "自宅",
                 icode=("%05d" % g.num(ik["IRK_Code"])) if ik else "", iname=ik["IRK_Tsusho"] if ik else "", atena=k["Kaiin_Name"], keisho="様")
        if ik is not None and (shis or all_shisetsu):
            d.update(dest="施設", post=ik["IRK_Post"], a=ik["IRK_Addr1"], b=ik["IRK_Addr2"], shisetsu=ik["IRK_Tsusho"])
        else:
            d.update(dest="自宅", post=k["Kaiin_Post"], a=k["Kaiin_Addr1"], b=k["Kaiin_Addr2"], shisetsu="")
        return d
    ks = sorted([k for k in db.kaiin if ok(k)], key=lambda k: int(k["CD_Kaiin"]))
    if dest == "kaiin":
        return [make(k, 0) for k in ks]
    for z in sorted(zok):
        for k in ks:
            if z in own.get(int(k["ID_Kaiin"]), set()):
                out.append(make(k, z))
    return out


def dup(rs):
    cnt = {}
    for r in rs:
        cnt[r["owner"]] = cnt.get(r["owner"], 0) + 1
    no = {}
    for r in rs:
        no[r["owner"]] = no.get(r["owner"], 0) + 1
        r["dupno"], r["dupcnt"] = no[r["owner"]], cnt[r["owner"]]
    return rs


def label_text(r):
    """ラベル 1 枚に印字する 6 欄"""
    if r is None:
        return ["", "", "", "", "", ""]
    if r["iryo"]:
        return [r["post"], r["a"], r["b"], (r["shisetsu"] + " " + r["keisho"]) if r["shisetsu"] else "", r["icode"], ""]
    return [r["post"], r["a"], r["b"], r["shisetsu"], r["atena"] + " " + r["keisho"], r["kcode"]]


def cells(rs, paper, start_row=1, start_col=1, copies=1):
    _, lines, cols = PAPERS[paper]
    c = [None] * ((start_row - 1) * cols + (start_col - 1))
    for r in rs:
        c += [r] * copies
    while len(c) % (lines * cols):
        c.append(None)
    return c if rs else []


def csv_line(r):
    vals = [r["ikai"], str(r["dupno"]) if r["dupcnt"] > 1 else "", str(r["dupcnt"]) if r["dupcnt"] > 1 else "", r["kcode"], r["kname"], r["kbn"],
            r["sofu"], r["icode"], r["iname"], r["dest"], r["post"], r["a"], r["b"], r["shisetsu"], r["atena"], r["keisho"]]
    def esc(v):
        v = v.replace("\r", "").replace("\n", "").strip()
        return '"' + v.replace('"', '""') + '"' if ("," in v or '"' in v) else v
    return ",".join(esc(v) for v in vals)


CSV_HEAD = "参加医会,重複番号,重複数,会員コード,会員名,会員区分,文書送付先,所属医療機関コード,所属医療機関名,宛先区分,郵便番号,住所1,住所2,医療機関名,宛名,敬称"


# ---- PDF ----
def rep_layout(paper):
    t = ET.parse(REP + PAPERS[paper][0]).getroot()
    lay = {c.tag: int(c.text) for c in t.find(".//Layout") if c.text and c.text.lstrip("-").isdigit()}
    det = int(t.find(".//Sections/Section/SubSections/SubSection/Height").text)
    f = {}
    for fl in t.findall(".//TextField"):
        f[fl.find("Name").text] = dict(left=int(fl.find("Left").text), top=int(fl.find("Top").text), w=int(fl.find("Width").text), h=int(fl.find("Height").text))
    return lay, det, f


def read_pdf(path, paper):
    """PDF を、面ごとの 6 欄の文字に読む。戻り値: (面の一覧 [[6 欄]], ずれ (dx, dy) pt, はみ出し [(ページ, 面, 欄, 文字, 量)], 字の大きさ [(面, 欄, pt)])"""
    import pymupdf
    lay, det, f = rep_layout(paper)
    _, lines, cols = PAPERS[paper]
    tw = 1 / 20.0
    ml, mt = lay.get("Margin", 0), lay.get("MarginTop", 0)
    doc = pymupdf.open(path)
    spans = []
    for pn, p in enumerate(doc):
        for b in p.get_text("dict")["blocks"]:
            for l in b.get("lines", []):
                for s in l["spans"]:
                    if s["text"].strip():
                        spans.append((pn, s["bbox"], s["text"], s["size"]))
    # ずれ: 1 ページめの 左上の面の 郵便番号の欄の左（余白 50 twip を足す）と、いちばん上の字の上を基準にする
    dx = dy = 0.0
    if spans:
        # 面の間隔で割った余りを、ずれとする（ずれは面の半分より小さいとみなす）
        px = (f["FldPost1"]["left"] - f["FldPost0"]["left"]) * tw
        py = det * tw
        x0 = min(s[1][0] for s in spans if s[0] == 0)
        e = (ml + f["FldPost0"]["left"] + 50) * tw
        dx = ((x0 - e + px / 2) % px) - px / 2
        # 縦は、郵便番号の形（123-4567）の字を郵便番号の欄に合わせて測る（郵便番号や住所の無い面が先頭にあっても狂わない）。
        # 1 ページめに郵便番号が 1 つも無ければ、コード（数字だけ。宛先が医療機関なら名前の欄に出る）を、字がいちばん多く欄に収まる欄に合わせる
        import re as _re
        posts = [s for s in spans if s[0] == 0 and _re.fullmatch(r"\d{3}-\d{4}", s[2].strip())]
        codes = [s for s in spans if s[0] == 0 and _re.fullmatch(r"\d+", s[2].strip())]
        anchor, names = (posts, ["Post"]) if posts else (codes, ["Code", "Name"]) if codes else (spans, ["Post"])
        top = min(anchor, key=lambda s: (s[0], s[1][1]))
        cy = (top[1][1] + top[1][3]) / 2
        def fits(d):
            n = 0
            for pn, bb, text, size in spans:
                y = (bb[1] + bb[3]) / 2 - d
                if any((mt + det * ln + f["Fld%s0" % fn]["top"]) * tw - 1 <= y <= (mt + det * ln + f["Fld%s0" % fn]["top"] + f["Fld%s0" % fn]["h"]) * tw + 1
                       for fn in FIELDS for ln in range(lines)):
                    n += 1
            return n
        cands = []
        for fn in names:
            e = (mt + f["Fld%s0" % fn]["top"] + f["Fld%s0" % fn]["h"] / 2) * tw
            cands.append(((cy - e + py / 2) % py) - py / 2)
        dy = max(cands, key=fits)
    labels = [[[] for _ in FIELDS] for _ in range(len(doc) * lines * cols)]
    sizes = []
    over = []
    for pn, bb, text, size in spans:
        x = bb[0] - dx
        y = (bb[1] + bb[3]) / 2 - dy
        found = False
        for col in range(cols):
            for fi, fn in enumerate(FIELDS):
                fld = f["Fld%s%d" % (fn, col)]
                left = (ml + fld["left"]) * tw
                right = left + fld["w"] * tw
                if not (left - 2 <= x <= right):
                    continue
                for ln in range(lines):
                    top = (mt + det * ln + fld["top"]) * tw
                    if top - 1 <= y <= top + fld["h"] * tw + 1:
                        idx = pn * lines * cols + ln * cols + col
                        labels[idx][fi].append((bb[0], text))
                        sizes.append((idx, fn, round(size, 1)))
                        if bb[2] - dx > right + 0.5:
                            over.append((pn + 1, idx, fn, text, round(bb[2] - dx - right, 1)))
                        found = True
                        break
                if found:
                    break
            if found:
                break
        if not found:
            over.append((pn + 1, None, None, text, None))
    out = [[" ".join(t for _, t in sorted(v)) for v in lab] for lab in labels]
    return out, (round(dx, 1), round(dy, 1)), over, sizes, len(doc)


def norm(s):
    return re.sub(r"\s+", " ", s.replace("　", " ")).strip()
