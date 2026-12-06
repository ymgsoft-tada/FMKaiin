# E-14 の出力（FB データ）を確かめる。FB の合計が、編集した後の引落データの口座引落分（149,400 円）と一致する。
# 使い方: python E-14.check.py <作業フォルダー>
# 期待値は、架空データ（#db demo）の 12 月度で、会員 1 の行を +1,500 円、会員 7 の行を +1,000 円にしたもの。
# 引落データの合計 176,050 円のうち、会員 7（現金）の 26,650 円を除いた 149,400 円が、FB の合計になる。形式の出どころは FMKaiin/AppBankFile.cs。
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
check("レコード数（ヘッダー 1 + データ 6 + トレーラー 1 + エンド 1）", 9, len(records))
kinds = "".join(chr(r[0]) for r in records)
check("データ区分の並び", "122222289", kinds)

if len(records) == 9:
    customers = []
    amounts = []
    for r in records[1:7]:
        d = r.decode("cp932")
        customers.append(int(d[91:111]))
        amounts.append(int(d[80:90]))
    check("データ: 顧客番号の並び（会員 7 の現金は無い）", [10001, 10002, 10003, 10004, 10005, 10006], customers)
    check("データ: 金額（会員 1 は 25,650 + 1,500 = 27,150）", [27150, 23650, 23650, 25650, 23650, 25650], amounts)
    check("データ: 金額の合計", 149400, sum(amounts))

    trail = records[7].decode("cp932")
    check("トレーラー: 合計件数（6 桁）", "000006", trail[1:7])
    check("トレーラー: 合計金額（12 桁）= 引落データの口座引落分", "000000149400", trail[7:19])
    check("エンド: 残りは空白", " " * 119, records[8].decode("cp932")[1:])

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
