# R014-E10b の出力（FB データ）を確かめる。0 円以下の会員（会員 5・6）が外れて、会員 1～4 の 4 件になる。
# 使い方: python R014-E10b.check.py <作業フォルダー>
# 期待値は、架空データ（#db demo）の 12 月度に、会員 5 と 6 の会費調整を入れたもの。形式の出どころは FMKaiin/AppBankFile.cs。
import os
import sys

work = sys.argv[1]
path = os.path.join(work, "out", "ZENGIN.TXT")
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


data = open(path, "rb").read()
text = data.decode("cp932")
check("Shift_JIS として読めて、書き戻すと同じバイト列になる", data, text.encode("cp932"))

body = data.replace(b"\r\n", b"").replace(b"\n", b"")
check("全体の長さが 120 バイトの倍数", 0, len(body) % 120)
records = [body[i:i + 120] for i in range(0, len(body), 120)]
check("レコード数（ヘッダー 1 + データ 4 + トレーラー 1 + エンド 1）", 7, len(records))
kinds = "".join(chr(r[0]) for r in records)
check("データ区分の並び", "1222289", kinds)

if len(records) == 7:
    customers = []
    amounts = []
    names = []
    for r in records[1:5]:
        d = r.decode("cp932")
        customers.append(int(d[91:111]))
        amounts.append(int(d[80:90]))
        names.append(d[50:80].rstrip())
    check("データ: 顧客番号の並び（会員 5・6 が無い）", [10001, 10002, 10003, 10004], customers)
    check("データ: 金額（会員 1・4 は 25,650、会員 2・3 は 23,650）", [25650, 23650, 23650, 25650], amounts)
    check("データ: 預金者名", ["ﾐﾎﾝ ﾀﾛｳ", "ﾐﾎﾝ ﾊﾅｺ", "ﾌｼﾞｻﾜ ｲﾁﾛｳ", "ｼｮｳﾅﾝ ﾐｻｷ"], names)
    check("データ: 金額の合計", 98600, sum(amounts))

    trail = records[5].decode("cp932")
    check("トレーラー: 合計件数（6 桁）", "000004", trail[1:7])
    check("トレーラー: 合計金額（12 桁）", "000000098600", trail[7:19])
    check("エンド: 残りは空白", " " * 119, records[6].decode("cp932")[1:])

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
