# E-12 の出力（iFAX データ）を確かめる。グループ指定、FAX 未登録、FAX 送付先が自宅、20 バイトを超える施設名、
# Shift_JIS に無い文字、在籍区分（退会は出ない）。
# 使い方: python E-12.check.py <作業フォルダー>
# 期待値は、E-12.txt の sql で変えた後の架空データのもの。形式の出どころは FMKaiin/AppIfaxFile.cs。
import os
import sys

work = sys.argv[1]
out_dir = os.path.join(work, "out")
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


def enc(s):
    return s.encode("cp932", errors="replace")


SP = "　"  # 全角空白

# 会員コード → (氏名（ファイルに出る形）, FAX 番号, 施設名, 施設名を判定するか)
# 氏名の「?」は、Shift_JIS に無いアラビア文字（E-12.txt で会員 4 に入れた）が変換された形
FAC1 = "医療法人見本会" + SP + "みほん内科クリニック"
FAC2 = "ABCDE総合病院センターXYZ"
FAC3 = "湘南みほん小児科医院"
members = {
    10001: ("見本" + SP + "太郎", "0466000002", FAC1, True),
    10002: ("見本" + SP + "花子", "0451234567", FAC1, False),  # FAX 送付先が自宅
    10004: ("湘南" + SP + "?咲", "0466000012", FAC2, True),
    10005: ("江島" + SP + "健", "9999999999", FAC2, False),  # FAX 送付先が自宅で、会員の FAX が未設定
    10006: ("片瀬" + SP + "陽子", "9999999999", FAC3, True),  # 施設の FAX が NULL
    10007: ("鵠沼" + SP + "誠", "9999999999", FAC3, True),
}


def read_lines(name):
    data = open(os.path.join(out_dir, name), "rb").read()
    check(name + ": BOM が付いていない", False, data.startswith(b"\xef\xbb\xbf"))
    text = data.decode("cp932")
    check(name + ": Shift_JIS として読めて、書き戻すと同じバイト列になる", data, text.encode("cp932"))
    check(name + ": 改行は CRLF だけで、最後も CRLF", (data.count(b"\n"), True), (data.count(b"\r\n"), data.endswith(b"\r\n")))
    parts = data.split(b"\r\n")
    return data, parts[:-1]


def compare(name, group_members, raw_lines):
    """raw_lines の 2 行目以降が、group_members の並び（(グループ, 会員コード) のリスト）と一致するか"""
    check(name + ": 1 行目は #GLIST-D*:", b"#GLIST-D*:", raw_lines[0])
    body = raw_lines[1:]
    check(name + ": 宛先の行数", len(group_members), len(body))
    check(name + ": 宛先の各行が 78 バイト", [78] * len(body), [len(x) for x in body])
    check(name + ": 宛先の並び（グループ・会員コード）",
          [(g, cd) for g, cd in group_members],
          [(x[0:2].decode("cp932"), int(x[-6:])) for x in body])
    for (g, cd), x in zip(group_members, body):
        nm, fax, fac, judge = members[cd]
        label = name + ": " + g + " 会員 " + str(cd)
        check(label + " 先頭（グループ,FAX 番号,）", enc(g + "," + fax + ","), x[0:14])
        check(label + " 区切りの /", b"/", x[34:35])
        check(label + " 氏名（34 バイト）+ 様", enc(fit(nm, 34) + "様/" + str(cd).zfill(6)), x[35:])
        if judge:
            check(label + " 施設名（20 バイト）", enc(fit(fac, 20)), x[14:34])
        else:
            # 自宅の会員に施設名を出すかは未確定。判定せず、表示だけにする
            print("   情報 " + label + " 施設名の欄: " + repr(x[14:34].decode("cp932")))


order45 = [("45", cd) for cd in (10001, 10004, 10006, 10007)]
order99 = [("99", cd) for cd in sorted(members) for _ in range(3)]

# 全グループ
all_data, all_lines = read_lines("all.txt")
compare("all.txt", order45 + order99, all_lines)
check("all.txt: 退会にした会員（010003）が出ない", 0, sum(1 for x in all_lines if x.endswith(b"/010003")))
check("all.txt: 退会の会員（010008）が出ない", 0, sum(1 for x in all_lines if x.endswith(b"/010008")))
check("all.txt: 9999999999 の行（会員 5 が 3 行、会員 6・7 が 4 行ずつ = 11 行）", 11,
      sum(1 for x in all_lines[1:] if x[3:13] == b"9999999999"))

# 20 バイトの境界が全角文字の途中: 19 バイト + 空白 1（会員 4 の行）
row4 = [x for x in all_lines[1:] if x.endswith(b"/010004")][0]
check("施設名が 20 バイトを超える行は、文字単位で切って空白埋め", enc("ABCDE総合病院センタ "), row4[14:34])
# Shift_JIS に無い文字は「?」。氏名の欄は 34 バイトに揃う
check("Shift_JIS に無い文字は ? になる", enc("湘南" + SP + "?咲" + " " * 25), row4[35:69])

# 全グループの 2 回目（空欄に戻した）は、1 回目と同じ内容
data2 = open(os.path.join(out_dir, "all2.txt"), "rb").read()
check("all2.txt: all.txt と同じバイト列", all_data, data2)

# グループ 45 だけ
_, lines45 = read_lines("g45.txt")
compare("g45.txt", order45, lines45)
check("g45.txt: all.txt のグループ 45 の行と同じ", all_lines[1:5], lines45[1:])

# グループ 99 だけ
_, lines99 = read_lines("g99.txt")
compare("g99.txt", order99, lines99)
check("g99.txt: all.txt のグループ 99 の行と同じ", all_lines[5:], lines99[1:])

# 0 件のグループ（コード 40）は、ファイルを作らない
check("出力フォルダーのファイル（g40.txt が無い）", ["all.txt", "all2.txt", "g45.txt", "g99.txt"], sorted(os.listdir(out_dir)))

if ng == 0:
    print("ALL PASSED")
sys.exit(0 if ng == 0 else 1)
