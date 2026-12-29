# X07 でたらめな入力の後に見る不変条件（product-model.md の 4 章）。Test/data/monkey/db-check.sql（親の無い行・重複・必須の空欄）に足して使う
# 各行の SQL が 0 を返すこと。「増えない」で始まる行は、最初の check-db の値より増えないこと（テストデータに最初からあるもの、要確認のもの）
#
# INV-07 支払方法 0（未設定）の行。会費額調整の画面と参加医会の取込は止めていない（要確認 ⑮）ので、増えないことだけを見る
増えない SELECT COUNT(*) FROM t_hikiotoshi WHERE Hiki_Shiharai IS NULL OR Hiki_Shiharai = 0
増えない SELECT COUNT(*) FROM t_kaiin_chosei WHERE KCS_Shiharai IS NULL OR KCS_Shiharai = 0
増えない SELECT COUNT(*) FROM t_kaiin_kaihi WHERE KaihiShiharai IS NULL OR KaihiShiharai = 0
# 支払方法は 0・1・2・3・9 のどれか（3 章「取りうる値」）
SELECT COUNT(*) FROM t_hikiotoshi WHERE Hiki_Shiharai NOT IN (0, 1, 2, 3, 9)
SELECT COUNT(*) FROM t_kaiin_chosei WHERE KCS_Shiharai NOT IN (0, 1, 2, 3, 9)
SELECT COUNT(*) FROM t_kaiin_kaihi WHERE KaihiShiharai NOT IN (0, 1, 2, 3, 9)
# 引落データの必須の列
SELECT COUNT(*) FROM t_hikiotoshi WHERE Hiki_DateYM IS NULL OR Hiki_Cost IS NULL
SELECT COUNT(*) FROM t_kaiin_chosei WHERE KCS_DateYM IS NULL OR KCS_Cost IS NULL
# INV-62 引落の ID の重複
SELECT COUNT(*) FROM (SELECT ID_Hikiotoshi FROM t_hikiotoshi GROUP BY ID_Hikiotoshi HAVING COUNT(*) > 1)
# INV-64 会員ごとに、日医・県医・市医の会費設定が 1 行ずつ
増えない SELECT COUNT(*) FROM t_kaiin WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin_kaihi WHERE KaihiTypeIkai = 1)
増えない SELECT COUNT(*) FROM t_kaiin WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin_kaihi WHERE KaihiTypeIkai = 2)
増えない SELECT COUNT(*) FROM t_kaiin WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin_kaihi WHERE KaihiTypeIkai = 3)
増えない SELECT COUNT(*) FROM (SELECT ID_Kaiin, KaihiTypeIkai FROM t_kaiin_kaihi WHERE KaihiTypeIkai IN (1, 2, 3) GROUP BY ID_Kaiin, KaihiTypeIkai HAVING COUNT(*) > 1)
# INV-65 退会なら退会日がある（逆向きは日が過ぎると崩れるので見ない）
増えない SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_TypeZaiseki = 3 AND Kaiin_DateTaikai IS NULL
# 在籍区分は 1・2・3 のどれか
SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_TypeZaiseki NOT IN (1, 2, 3)
# INV-66 入会年月日 ≦ 退会年月日
増えない SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_DateTaikai IS NOT NULL AND Kaiin_DateTaikai < Kaiin_DateNyukai
# INV-67 引落データと調整の年月は月の 1 日
SELECT COUNT(*) FROM t_hikiotoshi WHERE Day(Hiki_DateYM) <> 1
SELECT COUNT(*) FROM t_kaiin_chosei WHERE Day(KCS_DateYM) <> 1
# 担当者: 使える管理者（権限 1・2）が 1 人は残る
SELECT IIF(COUNT(*) > 0, 0, 1) FROM t_tantosha WHERE TNT_Auth IN (1, 2)
