# E-09 の出力（FB データ。全銀協の口座振替の形式）を確かめる。
# 使い方: python E-09.check.py <作業フォルダー>
# 期待値は、架空データ（#db demo）の 12 月度のもの。形式の出どころは FMKaiin/AppBankFile.cs。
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

# 文字コードは Shift_JIS。1 レコード 120 バイト
text = data.decode("cp932")
check("Shift_JIS として読めて、書き戻すと同じバイト列になる", data, text.encode("cp932"))

# 改行の有無と種類は、決めつけずに表示する（AppBankFile は、レコードの区切りを FileText.Write に任せている）
crlf = data.count(b"\r\n")
lf = data.count(b"\n") - crlf
print("   改行: CRLF " + str(crlf) + " 個、LF だけ " + str(lf) + " 個、全体 " + str(len(data)) + " バイト")

body = data.replace(b"\r\n", b"").replace(b"\n", b"")
check("全体の長さが 120 バイトの倍数", 0, len(body) % 120)
records = [body[i:i + 120] for i in range(0, len(body), 120)]
check("レコード数（ヘッダー 1 + データ 6 + トレーラー 1 + エンド 1）", 9, len(records))
if crlf > 0 or lf > 0:
    lines = data.replace(b"\r\n", b"\n").split(b"\n")
    lines = [x for x in lines if len(x) > 0]
    check("改行で区切った各行が 120 バイト", [120] * len(lines), [len(x) for x in lines])

kinds = "".join(chr(r[0]) for r in records)
check("データ区分の並び", "122222289", kinds)

if len(records) == 9:
    head = records[0].decode("cp932")
    check("ヘッダー: 種別コード 91（口座振替）", "91", head[1:3])
    check("ヘッダー: コード区分 1", "1", head[3:4])
    check("ヘッダー: 委託者コード（10 桁。t_bank の BNK_CodeCompany = 1）", "0000000001", head[4:14])
    check("ヘッダー: 委託者名（40 桁の先頭）", "ｼﾔﾀﾞﾝﾎｳｼﾞﾝﾌｼﾞｻﾜｼｲｼｶｲ", head[14:54].rstrip())
    check("ヘッダー: 引落日（月日 4 桁）", "1225", head[54:58])
    check("ヘッダー: 取引銀行番号（t_bank の BNK_Code = 2304）", "2304", head[58:62])

    total = 0
    customers = []
    for r in records[1:7]:
        d = r.decode("cp932")
        # 1 区分 / 4 銀行番号 / 15 銀行名 / 3 支店番号 / 15 支店名 / 4 ダミー / 1 預金種目 / 7 口座番号 / 30 預金者名 / 10 金額 / 1 新規コード / 20 顧客番号 / 9 ダミー
        check("データ: 引落銀行番号（横浜銀行 0138）", "0138", d[1:5])
        check("データ: 預金種目 1（普通）", "1", d[42:43])
        total += int(d[80:90])
        check("データ: 新規コード 0", "0", d[90:91])
        customers.append(int(d[91:111]))
    check("データ: 顧客番号（会員コード）の並び", [10001, 10002, 10003, 10004, 10005, 10006], customers)
    check("データ: 金額の合計", 147900, total)

    first = records[1].decode("cp932")
    check("データ 1 件目: 口座番号", "1000001", first[43:50])
    check("データ 1 件目: 預金者名", "ﾐﾎﾝ ﾀﾛｳ", first[50:80].rstrip())
    check("データ 1 件目: 金額（会員 1 は 25,650 円）", "0000025650", first[80:90])

    trail = records[7].decode("cp932")
    check("トレーラー: 合計件数（6 桁）", "000006", trail[1:7])
    check("トレーラー: 合計金額（12 桁）", "000000147900", trail[7:19])
    check("エンド: 残りは空白", " " * 119, records[8].decode("cp932")[1:])

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
