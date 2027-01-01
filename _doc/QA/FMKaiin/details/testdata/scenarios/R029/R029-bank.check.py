# R029-bank: 銀行マスターに無い振込先の知らせ（QA-145）と、出力した Excel。引数は作業フォルダー
import os, re, sys, zipfile
n = 0
def ck(label, exp, act):
    global n
    if exp == act: print("ok ", label, act)
    else: n += 1; print("NG ", label, "期待", exp, "/ 実際", act)
log = open(os.path.join(sys.argv[1], "driver.log"), encoding="utf-8-sig").read()
shown = re.findall(r"・(\d+) [^/]*?：銀行 (\d+)、支店 (\d+)（(.*?)）", log)
ck("知らせに並ぶ振込先（「いいえ」と「はい」の 2 回とも同じ）", [("40200", "9999", "999", "銀行が無い")] * 2 + [("40300", "0149", "998", "支店が無い")] * 2, sorted(shown))
z = zipfile.ZipFile(os.path.join(sys.argv[1], "out", "bank.xlsx"))
text = z.read("xl/sharedStrings.xml").decode("utf-8") + "".join(z.read(f).decode("utf-8") for f in z.namelist() if re.match(r"xl/worksheets/sheet\d+\.xml$", f))
ck("Excel に「＊…不明＊」の印が無い", False, "＊" in text)
sys.exit(1 if n else 0)
