using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using ComponentPrint;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 会員情報 印刷（1 会員 1 ページ）
	/// </summary>
	class ReportKaiinJoho
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepKaiinJohoFilename}";

		/// <summary>OP前・OP後サイン（右上の赤い丸囲みの文字）。初期値は「出さない」</summary>
		public ReportCommon.eOpSign OpSign { get; set; }

		//¶ 2026/12/03 CC 1 ページに 1 会員
		private int MAX_LINE = 1;

		private DBView outView;

		//¶ 2026/12/03 CC 名称などを引くためのテーブル
		private DataTable dtKaiinKaihi;
		private DataTable dtKaihi;
		private DataTable dtKaiinIdo;
		private DataTable dtKaiinShinryoka;
		private DataTable dtShinryoka;
		private DataTable dtKaiinGakkai;
		private DataTable dtGakkai;
		private DataTable dtIshikai;
		private DataTable dtIryokikan;
		private DataTable dtShisetsuGyomu;
		private DataTable dtKumi;
		private DataTable dtKaisetsuShutai;
		private DataTable dtTantosha;

		//¶ 2026/12/31 CC 2 行以上入る欄の文字を縮めるときの、大きさの刻みと下限（ポイント）（QA-111）
		private const double FitFontStep = 0.25;
		private const double FitFontMin = 5;

		/// <summary>設計したフォントの大きさ（縮めた欄を、次のページで元の大きさに戻すために使う）</summary>
		private Dictionary<string, double> designFontSizes = new Dictionary<string, double>();

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="_outview">出力する会員（t_kaiin の行）</param>
		public ReportKaiinJoho(DBView _outview)
		{
			outView = _outview;

			dtKaiinKaihi = AppGlobal.DB.GetFillTable(TableProp.t_kaiin_kaihi);
			dtKaihi = AppGlobal.DB.GetFillTable(TableProp.t_kaihi);
			dtKaiinIdo = AppGlobal.DB.GetFillTable(TableProp.t_kaiin_ido);
			dtKaiinShinryoka = AppGlobal.DB.GetFillTable(TableProp.t_kaiin_shinryoka);
			dtShinryoka = AppGlobal.DB.GetFillTable(TableProp.t_shinryoka);
			dtKaiinGakkai = AppGlobal.DB.GetFillTable(TableProp.t_kaiin_gakkai);
			dtGakkai = AppGlobal.DB.GetFillTable(TableProp.t_gakkai);
			dtIshikai = AppGlobal.DB.GetFillTable(TableProp.t_ishikai);
			dtIryokikan = AppGlobal.DB.GetFillTable(TableProp.t_iryokikan);
			dtShisetsuGyomu = AppGlobal.DB.GetFillTable(TableProp.t_shisetsugyomu);
			dtKumi = AppGlobal.DB.GetFillTable(TableProp.t_kumicd);
			dtKaisetsuShutai = AppGlobal.DB.GetFillTable(TableProp.t_kaisetsushutai);
			dtTantosha = AppGlobal.DB.GetFillTable(TableProp.t_tantosha);
		}

		/// <summary>
		/// レポート作成
		/// </summary>
		public bool ReportExec(bool isDirect = false)
		{
			bool success = true;

			if (ComponentFile.FileIO.Exists(ReportFile) == false)
			{
				ErrLog.WriteLine("レポートファイルが見つかりません。");
				return false;
			}

			RepReportInfo repinfo = new RepReportInfo
												(
													ReportFile,
													ReportProp.CRepKaiinJoho,
													//¶ 2026/12/15 CC 印刷ジョブ名に、帳票の名前を入れた（以前は空で、PDF の最初のファイル名が定義の中の英字の名前になっていた）
													"会員情報",
													MAX_LINE,
													outView
												);

			repinfo.PrintSection += Repinfo_PrintSection;

			//¶ 2026/12/22 CC OP前・OP後サイン。題名の行の右端。直径 700（約 12mm）。すぐ下（760）に所属医師会の行があるので、これより大きくできない
			ReportCommon.SetOpSign(repinfo, new ReportCommon.OpSignInfo(OpSign, RepSectionType.Detail, 9850, 0, 700));

			if (repinfo.View.Count == 0)
			{
				//¶ 2026/12/03 CC 出力するデータがない
				AppMsgBox.Show(AppMsgBoxIndex.NoPrintData);
				return false;
			}

			//¶ 2026/12/03 CC 直接印刷
			if (isDirect == true)
			{
				repinfo.LoadReport();
				repinfo.Print();
			}
			else
			{
				//¶ 2026/12/03 CC プレビュー
				FormReportPreview2 frm = new FormReportPreview2();
				frm.Width = 1220;
				frm.SetReport(repinfo);

				frm.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
				frm.ShowDialog();

				if (frm.FormCloseReason == FormCloseReason.None)
				{
					success = false;
				}

				frm.Dispose();
			}

			return success;
		}

		private void Repinfo_PrintSection(object sender, RepReportEventArgs e)
		{
			if (e.Source.Section != RepSectionType.Detail)
			{
				return;
			}

			RepReport rep = (RepReport)sender;
			DataRow xrow = outView[( e.Page - 1 ) * MAX_LINE + e.Line].Row;
			int id_kaiin = Cast.Int(xrow[t_kaiin.FID_Kaiin]);

			//¶ 2026/12/03 CC フィールドは前の会員の値を持ち越すので、値が無い項目にも、空の文字を入れる

			//¶ 2026/12/03 CC --- 基本 ---
			setFieldValue(rep, CRepKaiinJoho.FFldCode, Cast.String(xrow[t_kaiin.FCD_Kaiin]).PadLeft(6, '0'));
			setFieldValue(rep, CRepKaiinJoho.FFldZaiseki, kbnName(enumKbn.DTypeZaiseki, xrow[t_kaiin.FKaiin_TypeZaiseki]));
			setFieldValue(rep, CRepKaiinJoho.FFldKaiinKbn, kbnName(enumKbn.DTypeKaiin, xrow[t_kaiin.FKaiin_TypeKaiin]));
			setFieldValue(rep, CRepKaiinJoho.FFldNyukai, dateText(xrow[t_kaiin.FKaiin_DateNyukai]));
			setFieldValue(rep, CRepKaiinJoho.FFldTaikaiDate, dateText(xrow[t_kaiin.FKaiin_DateTaikai]));
			setFieldValue(rep, CRepKaiinJoho.FFldIsekiNo, xrow[t_kaiin.FKaiin_IsekiTorokuNo]);
			setFieldValue(rep, CRepKaiinJoho.FFldIsekiDate, dateText(xrow[t_kaiin.FKaiin_DateIsekiToroku]));
			setFieldValue(rep, CRepKaiinJoho.FFldKana, xrow[t_kaiin.FKaiin_NameKana]);
			setFieldValue(rep, CRepKaiinJoho.FFldName, xrow[t_kaiin.FKaiin_Name]);
			setFieldValue(rep, CRepKaiinJoho.FFldKanaOld, xrow[t_kaiin.FKaiin_NameKanaOld]);
			setFieldValue(rep, CRepKaiinJoho.FFldNameOld, xrow[t_kaiin.FKaiin_NameOld]);
			setFieldValue(rep, CRepKaiinJoho.FFldBirth, dateText(xrow[t_kaiin.FKaiin_DateBirth]));
			setFieldValue(rep, CRepKaiinJoho.FFldSex, kbnName(enumKbn.DSex, xrow[t_kaiin.FKaiin_Sex]));
			setFieldValue(rep, CRepKaiinJoho.FFldIdomae, lookup(dtIshikai, t_ishikai.FID_Ishikai, xrow[t_kaiin.FID_Ishikai_Idomae], t_ishikai.FISK_Name));

			//¶ 2026/12/03 CC --- 所属医師会（日医・県医・市医の会費の名称）---
			setFieldValue(rep, CRepKaiinJoho.FFldNichii, ishikaiKaihiName(id_kaiin, eTypeIkai.Nichii));
			setFieldValue(rep, CRepKaiinJoho.FFldKeni, ishikaiKaihiName(id_kaiin, eTypeIkai.Keni));
			setFieldValue(rep, CRepKaiinJoho.FFldShii, ishikaiKaihiName(id_kaiin, eTypeIkai.Shii));

			//¶ 2026/12/03 CC --- 異動情報（異動年月日は、いちばん新しいもの）---
			DataRow[] idos = dtKaiinIdo.Select($"{t_kaiin_ido.FID_Kaiin} = {id_kaiin}", t_kaiin_ido.FIdoDate);
			List<string> idoLines = new List<string>();
			foreach (DataRow ido in idos)
			{
				idoLines.Add($"{dateText(ido[t_kaiin_ido.FIdoDate])}　{idoText(ido)}".TrimEnd());
			}
			setFieldValue(rep, CRepKaiinJoho.FFldIdoDate, idos.Length == 0 ? "" : dateText(idos[idos.Length - 1][t_kaiin_ido.FIdoDate]));
			//¶ 2026/12/31 CC 収まらないときは、古い異動から省く（QA-111）
			setFieldValue(rep, CRepKaiinJoho.FFldIdoInfo, string.Join("\r\n", idoLines), true);

			//¶ 2026/12/03 CC --- 退会情報 ---
			List<string> taikai = new List<string>();
			string jiyu = kbnName(enumKbn.DTypeTaikaiJiyu, xrow[t_kaiin.FKaiin_TypeTaikaiJiyu]);
			string jiyuMemo = Cast.String(xrow[t_kaiin.FKaiin_TaikaiEtcmemo]).Trim();
			if (jiyu != "" || jiyuMemo != "")
			{
				taikai.Add($"{jiyu}　{jiyuMemo}".Trim());
			}
			string idosaki = lookup(dtIshikai, t_ishikai.FID_Ishikai, xrow[t_kaiin.FID_Ishikai_Idosaki], t_ishikai.FISK_Name);
			if (idosaki != "")
			{
				taikai.Add($"異動先の医師会：{idosaki}");
			}
			setFieldValue(rep, CRepKaiinJoho.FFldTaikaiInfo, string.Join("\r\n", taikai));

			//¶ 2026/12/03 CC --- 所属施設 ---
			DataRow irk = find(dtIryokikan, t_iryokikan.FID_Iryokikan, xrow[t_kaiin.FID_Iryokikan]);
			if (irk != null)
			{
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuKana, irk[t_iryokikan.FIRK_Kana]);
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuName, irk[t_iryokikan.FIRK_Name]);
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuTel, telText(irk[t_iryokikan.FIRK_Tel1], null, irk[t_iryokikan.FIRK_Fax1]));
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuPost, irk[t_iryokikan.FIRK_Post]);
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuAddr, $"{irk[t_iryokikan.FIRK_Addr1]}　{irk[t_iryokikan.FIRK_Addr2]}".Trim());
				
				DataRow krow = find(dtKaisetsuShutai,t_kaisetsushutai.FID_Kaisetsushutai, irk[t_iryokikan.FIRK_KaisetsuShutai]);
				string kId = "";
				if(krow != null)
				kId = Cast.String(krow[t_kaisetsushutai.FKST_Code]);

				setFieldValue(rep, CRepKaiinJoho.FFldKaisetsu, $"{kId}　{lookup(dtKaisetsuShutai, t_kaisetsushutai.FID_Kaisetsushutai, irk[t_iryokikan.FIRK_KaisetsuShutai], t_kaisetsushutai.FKST_Name)}");

				string byosho = Cast.Bool(irk[t_iryokikan.FIRK_ByoshoUmu]) ? "有" : "無";
				if (Cast.Int(irk[t_iryokikan.FIRK_Kyoka]) > 0)
				{
					byosho += $"　{Cast.Int(irk[t_iryokikan.FIRK_Kyoka])}床";
				}
				setFieldValue(rep, CRepKaiinJoho.FFldByosho, byosho);

				//¶ 2026/12/11 CC 併設施設。介護施設・その他の両方がオンなら並べて出す。その他の名称は、その他がオンのときだけ出す
				string heisetsu = "";
				if (Cast.Bool(irk[t_iryokikan.FIRK_Kaigo]) == true)
				{
					heisetsu = "介護施設";
				}
				if (Cast.Bool(irk[t_iryokikan.FIRK_Etc]) == true)
				{
					string etc = "その他";
					if (Cast.String(irk[t_iryokikan.FIRK_Memo]).Trim() != "")
					{
						etc += $"：{Cast.String(irk[t_iryokikan.FIRK_Memo]).Trim()}";
					}
					heisetsu = $"{heisetsu}　{etc}".Trim('　');
				}
				setFieldValue(rep, CRepKaiinJoho.FFldHeisetsu, heisetsu);
				setFieldValue(rep, CRepKaiinJoho.FFldKumi, lookup(dtKumi, t_kumicd.FID_KumiCode, irk[t_iryokikan.FIRK_KumiCode], t_kumicd.FKMC_Name));
			}
			else
			{
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuKana, "");
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuName, "");
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuTel, "");
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuPost, "");
				setFieldValue(rep, CRepKaiinJoho.FFldShisetsuAddr, "");
				setFieldValue(rep, CRepKaiinJoho.FFldKaisetsu, "");
				setFieldValue(rep, CRepKaiinJoho.FFldByosho, "");
				setFieldValue(rep, CRepKaiinJoho.FFldHeisetsu, "");
				setFieldValue(rep, CRepKaiinJoho.FFldKumi, "");
			}

			//¶ 2026/12/03 CC --- 自宅 ---
			setFieldValue(rep, CRepKaiinJoho.FFldJitakuTel, telText(xrow[t_kaiin.FKaiin_Tel1], xrow[t_kaiin.FKaiin_Tel2], xrow[t_kaiin.FKaiin_Fax]));
			setFieldValue(rep, CRepKaiinJoho.FFldJitakuPost, xrow[t_kaiin.FKaiin_Post]);
			setFieldValue(rep, CRepKaiinJoho.FFldJitakuAddr, $"{xrow[t_kaiin.FKaiin_Addr1]}　{xrow[t_kaiin.FKaiin_Addr2]}".Trim());
			setFieldValue(rep, CRepKaiinJoho.FFldMail, xrow[t_kaiin.FKaiin_Mail1]);
			setFieldValue(rep, CRepKaiinJoho.FFldBunsho, boolText(xrow[t_kaiin.FKaiin_BunshoSofusaki], "施設", "自宅"));
			setFieldValue(rep, CRepKaiinJoho.FFldFaxSaki, boolText(xrow[t_kaiin.FKaiin_FaxSofusaki], "施設", "自宅"));
			setFieldValue(rep, CRepKaiinJoho.FFldUchiwake, boolText(xrow[t_kaiin.FKaiin_KaihiUchiwake], "不要", "必要"));

			//¶ 2026/12/03 CC --- 施設・業務、診療科、学歴、学会、指定医 ---
			DataRow gyomu = find(dtShisetsuGyomu, t_shisetsugyomu.FID_ShisetsuGyomu, xrow[t_kaiin.FID_ShisetsuGyomu]);
			//¶ 2026/12/11 CC 名称は、会員データの画面・旧帳票と同じ「名称(前sys表示内容)」を出す。空のとき（45〜48 介護医療院）は、施設業務名称を出す
			string gyomuName = "";
			if (gyomu != null)
			{
				gyomuName = Cast.String(gyomu[t_shisetsugyomu.FSGY_DispName]).Trim();
				if (gyomuName == "")
				{
					gyomuName = Cast.String(gyomu[t_shisetsugyomu.FSGY_Name]).Trim();
				}
			}
			setFieldValue(rep, CRepKaiinJoho.FFldGyomu, gyomu == null ? "" : $"{gyomu[t_shisetsugyomu.FSGY_Code]}　{gyomuName}".Trim());
			//¶ 2026/12/03 CC 診療科名は、主と担当を、別の欄に 1 行ずつ出す（1 つの欄に 2 行で出すと、行が重なって印字されたため）
			setFieldValue(rep, CRepKaiinJoho.FFldShinryoMain, shinryoMainText(xrow[t_kaiin.FID_Shinryoka_Main]));
			setFieldValue(rep, CRepKaiinJoho.FFldShinryoTanto, shinryoTantoText(id_kaiin));
			setFieldValue(rep, CRepKaiinJoho.FFldShusshinKo, xrow[t_kaiin.FKaiin_ShusshinKo]);
			setFieldValue(rep, CRepKaiinJoho.FFldSotsugyo, yearMonthText(xrow[t_kaiin.FKaiin_DateSotsugyo]));
			setFieldValue(rep, CRepKaiinJoho.FFldShusshinIn, xrow[t_kaiin.FKaiin_ShusshinIn]);
			setFieldValue(rep, CRepKaiinJoho.FFldShuryo, yearMonthText(xrow[t_kaiin.FKaiin_DateShuryo]));
			setFieldValue(rep, CRepKaiinJoho.FFldGakui, yearMonthText(xrow[t_kaiin.FKaiin_DateShutokuGakui]));

			setFieldValue(rep, CRepKaiinJoho.FFldGakkai, gakkaiText(id_kaiin));

			setFieldValue(rep, CRepKaiinJoho.FFldShiteii, shiteiiText(Cast.Int(xrow[t_kaiin.FKaiin_Shiteii]), Cast.String(xrow[t_kaiin.FKaiin_ShiteiiEtc])));

			//¶ 2026/12/03 CC --- 銀行（指定口座①〜③）---
			setBank(rep, CRepKaiinJoho.FFldBank1, CRepKaiinJoho.FFldShiten1, CRepKaiinJoho.FFldKozaKbn1, CRepKaiinJoho.FFldKozaNo1, CRepKaiinJoho.FFldKozaName1,
				xrow[t_kaiin.FKaiin_BankCode1], xrow[t_kaiin.FKaiin_BankShitenCode1], xrow[t_kaiin.FKaiin_BankKozaType1], xrow[t_kaiin.FKaiin_BankKozaNo1], xrow[t_kaiin.FKaiin_BankKozaName1]);
			setBank(rep, CRepKaiinJoho.FFldBank2, CRepKaiinJoho.FFldShiten2, CRepKaiinJoho.FFldKozaKbn2, CRepKaiinJoho.FFldKozaNo2, CRepKaiinJoho.FFldKozaName2,
				xrow[t_kaiin.FKaiin_BankCode2], xrow[t_kaiin.FKaiin_BankShitenCode2], xrow[t_kaiin.FKaiin_BankKozaType2], xrow[t_kaiin.FKaiin_BankKozaNo2], xrow[t_kaiin.FKaiin_BankKozaName2]);
			setBank(rep, CRepKaiinJoho.FFldBank3, CRepKaiinJoho.FFldShiten3, CRepKaiinJoho.FFldKozaKbn3, CRepKaiinJoho.FFldKozaNo3, CRepKaiinJoho.FFldKozaName3,
				xrow[t_kaiin.FKaiin_BankCode3], xrow[t_kaiin.FKaiin_BankShitenCode3], xrow[t_kaiin.FKaiin_BankKozaType3], xrow[t_kaiin.FKaiin_BankKozaNo3], xrow[t_kaiin.FKaiin_BankKozaName3]);

			//¶ 2026/12/03 CC --- 最終更新 ---
			setFieldValue(rep, CRepKaiinJoho.FFldLastUser, lookup(dtTantosha, t_tantosha.FID_Tanto, xrow[t_kaiin.FLastUpdateUser], t_tantosha.FTNT_Name));
			setFieldValue(rep, CRepKaiinJoho.FFldLastUpdate, dateText(xrow[t_kaiin.FLastUpdate]));
		}

		/// <summary>
		/// 口座 1 つ分の欄に値を入れる（銀行コードが無い口座は、空欄にする）
		/// </summary>
		void setBank(RepReport rep, string fldBank, string fldShiten, string fldKbn, string fldNo, string fldName,
			object bankCode, object shitenCode, object kozaType, object kozaNo, object kozaName)
		{
			string bank = "";
			string shiten = "";
			string kbn = "";
			string no = "";
			string name = "";

			//¶ 2026/12/07 CC 未入力の銀行コードは DB に 0 で入っているので、0 も口座なしとする
			if (isNull(bankCode) == false && Cast.String(bankCode).Trim() != "" && Cast.Int(bankCode) != 0)
			{
				BankCode bc = AppGlobal.BankCodeMg.GetBankCode(Cast.Int(bankCode));
				//¶ 2026/12/31 CC 銀行コードマスタに無い銀行・支店は、名称に印を出す（QA-009）
				bank = $"{Cast.String(bankCode).PadLeft(4, '0')}　{( bc == null ? ReportCommon.UnknownBankName : bc.Name )}".Trim();

				shiten = $"{ReportCommon.GetShitenCodeText(Cast.Int(bankCode), Cast.Int(shitenCode))}　{ReportCommon.GetShitenName(Cast.Int(bankCode), Cast.Int(shitenCode))}".Trim();

				kbn = kbnName(enumKbn.DTypeKoza, kozaType);
				//¶ 2026/12/31 CC 口座番号が未登録のときは、0 で埋めずに空にする（QA-012）
				no = ReportCommon.GetKozaNoText(Cast.String(kozaNo));
				name = Cast.String(kozaName);
			}

			setFieldValue(rep, fldBank, bank);
			setFieldValue(rep, fldShiten, shiten);
			setFieldValue(rep, fldKbn, kbn);
			setFieldValue(rep, fldNo, no);
			setFieldValue(rep, fldName, name);
		}

		/// <summary>
		/// 会員の、日医・県医・市医の会費の名称
		/// </summary>
		string ishikaiKaihiName(int id_kaiin, eTypeIkai type)
		{
			List<string> names = new List<string>();

			//¶ 2026/12/22 CC 会費コードの順に出す（以前は登録順）
			foreach (DataRow row in dtKaiinKaihi.Select($"{t_kaiin_kaihi.FID_Kaiin} = {id_kaiin} AND {t_kaiin_kaihi.FKaihiTypeIkai} = {(int)type}")
				.OrderBy(x => masterCode(dtKaihi, t_kaihi.FID_Kaihi, x[t_kaiin_kaihi.FID_Kaihi], t_kaihi.FCD_Kaihi)))
			{
				DataRow kaihi = find(dtKaihi, t_kaihi.FID_Kaihi, row[t_kaiin_kaihi.FID_Kaihi]);
				if (kaihi != null)
				{
					string name = Cast.String(kaihi[t_kaihi.FKaihi_ShortName]).Trim();
					names.Add(name != "" ? name : Cast.String(kaihi[t_kaihi.FKaihi_Name]).Trim());
				}
			}

			return string.Join("、", names);
		}

		/// <summary>
		/// 異動情報 1 件の、事由・詳細・メモ（入力の画面の一覧と同じ内容）
		/// </summary>
		string idoText(DataRow ido)
		{
			eTypeIdoJiyu kbn = (eTypeIdoJiyu)Cast.Int(ido[t_kaiin_ido.FIdoJiyuKbn]);
			string detail = "";
			string memo = "";

			switch (kbn)
			{
				//¶ 2026/12/03 CC 医師会の異動・施設開業・施設異動
				case eTypeIdoJiyu.Ido:
					detail = kbnName(enumKbn.DIdoShisetsu, ido[t_kaiin_ido.FIdoJiyuDetail_Ido]);
					memo = Cast.String(ido[t_kaiin_ido.FIdoJiyuDetail_IdoMemo]);
					break;

				//¶ 2026/12/03 CC 会員区分の変更
				case eTypeIdoJiyu.Kaiin:
					detail = kbnName(enumKbn.DIdoKaiinHenko, ido[t_kaiin_ido.FIdoJiyuDetail_Kaiin]);
					memo = Cast.String(ido[t_kaiin_ido.FIdoJiyuDetail_KaiinMemo]);
					break;

				//¶ 2026/12/03 CC 施設所在地変更
				case eTypeIdoJiyu.Shozai:
					detail = kbnName(enumKbn.DIdoShozai, ido[t_kaiin_ido.FIdoJiyuDetail_Shozai]);
					memo = Cast.String(ido[t_kaiin_ido.FIdoJiyuDetail_ShozaiMemo]);
					break;

				//¶ 2026/12/03 CC 現住所変更
				case eTypeIdoJiyu.Address:
					detail = kbnName(enumKbn.DIdoAddress, ido[t_kaiin_ido.FIdoJiyuDetail_Address]);
					memo = Cast.String(ido[t_kaiin_ido.FIdoJiyuDetail_AddressMemo]);
					break;

				//¶ 2026/12/03 CC その他
				case eTypeIdoJiyu.Etc:
					detail = kbnName(enumKbn.DIdoEtc, ido[t_kaiin_ido.FIdoJiyuDetail_Etc]);
					memo = Cast.String(ido[t_kaiin_ido.FIdoJiyuDetail_EtcMemo]);
					break;

				default:
					break;
			}

			return $"{kbnName(enumKbn.DTypeIdoJiyu, ido[t_kaiin_ido.FIdoJiyuKbn])}　{detail}　{memo.Trim()}".Trim();
		}

		/// <summary>
		/// 診療科目（主）
		/// </summary>
		string shinryoMainText(object id_main)
		{
			string main = shinryokaName(id_main);
			return main == "" ? "" : $"主：{main}";
		}

		/// <summary>
		/// 診療科目（担当）
		/// </summary>
		string shinryoTantoText(int id_kaiin)
		{
			List<string> tanto = new List<string>();
			//¶ 2026/12/22 CC 診療科コードの順に出す（以前は登録順）
			foreach (DataRow row in dtKaiinShinryoka.Select($"{t_kaiin_shinryoka.FID_Kaiin} = {id_kaiin}")
				.OrderBy(x => masterCode(dtShinryoka, t_shinryoka.FID_Shinryoka, x[t_kaiin_shinryoka.FID_Shinryoka], t_shinryoka.FSRK_Code)))
			{
				string name = shinryokaName(row[t_kaiin_shinryoka.FID_Shinryoka]);
				if (name != "")
				{
					tanto.Add(name);
				}
			}

			return tanto.Count == 0 ? "" : $"担当：{string.Join("、", tanto)}";
		}

		/// <summary>
		/// 診療科のコードと名称
		/// </summary>
		string shinryokaName(object id)
		{
			DataRow row = find(dtShinryoka, t_shinryoka.FID_Shinryoka, id);
			if (row == null)
			{
				return "";
			}
			return $"{Cast.String(row[t_shinryoka.FSRK_Code]).PadLeft(2, '0')} {row[t_shinryoka.FSRK_Name]}".Trim();
		}

		//¶ 2026/12/22 CC 並べ替え用。マスターのコード（マスターに無ければ最後）
		int masterCode(DataTable table, string idField, object id, string codeField)
		{
			DataRow row = find(table, idField, id);
			return row == null ? int.MaxValue : Cast.Int(row[codeField]);
		}

		/// <summary>
		/// 所属学会の名称
		/// </summary>
		string gakkaiText(int id_kaiin)
		{
			List<string> names = new List<string>();

			//¶ 2026/12/22 CC 学会コードの順に出す（以前は登録順）
			foreach (DataRow row in dtKaiinGakkai.Select($"{t_kaiin_gakkai.FID_Kaiin} = {id_kaiin}")
				.OrderBy(x => masterCode(dtGakkai, t_gakkai.FID_Gakkai, x[t_kaiin_gakkai.FID_Gakkai], t_gakkai.FGKAI_Code)))
			{
				string name = lookup(dtGakkai, t_gakkai.FID_Gakkai, row[t_kaiin_gakkai.FID_Gakkai], t_gakkai.FGKAI_Name);
				if (name != "")
				{
					DataRow grow = find(dtGakkai, t_gakkai.FID_Gakkai, row[t_kaiin_gakkai.FID_Gakkai]);

					names.Add($"{grow[t_gakkai.FGKAI_Code]} {name}");
				}
			}

			return string.Join("、", names);
		}

		/// <summary>
		/// 指定医（チェックの付いているものの名称。名称は、入力の画面と同じ）
		/// </summary>
		string shiteiiText(int shiteii, string etc)
		{
			KeyValuePair<AppConst.eShiteii, string>[] items =
			{
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Hokeni, "保険医"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Botai, "母体保護法"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Seishin, "精神保護"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Seikatsu, "生活保護"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Rosai, "労災"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Kekkaku, "結核"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Shogai, "身体障碍者"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Genbaku, "原爆一般"),
				new KeyValuePair<AppConst.eShiteii, string>(AppConst.eShiteii.Nanbyo, "難病"),
			};

			List<string> names = new List<string>();
			foreach (KeyValuePair<AppConst.eShiteii, string> item in items)
			{
				if (( shiteii & (int)item.Key ) != 0)
				{
					names.Add(item.Value);
				}
			}
			if (( shiteii & (int)AppConst.eShiteii.Etc ) != 0)
			{
				names.Add(etc.Trim() == "" ? "その他" : $"その他（{etc.Trim()}）");
			}

			return string.Join("、", names);
		}

		/// <summary>
		/// 電話・携帯・FAX を 1 行にまとめる（値のあるものだけ）
		/// </summary>
		string telText(object tel, object mobile, object fax)
		{
			List<string> parts = new List<string>();

			if (Cast.String(tel).Trim() != "") parts.Add($"TEL {Cast.String(tel).Trim()}");
			if (Cast.String(mobile).Trim() != "") parts.Add($"携帯 {Cast.String(mobile).Trim()}");
			if (Cast.String(fax).Trim() != "") parts.Add($"FAX {Cast.String(fax).Trim()}");

			return string.Join("　　", parts);
		}

		/// <summary>
		/// 値が無い（null・DBNull）かどうか
		/// </summary>
		bool isNull(object value)
		{
			return ( value == null || value == DBNull.Value );
		}

		/// <summary>
		/// 年月日（基本情報の日付表示（和暦・西暦）に従う）。値が無ければ空
		/// </summary>
		string dateText(object value)
		{
			if (isNull(value) == true)
			{
				return "";
			}
			return AppSDate.GetDate(Cast.DateTime(value));
		}

		/// <summary>
		/// 年月（基本情報の日付表示（和暦・西暦）に従う）。値が無ければ空
		/// </summary>
		string yearMonthText(object value)
		{
			if (isNull(value) == true)
			{
				return "";
			}
			return AppSDate.GetYearMonth(Cast.DateTime(value));
		}

		/// <summary>
		/// true / false の項目の表示。値が無ければ空
		/// </summary>
		string boolText(object value, string trueText, string falseText)
		{
			if (isNull(value) == true)
			{
				return "";
			}
			return Cast.Bool(value) ? trueText : falseText;
		}

		/// <summary>
		/// 区分の名称。値が無い・辞書に無い場合は空
		/// </summary>
		string kbnName(Dictionary<int, string> dic, object value)
		{
			if (isNull(value) == true)
			{
				return "";
			}

			int key = Cast.Int(value);
			return dic.ContainsKey(key) ? dic[key] : "";
		}

		/// <summary>
		/// ID で 1 行を探す。無ければ null
		/// </summary>
		DataRow find(DataTable table, string idField, object id)
		{
			if (isNull(id) == true)
			{
				return null;
			}

			DataRow[] rows = table.Select($"{idField} = {Cast.Int(id)}");
			return rows.Length == 0 ? null : rows[0];
		}

		/// <summary>
		/// ID で 1 行を探して、名称の項目を返す。無ければ空
		/// </summary>
		string lookup(DataTable table, string idField, object id, string nameField)
		{
			DataRow row = find(table, idField, id);
			return row == null ? "" : Cast.String(row[nameField]).Trim();
		}

		/// <summary>
		/// 指定したレポートのフィールドを取得します。
		/// </summary>
		RepTextField getField(RepReport rep, string name)
		{
			if (rep == null)
			{
				ErrLog.Assert("rep is null");
				return null;
			}
			if (rep.Fields.Contains(name) == false)
			{
				ErrLog.Assert($"illegal field name '{name}'");
				return null;
			}
			if (!( rep.Fields[name] is RepTextField ))
			{
				ErrLog.Assert($"not FlexReport's RepTextField '{name}'");
				return null;
			}

			return (RepTextField)rep.Fields[name];
		}

		//¶ 2026/12/31 CC 帳票の部品と同じ測り方に変えた。使うのは、2 行以上入る欄だけ（QA-111）
		/// <summary>
		/// 欄の幅で改行した文字が、いまのフォントの大きさでは、欄の高さに収まらないかどうかを調べる。
		/// </summary>
		bool isOverflow(RepTextField fld, string text)
		{
			//¶ 2026/12/31 CC 欄の内側の大きさ（twip）を、ポイントに直す（1 ポイント = 20 twip）
			double width = ( fld.Width - fld.MarginLeft - fld.MarginRight ) / 20.0;
			double height = ( fld.Height - fld.MarginTop - fld.MarginBottom ) / 20.0;

			RepFontMetrics metrics = RepFontMetrics.Get(fld.Font.DrawName, fld.Font.Bold, fld.Font.Italic);
			int lines = RepLineBreaker.Split(text, metrics, width / fld.Font.Size).Count;

			return ( lines * metrics.LineHeight * fld.Font.Size > height );
		}

		//¶ 2026/12/31 CC 追加（QA-111）
		/// <summary>
		/// 2 行以上入る欄で、改行しても収まらない文字を、フォントを小さくして収める。下限の大きさでも収まらなければ、省いて「…」を付ける。
		/// 1 行しか入らない欄は、何もしない（帳票の部品が、横に縮めるか、末尾を「…」にする。RepTextField.ShrinkTextToFit）。
		/// </summary>
		/// <param name="fld">フィールド</param>
		/// <param name="keepLast">収まらないときに、末尾ではなく先頭の行から省く（新しいものが下に並ぶ欄で使う）</param>
		void fitText(RepTextField fld, bool keepLast)
		{
			//¶ 2026/12/31 CC フォントの大きさは前のページの値を持ち越すので、設計した大きさに戻す
			if (designFontSizes.ContainsKey(fld.Name) == false)
			{
				designFontSizes.Add(fld.Name, fld.Font.Size);
			}
			fld.Font.Size = designFontSizes[fld.Name];

			//¶ 2026/12/31 CC 改行しない欄と、2 行が入らない高さの欄は、帳票の部品に任せる
			if (fld.WordWrap == false || isOverflow(fld, "1\n2") == true)
			{
				return;
			}

			while (isOverflow(fld, fld.Text) == true && fld.Font.Size - FitFontStep >= FitFontMin)
			{
				fld.Font.Size -= FitFontStep;
			}

			if (isOverflow(fld, fld.Text) == true)
			{
				fld.Text = keepLast ? omitHead(fld, fld.Text) : omitTail(fld, fld.Text);
			}
		}

		//¶ 2026/12/31 CC 追加（QA-111）
		/// <summary>
		/// 欄に収まるまで、先頭の行から省き、省いた所に「…」の行を置く。最後の 1 行だけでも収まらなければ、その末尾も省く。
		/// </summary>
		string omitHead(RepTextField fld, string text)
		{
			string[] lines = text.Split(new string[] { "\r\n" }, StringSplitOptions.None);
			string rest = text;

			for (int i = 1; i < lines.Length; i++)
			{
				rest = "…\r\n" + string.Join("\r\n", lines.Skip(i));
				if (isOverflow(fld, rest) == false)
				{
					return rest;
				}
			}

			return omitTail(fld, rest);
		}

		//¶ 2026/12/31 CC 追加（QA-111）
		/// <summary>
		/// 欄に収まる所まで末尾を省いて、「…」を付ける。
		/// </summary>
		string omitTail(RepTextField fld, string text)
		{
			//¶ 2026/12/31 CC 字の途中（サロゲートの組など）で切らないように、文字要素の区切りで切る
			int[] starts = System.Globalization.StringInfo.ParseCombiningCharacters(text);

			//¶ 2026/12/31 CC 残す文字要素の数を、収まる数（fit）と収まらない数（over）の間を半分ずつ狭めて求める
			int fit = 0;
			int over = starts.Length;
			while (over - fit > 1)
			{
				int mid = ( fit + over ) / 2;
				if (isOverflow(fld, text.Substring(0, starts[mid]) + "…") == true)
				{
					over = mid;
				}
				else
				{
					fit = mid;
				}
			}

			return text.Substring(0, starts[fit]).TrimEnd() + "…";
		}

		/// <summary>
		/// レポートのフィールドに値を登録します。
		/// </summary>
		/// <param name="rep">レポート</param>
		/// <param name="fldname">フィールド名</param>
		/// <param name="value">値</param>
		/// <param name="keepLast">2 行以上入る欄で収まらないときに、末尾ではなく先頭の行から省く</param>
		void setFieldValue(RepReport rep, string fldname, object value, bool keepLast = false)
		{
			RepTextField fld = getField(rep, fldname);

			if (fld != null)
			{
				fld.Text = Cast.String(value);

				//¶ 2026/12/31 CC 欄に収まらない文字は、帳票の部品の動き（改行・横に縮める・末尾を「…」にする）に任せ、
				//¶ 2026/12/31 CC 足りない分（2 行以上入る欄で、改行しても収まらないとき）だけ、ここで補う（QA-111）
				fitText(fld, keepLast);
			}
			else
			{
				ErrLog.WriteLine($"レポートフィールド「{fldname}」は見つかりません。");
			}
		}
	}
}
