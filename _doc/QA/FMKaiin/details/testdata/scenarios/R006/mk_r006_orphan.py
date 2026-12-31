import gen_r006 as g
head = """# R006-orphan マスターに無いもの・口座の欠けを、DB に直に入れて出す。照らすのは R006-orphan.check.py（部品は r006_check.py）。作り方は mk_r006_orphan.py
#   期待値は正しい動き（r006_check.py の先頭）
#   会員マスターに無い会員（ID 9999）の引落 2026/11、会費マスターに無い会費（ID 99999）の調整 2026/05 と引落 2026/12（会員 ID 1）
#   会費 12000 の銀行を銀行マスターに無い 9999 に、12010 の口座番号を空に、12020 のコードを 0 に、会員 ID 2 の口座①の番号を空に
#   会費マスターに無い会費の引落がある月（2026/12）の会費月別内訳は、R006-orphan-qa118 に分けた（F9 で止まると、この照らしが流れないため）
#qa QA-121 QA-123 QA-124
#db qa-demo
#timeout 1200
sql INSERT INTO t_hikiotoshi (ID_Hikiotoshi, ID_Kaiin, ID_Kaihi, Hiki_DateYM, Hiki_Cost, Hiki_Shiharai, LastUpdate, LastUpdateUser) VALUES (900001, 9999, 1, #2026/11/01#, 1234, 1, #2026/11/10#, 1)
sql INSERT INTO t_kaiin_chosei (ID_Kaiin, ID_Kaihi, KCS_DateYM, KCS_Cost, KCS_Memo, KCS_Shiharai, LastUpdate) VALUES (1, 99999, #2026/05/01#, 777, 'qa', 1, #2026/04/10#)
sql UPDATE t_kaihi SET Kaihi_BankCode = 9999 WHERE CD_Kaihi = 12000
sql UPDATE t_kaihi SET Kaihi_BankKozaNo = NULL WHERE CD_Kaihi = 12010
sql UPDATE t_kaihi SET CD_Kaihi = 0 WHERE CD_Kaihi = 12020
sql UPDATE t_kaiin SET Kaiin_BankKozaNo1 = NULL WHERE ID_Kaiin = 2
sql INSERT INTO t_hikiotoshi (ID_Hikiotoshi, ID_Kaiin, ID_Kaihi, Hiki_DateYM, Hiki_Cost, Hiki_Shiharai, LastUpdate, LastUpdateUser) VALUES (900002, 1, 99999, #2026/12/01#, 4321, 1, #2026/12/10#, 1)
"""
blocks = [("R006", dict(name="r006-o2611", date="2026/11/01")), ("R007", dict(name="r007-o2026", date="2026/01/01")),
          ("R010", dict(name="r010-o2601", date="2026/01/01")), ("R008", dict(name="r008-o-t1", t=(1, 1))),
          ("R009", dict(name="r009-o-t1", t=(1, 1)))]
# 会費マスターに無い会費の引落がある月は、F9 で止まると前の照らしが流れないので、別のシナリオにする（QA-118）
head118 = """# R006-orphan-qa118 会費マスターに無い会費（ID 99999）の引落（2026/12、会員 ID 1）がある月の会費月別内訳（R006）を出す。R006-orphan の最後の段を分けたもの
#   期待値: 処理されない例外にならず、知らせの後にプレビューが出る。会費マスターに無い会費は「＊会費不明＊」の行になり、合計に入る（QA-118）。DB の作りは R006-orphan と同じ。作り方は mk_r006_orphan.py
#qa QA-118
""" + head[head.index("#db qa-demo"):]
blocks118 = [("R006", dict(name="r006-o2612", date="2026/12/01"))]
s = g.scenario("x", "qa-demo", blocks, 1200)
s = "login 1 mihon\n" + s.split("\n", 4)[4]
open("R006-orphan.txt", "w", encoding="utf-8", newline="\n").write(head + s)
s = g.scenario("x", "qa-demo", blocks118, 1200)
s = "login 1 mihon\n" + s.split("\n", 4)[4]
s = s.replace("key F9\n", "key F9\nmsgbox OK 会費マスターに無い会費の引落データがあります\n", 1)
s = s.replace("wait-long FormReportPreview2 300\nshow-value repInfo.MaxPage", "wait-long FormReportPreview2 300\nmust msgbox-none\nshow-value repInfo.MaxPage", 1)
open("R006-orphan-qa118.txt", "w", encoding="utf-8", newline="\n").write(head118 + s)
