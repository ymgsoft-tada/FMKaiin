# 宛名ラベルの照合の本体。<名前>.check.py から呼ぶ: chkatena.run(作業フォルダー, 名前)
import json
import os
import re
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.path.insert(0, os.path.join(HERE, "..", "R027"))  # g11lib は R027 にある
import g11lib as g  # noqa: E402
import g11atena as a  # noqa: E402

# この PC の古い余白の値（QA-164）で動く量。X01 の比べの記録の「余白の動き」と同じ
SHIFT = {0: (-26.4, -30.5), 1: (0.0, 0.0), 2: (-14.0, -14.2)}


def run(work, name):
    out = os.path.join(work, "out")
    db = g.Db(out)
    ck = g.Ck()
    cases = json.load(open(os.path.join(HERE, name + ".cases.json"), encoding="utf-8"))
    kcds = sorted(int(k["CD_Kaiin"]) for k in db.kaiin)
    icds = sorted(g.num(r["IRK_Code"]) for r in db.irk.values())
    log = open(os.path.join(work, "driver.log"), encoding="utf-8", errors="replace").read()
    # driver.log の行には台本の行番号が付く。台本の「# ---- <場合>」の行から、場合ごとの行番号の範囲を作る
    sec = {}
    cur = None
    for no, line in enumerate(open(os.path.join(HERE, name + ".txt"), encoding="utf-8"), 1):
        mm = re.match(r"# ---- (\S+)", line)
        if mm:
            cur = mm.group(1)
        if cur:
            sec.setdefault(cur, []).append(no)
    counts = {}
    for mm in re.finditer(r"^ok (\d+) show-value lblCount.Text\s+\[値: ([^\]]*)\]", log, re.M):
        for k, nos in sec.items():
            if int(mm.group(1)) in nos:
                counts.setdefault(k, []).append(mm.group(2))
    for c in cases:
        cond = dict(c["cond"])
        off = cond.pop("off", None)
        for k1, k2, lst in (("cd_from_idx", "cd_from", kcds), ("cd_to_idx", "cd_to", kcds), ("iryo_from_idx", "iryo_from", icds), ("iryo_to_idx", "iryo_to", icds)):
            if k1 in cond:
                cond[k2] = lst[cond.pop(k1)]
        rs = a.dup(a.rows(db, c["dest"], **cond))
        if off == "dup":
            outs = [r for r in rs if r["dupno"] == 1]
        elif off and off.startswith("search:"):
            w = off.split(":", 1)[1]
            outs = [r for r in rs if w.lower() not in ("%s %s %s %s %s" % (r["icode"] if r["iryo"] else r["kcode"], r["kname"], r["icode"], r["iname"], r["ikai"])).lower()]
        else:
            outs = rs
        lab = "[%s]" % c["id"]
        ck.info("%s 抽出 %d 行 / 出力 %d 行" % (lab, len(rs), len(outs)))
        # 一覧の件数の表示
        cnt = counts.get(c["id"], [])
        lines, cols = a.PAPERS[c["paper"]][1:]
        cells = a.cells(outs, c["paper"], c["row"], c["col"], c["copies"])
        pages = len(cells) // (lines * cols)
        if not cnt:
            ck.check(lab + " 件数の表示が記録にある", True, False)
        else:
            ck.check(lab + " 件数の表示（抽出・出力・ページ）", "抽出 %d行　／　出力 %d枚　／　%dページ" % (len(rs), len(outs) * c["copies"], pages), cnt[-1].split("　（")[0].split("　出力のうち")[0])
        if c["pdf"] and not c["empty"]:
            pdf = os.path.join(out, c["id"] + ".pdf")
            if not os.path.exists(pdf):
                ck.check(lab + " PDF がある", True, False)
                continue
            labs, shift, over, sizes, np = a.read_pdf(pdf, c["paper"])
            ck.check(lab + " ページ数", pages, np)
            ck.check(lab + " 位置のずれ ＝ QA-164 の量（差し引いて判定する）", SHIFT[c["paper"]], shift)
            exp = [[a.norm(x) for x in a.label_text(r)] for r in cells]
            # 「𠮷」が PDF でだけ字として出ないのが仕様かは決まっていない（QA-028。要確認）。今の動き（PDF の字は \x00）を期待値にする
            exp = [[x.replace("\U00020BB7", "\x00") for x in l] for l in exp]
            act = [[a.norm(x) for x in l] for l in labs]
            ck.check(lab + " 面ごとの 6 欄（並び・空き・繰返し・ページの境目）", exp, act)
            if exp != act:
                for i, (e, x) in enumerate(zip(exp, act)):
                    if e != x:
                        ck.info("  面 %d（%d ページ %d 段 %d 列）期待 %s / 実際 %s" % (i, i // (lines * cols) + 1, i % (lines * cols) // cols + 1, i % cols + 1, e, x))
                        break
            ck.check(lab + " 欄の外の字・はみ出し", [], over)
            small = sorted(set((fn, s) for (_, fn, s) in sizes if s < 7.0))
            if small:
                ck.info(lab + " 7pt より小さい字: " + repr(small[:10]))
        if c["csv"]:
            p = os.path.join(out, c["id"] + ".csv")
            if c["empty"]:
                ck.check(lab + " 0 件の CSV はできない", False, os.path.exists(p))
                continue
            b = open(p, "rb").read()
            ck.check(lab + " CSV の BOM", b"\xef\xbb\xbf", b[:3])
            t = b[3:].decode("utf-8")
            ck.check(lab + " CSV の改行は CRLF だけ", t.count("\n"), t.count("\r\n"))
            exp = [a.CSV_HEAD] + [a.csv_line(r) for r in outs]
            ck.check(lab + " CSV の行（見出し・並び・値・引用符）", exp, t.split("\r\n")[:-1])
            ck.check(lab + " CSV の最後は改行で終わる", True, t.endswith("\r\n"))
    return ck
