# -*- coding: utf-8 -*-
# R024-QA177 の出力を照らす。引数は作業フォルダー
#   セルの値・結合・印刷範囲: R021 の部品（r021lib）で、テンプレートと DB から照らす（宛名の値は B2）
#   紙の上の宛名: 裏の Excel で PDF にして（tools/xlsx-pages.ps1）、文字を読む。隣へはみ出せずに切れた字は、PDF の文字にも出ない
import os, re, subprocess, sys
import pymupdf
HERE = os.path.dirname(os.path.abspath(__file__))
for d in ("R021", "R026"):
    sys.path.insert(0, os.path.join(HERE, "..", d))
import r021lib, r026lib
TOOL = os.path.normpath(os.path.join(HERE, "..", "..", "tools", "xlsx-pages.ps1"))
work = sys.argv[1]; out = os.path.join(work, "out"); pdf = os.path.join(work, "pdf")
c = r026lib.Checker(); c.data = r021lib.Data(work)

files = sorted(f for f in os.listdir(out) if re.match(r"bnd-\d+-\w+\.xlsx$", f))
c.ck("出したファイルの数", 9, len(files))
# 道具（tools/run-ui.sh）は、照らしを裏のデスクトップの中で、Excel の順番を取ってから動かすので、ここでは Excel の道具を直に呼ぶ
r = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", TOOL, "-OutDir", pdf] + [os.path.join(out, f) for f in files],
                   stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=300)
c.ck("PDF にできた", 0, r.returncode)

def lines(page):
    for b in page.get_text("dict")["blocks"]:
        for l in b.get("lines", []):
            yield "".join(s["text"] for s in l["spans"]).rstrip()

for f in files:
    code, typ = re.match(r"bnd-(\d+)-(\w+)\.xlsx$", f).groups()
    r021lib.check(c, work, os.path.join(out, f), int(code), typ)
    name = c.data.kaiin[int(code)][0]
    path = os.path.join(pdf, f[:-5] + ".pdf")
    if not os.path.exists(path):
        c.ck(f + " の PDF がある", True, False); continue
    doc = pymupdf.open(path)
    c.ck(f + " 1 ページに収まる", 1, len(doc))
    c.ck(f + " 紙の上の宛名", [name + "　先生"], [t for t in lines(doc[0]) if t.startswith(name[:8])])
sys.exit(1 if c.ng else 0)
