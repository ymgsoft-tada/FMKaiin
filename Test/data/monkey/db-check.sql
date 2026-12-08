# モンキー（M_モンキー.md）の後に行う DB の検査。各行の SQL が 0 を返すこと（ドライバーの check-db 命令で使う）
# 「増えない」で始まる行は、最初の check-db の値より増えないこと
#
# 1. 親の無い子の行（会員）
SELECT COUNT(*) FROM t_kaiin_kaihi WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin)
SELECT COUNT(*) FROM t_kaiin_chosei WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin)
SELECT COUNT(*) FROM t_kaiin_shinryoka WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin)
SELECT COUNT(*) FROM t_kaiin_gakkai WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin)
SELECT COUNT(*) FROM t_kaiin_ido WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin)
SELECT COUNT(*) FROM t_hikiotoshi WHERE ID_Kaiin NOT IN (SELECT ID_Kaiin FROM t_kaiin)
# 2. 親の無い子の行（マスター）
SELECT COUNT(*) FROM t_kaiin_kaihi WHERE ID_Kaihi NOT IN (SELECT ID_Kaihi FROM t_kaihi)
SELECT COUNT(*) FROM t_kaiin_chosei WHERE ID_Kaihi NOT IN (SELECT ID_Kaihi FROM t_kaihi)
SELECT COUNT(*) FROM t_hikiotoshi WHERE ID_Kaihi NOT IN (SELECT ID_Kaihi FROM t_kaihi)
SELECT COUNT(*) FROM t_kaiin_shinryoka WHERE ID_Shinryoka NOT IN (SELECT ID_Shinryoka FROM t_shinryoka)
SELECT COUNT(*) FROM t_kaiin_gakkai WHERE ID_Gakkai NOT IN (SELECT ID_Gakkai FROM t_gakkai)
SELECT COUNT(*) FROM t_iryokikan_shinryoka WHERE ID_Iryokikan NOT IN (SELECT ID_Iryokikan FROM t_iryokikan)
SELECT COUNT(*) FROM t_iryokikan_shinryoka WHERE ID_Shinryoka NOT IN (SELECT ID_Shinryoka FROM t_shinryoka)
SELECT COUNT(*) FROM t_kaiin WHERE ID_Iryokikan <> 0 AND ID_Iryokikan NOT IN (SELECT ID_Iryokikan FROM t_iryokikan)
SELECT COUNT(*) FROM t_kaiin WHERE ID_Shinryoka_Main <> 0 AND ID_Shinryoka_Main NOT IN (SELECT ID_Shinryoka FROM t_shinryoka)
# 3. 重複
SELECT COUNT(*) FROM (SELECT ID_Kaiin FROM t_kaiin GROUP BY ID_Kaiin HAVING COUNT(*) > 1)
SELECT COUNT(*) FROM (SELECT CD_Kaiin FROM t_kaiin GROUP BY CD_Kaiin HAVING COUNT(*) > 1)
SELECT COUNT(*) FROM (SELECT ID_Kaihi FROM t_kaihi GROUP BY ID_Kaihi HAVING COUNT(*) > 1)
SELECT COUNT(*) FROM (SELECT CD_Kaihi FROM t_kaihi GROUP BY CD_Kaihi HAVING COUNT(*) > 1)
SELECT COUNT(*) FROM (SELECT CD_Tanto FROM t_tantosha GROUP BY CD_Tanto HAVING COUNT(*) > 1)
SELECT COUNT(*) FROM (SELECT ID_Iryokikan FROM t_iryokikan GROUP BY ID_Iryokikan HAVING COUNT(*) > 1)
SELECT COUNT(*) FROM (SELECT ID_Shinryoka FROM t_shinryoka GROUP BY ID_Shinryoka HAVING COUNT(*) > 1)
# 4. 必須の列の空欄（会員の必須は FormKaiin2_DlgEntry.validateRow）
SELECT COUNT(*) FROM t_kaiin WHERE CD_Kaiin IS NULL
SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_Name IS NULL OR Kaiin_Name = ''
SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_NameKana IS NULL OR Kaiin_NameKana = ''
SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_DateNyukai IS NULL
SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_DateToroku IS NULL
# テンプレートには、名前の空の会費が最初から 443 行ある（コード 10000 番台など）。入力画面では名前は必須（FormMasterKaihi2_DlgEntry.validateRow）なので、増えないことを見る
増えない SELECT COUNT(*) FROM t_kaihi WHERE Kaihi_Name IS NULL OR Kaihi_Name = ''
SELECT COUNT(*) FROM t_tantosha WHERE TNT_Name IS NULL OR TNT_Name = ''
