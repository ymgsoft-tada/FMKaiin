# E-11 の出力（iFAX データ = BizFAX 宛先リスト）を確かめる。仕様は CC/調査/iFAX出力.md の 1～11。
# 使い方: python E-11.check.py <作業フォルダー>
# 期待値は、変更なしの架空データ（#db demo）のもの。形式の出どころは FMKaiin/AppIfaxFile.cs。
import os
import sys

work = sys.argv[1]
out_dir = os.path.join(work, "out")
path = os.path.join(out_dir, "ifax.txt")
ng = 0


def check(label, expected, actual):
    global ng
    if expected == actual:
        print("ok " + label)
    else:
        ng += 1
        print("NG " + label + " : 期待 " + repr(expected) + " / 実際 " + repr(actual))


def width(s):
    return len(s.encode("cp932", errors="replace"))


def fit(s, w):
    """Shift_JIS で w バイトに、文字単位で切り詰め・右空白埋め（AppIfaxFile.fitWidth と同じ）"""
    buf = ""
    n = 0
    for c in s:
        k = width(c)
        if n + k > w:
            break
        buf += c
        n += k
    return buf + " " * (w - n)


SP = "　"  # 全角空白（氏名の姓名の間）

# 会員コード → (氏名, 医療機関 ID)。make-demo-db.ps1 のとおり
kaiin = {
    10001: ("見本" + SP + "太郎", 1),
    10002: ("見本" + SP + "花子", 1),
    10003: ("藤沢" + SP + "一郎", 2),
    10004: ("湘南" + SP + "美咲", 2),
    10005: ("江島" + SP + "健", 2),
    10006: ("片瀬" + SP + "陽子", 3),
    10007: ("鵠沼" + SP + "誠", 3),
}
# 医療機関 ID → (名称, FAX 番号の数字)
kikan = {
    1: ("医療法人見本会" + SP + "みほん内科クリニック", "0466000002"),
    2: ("サンプル総合病院", "0466000012"),
    3: ("湘南みほん小児科医院", "0466000022"),
}


def line(group, cd):
    name, k = kaiin[cd]
    kname, fax = kikan[k]
    return group + "," + fax + "," + fit(kname, 20) + "/" + fit(name, 34) + "様/" + str(cd).zfill(6)


# 仕様 3: Shift_JIS（BOM なし）・CRLF
data = open(path, "rb").read()
check("BOM が付いていない", False, data.startswith(b"\xef\xbb\xbf"))
text = data.decode("cp932")
check("Shift_JIS として読めて、書き戻すと同じバイト列になる", data, text.encode("cp932"))
crlf = data.count(b"\r\n")
check("改行は CRLF だけ（LF だけの改行が無い）", data.count(b"\n"), crlf)
check("最後の行も CRLF で終わる", True, data.endswith(b"\r\n"))

raw_lines = data.split(b"\r\n")
check("最後の改行の後に余分な行が無い", b"", raw_lines[-1])
raw_lines = raw_lines[:-1]
lines = [x.decode("cp932") for x in raw_lines]

# 仕様 4: 1 行目は #GLIST-D*: が 1 回だけ
check("1 行目は #GLIST-D*:", "#GLIST-D*:", lines[0])
check("#GLIST-D*: は 1 回だけ", 1, sum(1 for x in lines if x.startswith("#GLIST-D*:")))

# 仕様 1: 1 ファイルに全グループ。out には、このファイルだけ（0 件の none.txt は作られない = 仕様 10）
check("出力フォルダーのファイルは ifax.txt だけ", ["ifax.txt"], sorted(os.listdir(out_dir)))

# 仕様 5・7・8・9: 宛先の行（会費 1 件につき 1 行。グループ昇順 → 会員コード昇順。在籍の会員だけ）
expected = []
for cd in (10001, 10004, 10006, 10007):  # グループ 45（内科医会）
    expected.append(line("45", cd))
for cd in sorted(kaiin):  # グループ 99（日医・県医・市医の 3 行）
    for _ in range(3):
        expected.append(line("99", cd))
check("宛先の行数（25 行）", 25, len(lines) - 1)
check("宛先の行（内容・並び）", expected, lines[1:])

# 1 行 78 バイト
check("宛先の各行が 78 バイト", [78] * 25, [len(x) for x in raw_lines[1:]])

# 仕様 11・FAX 番号: 未登録の行は無い
check("FAX 番号が 9999999999 の行が無い", 0, sum(1 for x in lines if x.split(",")[1:2] == ["9999999999"]))

# 仕様 8: 会費 1 件につき 1 行（グループ 99 の同じ会員は 3 行）
check("グループ 99 の会員 010001 は 3 行", 3, sum(1 for x in lines if x.startswith("99,") and x.endswith("/010001")))
check("グループ 45 の会員 010001 は 1 行", 1, sum(1 for x in lines if x.startswith("45,") and x.endswith("/010001")))
# 退会の会員 8 は出ない
check("退会の会員（010008）は出ない", 0, sum(1 for x in lines if x.endswith("/010008")))

# 独立した確認: 1 行を、文字列のまま書く（施設名 20 バイト = 全角 10 文字、氏名 34 バイト）
check(
    "会員 010001 の行（施設名は 20 バイトで切り詰め）",
    "45,0466000002,医療法人見本会" + SP + "みほ/見本" + SP + "太郎" + " " * 24 + "様/010001",
    lines[1],
)
check(
    "会員 010003 の行（施設名は不足分を空白埋め）",
    "99,0466000012,サンプル総合病院" + " " * 4 + "/藤沢" + SP + "一郎" + " " * 24 + "様/010003",
    lines[1 + 4 + 3 * 2],
)

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
