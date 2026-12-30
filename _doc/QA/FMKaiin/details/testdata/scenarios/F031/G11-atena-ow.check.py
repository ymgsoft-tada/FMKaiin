# G11-atena-ow の出力を確かめる。使い方: python G11-atena-ow.check.py <作業フォルダー>
#   「いいえ」ではファイルが変わらない・「はい」で上書きされる（D-02。2026-12-29 の回の forms/F031.md の B6）
#   保存の前後に、シナリオの copy で写したファイルと比べる（copy は更新の時刻を残す）
import os
import sys

out = os.path.join(sys.argv[1], "out")
bad = 0


def say(ok, text, expect, actual):
    global bad
    print("ok " + text if ok else "NG " + text + " 期待 " + expect + " / 実際 " + actual)
    if not ok:
        bad += 1


def info(name):
    p = os.path.join(out, name)
    if not os.path.isfile(p):
        return None
    with open(p, "rb") as f:
        return os.path.getmtime(p), f.read()


first, no, last = info("ow-first.pdf"), info("ow-no.pdf"), info("ow.pdf")
cfirst, clast = info("ow-first.csv"), info("ow.csv")
names = (("ow-first.pdf", first), ("ow-no.pdf", no), ("ow.pdf", last), ("ow-first.csv", cfirst), ("ow.csv", clast))
for n, v in names:
    say(v is not None, n + " がある", "ある", "無い")
if all(v is not None for n, v in names):
    say(no == first, "PDF 「いいえ」の後は、ファイルが変わらない", "初めに保存したものと、中身と更新の時刻が同じ", "違う")
    say(last[0] > no[0], "PDF 「はい」で上書きされる", "更新の時刻が「いいえ」の後より新しい", "新しくない")
    say(clast[0] > cfirst[0], "CSV 「はい」で上書きされる", "更新の時刻が初めの保存より新しい", "新しくない")
sys.exit(1 if bad else 0)
