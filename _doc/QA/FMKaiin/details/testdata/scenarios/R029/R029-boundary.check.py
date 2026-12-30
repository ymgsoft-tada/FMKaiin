import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from furi import check
o=os.path.join(sys.argv[1],"out"); n=0
for f,ym,s in [('b202610', '2026/10', 'boundary'), ('b202611', '2026/11', 'boundary'), ('b202612', '2026/12', 'boundary'), ('b202701', '2027/01', 'boundary')]: n+=check(os.path.join(o,f+".xlsx"),ym,s)[0]

# 同じ名前への保存と、開かれているファイルへの保存（シナリオの後半。ow.xlsx は b202701.xlsx の写しから始める）
def same(a, b):
    return open(os.path.join(o, a), "rb").read() == open(os.path.join(o, b), "rb").read()
def ck(name, want, ok, got):
    global n
    if ok:
        print("ok ", name)
    else:
        n += 1; print("NG %s 期待 %s / 実際 %s" % (name, want, got))
ck("上書きの確認に「いいえ」でファイルが変わらない", "b202701.xlsx と同じ中身", same("ow-no.xlsx", "b202701.xlsx"), "違う中身")
ck("開かれているファイルへの保存でファイルが変わらない", "b202701.xlsx と同じ中身", same("ow-lock.xlsx", "b202701.xlsx"), "違う中身")
ck("上書きの確認に「はい」で上書きされる", "更新の時刻が新しい", os.path.getmtime(os.path.join(o, "ow.xlsx")) > os.path.getmtime(os.path.join(o, "ow-lock.xlsx")), "更新の時刻が変わらない")
n += check(os.path.join(o, "ow.xlsx"), "2027/01", None)[0]

# 開かれているファイルへの保存の知らせ（QA-086）。文は決まっていないので、理由の分からない共通の文だけでないことを見る
GENERIC = "何らかの理由で、Excelの作成に失敗しました。"
msg = None; locked = False
for line in open(os.path.join(sys.argv[1], "driver.log"), encoding="utf-8", errors="replace"):
    if line.startswith("ok ") and " lock out\\ow.xlsx" in line:
        locked = True
    elif locked and line.startswith("ok ") and " msgbox OK" in line and "メッセージ: " in line:
        msg = line.split("メッセージ: ", 1)[1].rstrip().rstrip("]")
        break
body = msg.split("] ", 1)[1].strip() if msg and msg.startswith("[") and "] " in msg else msg
print("開かれているファイルへの保存の知らせ:", msg)
ck("開かれているファイルへの保存の知らせが、理由の分かる文（QA-086）", "共通の文「%s」だけでない" % GENERIC, body is not None and body != GENERIC, body)
sys.exit(1 if n else 0)
