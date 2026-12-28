using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using C1.Win.FlexReport;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
	/// <summary>
	/// 会員一覧表（銀行名）印刷
	/// tachi
	/// </summary>
	class ReportFlexKaiinList
	{       /// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepKaiinJohoFilename}";

		private DBView outView;
		private DBView dvBank;

		/// <summary>OP前・OP後サイン（右上の赤い丸囲みの文字）。初期値は「出さない」</summary>
		public ReportFlexCommon.eOpSign OpSign { get; set; }

		private int MAX_LINE = 15;
		private int dataCount = 0; //¶ 2026/12/07 CC 空行を足す前の件数（これより後ろの行は空行）

		/// <summary>
		/// 
		/// </summary>
		public ReportFlexKaiinList(DBView _outview)
		{
			outView = _outview;
			dvBank = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_bank_code));
			dvBank.SortQuery(t_bank_code.FBCD_Code);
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

			//¶ 2026/12/07 CC 最後のページも 1 ページの行数まで空行で埋める（医療機関一覧表・会員一覧表（参加医会）と同じ）
			dataCount = outView.Count;
			while (outView.Count % MAX_LINE != 0)
			{
				outView.Add(outView.NewRow());
			}

			ReportFlex.ReportInfo repinfo = new ReportFlex.ReportInfo
												(
													ReportFile,
													ReportProp.CRepKaiinList,
													"会員一覧表（銀行名）", //¶ 2026/12/22 CC 帳票名を入れた（PDF 保存のファイル名の初期値と、印刷のスプール名になる）
													MAX_LINE,
													outView
												);

			repinfo.StartPage += Repinfo_StartPage;
			repinfo.PrintSection += Repinfo_PrintSection;

			//¶ 2026/12/22 CC OP前・OP後サイン。題名の右端。直径 850（約 15mm）
			repinfo.OpSign = new ReportFlexCommon.OpSignInfo(OpSign, SectionTypeEnum.PageHeader, 14579, 90, 850);

			if (repinfo.View.Count == 0)
			{
				//出力するデータがない
				AppMsgBox.Show(AppMsgBoxIndex.NoPrintData);
				return false;
			}

			//直接印刷
			if (isDirect == true)
			{
				repinfo.LoadReport();
				repinfo.Print();
			}
			else
			{
				//プレビュー
				//¶ 2026/12/15 CC C1 の版として bk へ移した。プレビューは、C1 のビューアを持つ古い画面（FormReportPreview）で開く
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportKaiinList が使う画面になったため）
				FormReportPreview frm = new FormReportPreview();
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

		private void Repinfo_StartPage(object sender, ReportFlex.ReportEventArgsEx e)
		{
			C1FlexReport rep = (C1FlexReport)sender;

			//¶ 2026/12/07 CC ほかの帳票と同じく、月・日・時・分を 2 桁にする
			setFieldValue(rep, CRepKaiinList.FFldDate, $"{DateTime.Now.ToString("yyyy/MM/dd HH:mm")} 作成");
			setFieldValue(rep, CRepKaiinList.FFldPage, ReportFlexCommon.GetPageNoText(e.Page, e.View.Count, MAX_LINE)); //¶ 2026/12/23 CC 「-ページ-」から「ページ/総ページ数」に変更
			setFieldValue(rep, CRepKaiinList.FFldCompanyName, AppGlobal.Basic.BAS_Name);
		}

		private void Repinfo_PrintSection(object sender, ReportFlex.ReportEventArgsEx e)
		{
			if (e.Source.Section != SectionTypeEnum.Detail)
			{
				return;
			}

			C1FlexReport rep = (C1FlexReport)sender;
			int index = ( e.Page - 1 ) * MAX_LINE + e.Line;
			DataRow xrow = outView[index].Row;

			//¶ 2026/12/07 CC 空行は、すべての欄を空欄にする（会員コードが「000000」にならないように）
			if (index >= dataCount)
			{
				setFieldValue(rep, CRepKaiinList.FFldCode, "");
				setFieldValue(rep, CRepKaiinList.FFldName, "");
				setBank(rep, CRepKaiinList.FFldGinkouName, CRepKaiinList.FFldShitenName, CRepKaiinList.FFldKozaKbn, CRepKaiinList.FFldKozaNo, CRepKaiinList.FFldKozaName, null, null, null, null, null);
				setBank(rep, CRepKaiinList.FFldGinkouName2, CRepKaiinList.FFldShitenName2, CRepKaiinList.FFldKozaKbn2, CRepKaiinList.FFldKozaNo2, CRepKaiinList.FFldKozaName2, null, null, null, null, null);
				setBank(rep, CRepKaiinList.FFldGinkouName3, CRepKaiinList.FFldShitenName3, CRepKaiinList.FFldKozaKbn3, CRepKaiinList.FFldKozaNo3, CRepKaiinList.FFldKozaName3, null, null, null, null, null);
				return;
			}

			setFieldValue(rep, CRepKaiinList.FFldCode, Cast.String(xrow[t_kaiin.FCD_Kaiin]).PadLeft(6,'0'));;
			setFieldValue(rep, CRepKaiinList.FFldName, xrow[t_kaiin.FKaiin_Name]);

			//¶ 2026/12/03 CC 指定口座①〜③を、1 行ずつ出す（口座が無い行は、空欄にする）
			setBank(rep, CRepKaiinList.FFldGinkouName, CRepKaiinList.FFldShitenName, CRepKaiinList.FFldKozaKbn, CRepKaiinList.FFldKozaNo, CRepKaiinList.FFldKozaName,
				xrow[t_kaiin.FKaiin_BankCode1], xrow[t_kaiin.FKaiin_BankShitenCode1], xrow[t_kaiin.FKaiin_BankKozaType1], xrow[t_kaiin.FKaiin_BankKozaNo1], xrow[t_kaiin.FKaiin_BankKozaName1]);
			setBank(rep, CRepKaiinList.FFldGinkouName2, CRepKaiinList.FFldShitenName2, CRepKaiinList.FFldKozaKbn2, CRepKaiinList.FFldKozaNo2, CRepKaiinList.FFldKozaName2,
				xrow[t_kaiin.FKaiin_BankCode2], xrow[t_kaiin.FKaiin_BankShitenCode2], xrow[t_kaiin.FKaiin_BankKozaType2], xrow[t_kaiin.FKaiin_BankKozaNo2], xrow[t_kaiin.FKaiin_BankKozaName2]);
			setBank(rep, CRepKaiinList.FFldGinkouName3, CRepKaiinList.FFldShitenName3, CRepKaiinList.FFldKozaKbn3, CRepKaiinList.FFldKozaNo3, CRepKaiinList.FFldKozaName3,
				xrow[t_kaiin.FKaiin_BankCode3], xrow[t_kaiin.FKaiin_BankShitenCode3], xrow[t_kaiin.FKaiin_BankKozaType3], xrow[t_kaiin.FKaiin_BankKozaNo3], xrow[t_kaiin.FKaiin_BankKozaName3]);
		}

		/// <summary>
		/// [作成者 CC] 口座 1 つ分の欄に値を入れる（銀行コードが無い口座は、空欄にする）
		/// </summary>
		void setBank(C1FlexReport rep, string fldBank, string fldShiten, string fldKbn, string fldNo, string fldName,
			object bankCode, object shitenCode, object kozaType, object kozaNo, object kozaName)
		{
			string bank = "";
			string shiten = "";
			string kbn = "";
			string no = "";
			string name = "";

			//¶ 2026/12/07 CC 未入力の銀行コードは DB に 0 で入っているので、0 も口座なしとする
			if (bankCode != null && bankCode != DBNull.Value && Cast.String(bankCode).Trim() != "" && Cast.Int(bankCode) != 0)
			{
				//¶ 2026/12/03 CC 銀行名・支店名は、銀行コードの管理（入力の画面と同じもの）から引く
				BankCode bc = AppGlobal.BankCodeMg.GetBankCode(Cast.Int(bankCode));
				bank = $"{Cast.String(bankCode).PadLeft(4, '0')}　{( bc == null ? "" : bc.Name )}".Trim();

				t_bank_code si = AppGlobal.BankCodeMg.GetBankCodeRow(Cast.Int(bankCode), Cast.Int(shitenCode));
				shiten = $"{Cast.String(shitenCode).PadLeft(3, '0')}　{( si == null ? "" : si.BCD_NameShiten )}".Trim();

				int type = Cast.Int(kozaType);
				kbn = enumKbn.DTypeKoza.ContainsKey(type) ? enumKbn.DTypeKoza[type] : "";
				no = Cast.String(kozaNo).PadLeft(7, '0');
				name = Cast.String(kozaName);
			}

			setFieldValue(rep, fldBank, bank);
			setFieldValue(rep, fldShiten, shiten);
			setFieldValue(rep, fldKbn, kbn);
			setFieldValue(rep, fldNo, no);
			setFieldValue(rep, fldName, name);
		}

		/// <summary>
		/// 指定したレポートのフィールドを取得します。
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="name"></param>
		/// <returns></returns>
		TextField getField(C1FlexReport rep, string name)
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
			if (!( rep.Fields[name] is TextField ))
			{
				ErrLog.Assert($"not FlexReport's TextField '{name}'");
				return null;
			}

			return (TextField)rep.Fields[name];
		}

		/// <summary>
		/// レポートのフィールドに値を登録します。
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="value"></param>
		void setFieldValue(C1FlexReport rep, string fldname, object value)
		{
			TextField fld = getField(rep, fldname);

			if (fld != null)
			{
				fld.Text = Cast.String(value);
			}
			else
			{
				ErrLog.WriteLine($"レポートフィールド「{fldname}」は見つかりません。");
			}
		}
	}
}
