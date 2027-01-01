# R032-frame: 県医の納付書の外枠の線と、1 ページに収める設定（QA-158）。xlsx の書式を直に読む。引数は作業フォルダー
import os, re, sys, zipfile
n = 0
def ck(label, exp, act):
    global n
    if exp == act: print("ok ", label, act)
    else: n += 1; print("NG ", label, "期待", exp, "/ 実際", act)
for name, down in (("k4", "1"), ("k9", "1"), ("k14", "0")):
    z = zipfile.ZipFile(os.path.join(sys.argv[1], "out", "nof-%s.xlsx" % name))
    s = z.read([f for f in z.namelist() if re.match(r"xl/worksheets/sheet\d+\.xml$", f)][0]).decode("utf-8")
    st = z.read("xl/styles.xml").decode("utf-8")
    xfs = re.findall(r"<xf\b[^>]*?/>|<xf\b[^>]*?>.*?</xf>", re.search(r"<cellXfs[^>]*>(.*?)</cellXfs>", st, re.S).group(1), re.S)
    borders = re.findall(r"<border\b[^>]*?/>|<border\b[^>]*?>.*?</border>", re.search(r"<borders[^>]*>(.*?)</borders>", st, re.S).group(1), re.S)
    def side(addr, edge):
        m = re.search(r'<c r="%s"[^>]*?\bs="(\d+)"' % addr, s)
        b = borders[int(re.search(r'borderId="(\d+)"', xfs[int(m.group(1))]).group(1))] if m else ""
        return bool(re.search(r'<%s\b[^>]*style="(?!none)' % edge, b))
    last = int(re.search(r"Print_Area.*?\$(\d+)\D*</definedName>", z.read("xl/workbook.xml").decode("utf-8"), re.S).group(1))
    total = min(int(x) for x in re.findall(r'<c r="D(\d+)"[^>]*><f>SUM', s))
    ck(name + " 左右の枠線が無い行", [], [r for r in range(total + 1, last + 1) if not (side("A%d" % r, "left") and side("E%d" % r, "right"))])
    ck(name + " 最後の行の下の線", True, all(side("%s%d" % (c, last), "bottom") for c in "ABCDE"))
    down_act = re.search(r'<pageSetup\b[^>]*fitToHeight="(\d+)"', s)
    ck(name + " 縦を何ページに収めるか", down, (down_act.group(1) if down_act else "1") if 'fitToPage="1"' in s else "指定なし")
sys.exit(1 if n else 0)
