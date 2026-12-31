# R027-QA180 の照らし。.xlsx を直接読み、会費名の列と月ごとの金額を見る
import os, re, sys, zipfile
import xml.etree.ElementTree as ET
NS = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
UNKNOWN = "＊会費不明＊"
ng = 0


def check(label, ok, act):
    global ng
    print(("ok " if ok else "NG ") + label + " : 実際 " + str(act)[:200])
    ng += 0 if ok else 1


def sheets(path):
    z = zipfile.ZipFile(path)
    ss = []
    if "xl/sharedStrings.xml" in z.namelist():
        ss = ["".join(t.text or "" for t in si.iter(NS + "t")) for si in ET.fromstring(z.read("xl/sharedStrings.xml"))]
    for n in sorted(x for x in z.namelist() if re.match(r"xl/worksheets/sheet\d+\.xml$", x)):
        rows = {}
        for c in ET.fromstring(z.read(n)).iter(NS + "c"):
            v = c.find(NS + "v")
            if v is None or v.text is None or c.find(NS + "f") is not None:
                continue
            col, row = re.match(r"([A-Z]+)(\d+)", c.get("r")).groups()
            rows.setdefault(int(row), {})[col] = ss[int(v.text)] if c.get("t") == "s" else v.text
        yield n, rows


def nums(row):
    return [float(v) for v in row.values() if re.match(r"-?\d+(\.\d+)?$", v)]


out = os.path.join(sys.argv[1], "out")
found = {}
for name in ("meisai-1", "meisai-2", "yotei-1"):
    found[name] = []
    for n, rows in sheets(os.path.join(out, name + ".xlsx")):
        for no, row in sorted(rows.items()):
            if UNKNOWN in row.values():
                found[name].append((n, no, sorted(nums(row))))
check("徴収明細書: 無い会費の行は 1 行で、12 月だけ 4,321 円", len(found["meisai-1"]) == 1 and sum(found["meisai-1"][0][2]) == 4321, found["meisai-1"])
check("徴収明細書: 無い会費の無い会員には出ない", found["meisai-2"] == [], found["meisai-2"])
check("予定通知書: 調整額 777 円の行が出る", len(found["yotei-1"]) == 1 and 777 in found["yotei-1"][0][2], found["yotei-1"])
sys.exit(1 if ng else 0)
