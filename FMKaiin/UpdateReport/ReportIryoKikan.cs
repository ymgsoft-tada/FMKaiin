using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ComponentPrint;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
	/// <summary>
	/// 医療機関一覧印刷
	/// tachi
	/// </summary>
	class ReportIryoKikan
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepIryoKikanFilename}";

		private DBView outView;
		private DBView dvKamoku;
		private DBView dvIryokikan_shinryoka;

		private int MAX_LINE = 15;

		/// <summary>
		/// 
		/// </summary>
		public ReportIryoKikan(DBView _outview)
		{
			outView = _outview;
			dvIryokikan_shinryoka = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_iryokikan_shinryoka));
			dvIryokikan_shinryoka.SortQuery(t_iryokikan_shinryoka.FID_Iryokikan);

			dvKamoku = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_shinryoka));
			dvKamoku.SortQuery(t_shinryoka.FID_Shinryoka);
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

			while(outView.Count%MAX_LINE != 0)
			{
				outView.Add(outView.NewRow());
			}

			RepReportInfo repinfo = new RepReportInfo
												(
													ReportFile,
													ReportProp.CRepIryoKikanList,
													//¶ 2026/12/15 CC 印刷ジョブ名に、帳票の名前を入れた（以前は空で、PDF の最初のファイル名が定義の中の英字の名前になっていた）
													"医療機関一覧表",
													MAX_LINE,
													outView
												);

			repinfo.StartPage += Repinfo_StartPage;
			repinfo.PrintSection += Repinfo_PrintSection;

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

		private void Repinfo_StartPage(object sender, RepReportEventArgs e)
		{
			RepReport rep = (RepReport)sender;
			
			//¶ 2026/12/07 CC ほかの帳票と同じく、月・日・時・分を 2 桁にする
			setFieldValue(rep, CRepIryoKikanList.FFldDate, $"{DateTime.Now.ToString("yyyy/MM/dd HH:mm")} 作成");
			setFieldValue(rep, CRepIryoKikanList.FFldPage, ReportCommon.GetPageNoText(e.Page, e.View.Count, MAX_LINE)); //¶ 2026/12/23 CC 「-ページ-」から「ページ/総ページ数」に変更

			setFieldValue(rep, CRepIryoKikanList.FFldCompanyName, AppGlobal.Basic.BAS_Name);
		}

		private void Repinfo_PrintSection(object sender, RepReportEventArgs e)
		{
			if (e.Source.Section != RepSectionType.Detail)
			{
				return;
			}

			RepReport rep = (RepReport)sender;
			DataRow xrow = outView[(e.Page - 1)* MAX_LINE + e.Line].Row;

			setFieldValue(rep, CRepIryoKikanList.FFldShisetsuCode, xrow[t_iryokikan.FIRK_Code]);
			setFieldValue(rep, CRepIryoKikanList.FFldShisetsuName, xrow[t_iryokikan.FIRK_Name]);

			setFieldValue(rep, CRepIryoKikanList.FFldPost, xrow[t_iryokikan.FIRK_Post]);

			//住所
			RepTextField f = (RepTextField)rep.Fields[CRepIryoKikanList.FFldAdd];
			if (Cast.String(xrow[t_iryokikan.FIRK_Addr1]).Length + Cast.String(xrow[t_iryokikan.FIRK_Addr2]).Length > 60)
			{				
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}

			setFieldValue(rep, CRepIryoKikanList.FFldAdd, Cast.String(xrow[t_iryokikan.FIRK_Addr1]) +Environment.NewLine+ Cast.String(xrow[t_iryokikan.FIRK_Addr2]));

			setFieldValue(rep, CRepIryoKikanList.FFldTel, Cast.String(xrow[t_iryokikan.FIRK_Tel1]).Replace("-",""));

			setFieldValue(rep, CRepIryoKikanList.FFldFax, Cast.String(xrow[t_iryokikan.FIRK_Fax1]).Replace("-", ""));

			//退会区分
			string taikai = "";
			switch (xrow[t_iryokikan.FIRK_TaikaiKbn])
			{
				case true:
				taikai = "会員";
				break;

				case false:
				taikai = "退会";
				break;

				default:
				taikai = "";
				break;
			}
			setFieldValue(rep, CRepIryoKikanList.FFldTaikaiKbn, taikai);

			//組ｺｰﾄﾞ
			if(xrow[t_iryokikan.FIRK_KumiCode] == null || Cast.String(xrow[t_iryokikan.FIRK_KumiCode]) == "")
			{
				setFieldValue(rep, CRepIryoKikanList.FFldKumiCode, "");
			}
			else
			{
				setFieldValue(rep, CRepIryoKikanList.FFldKumiCode, Cast.String(xrow[t_iryokikan.FIRK_KumiCode]).PadLeft(2,'0'));
			}

			//診療科目
			string kamoku = "";
			if(Cast.String(xrow[t_iryokikan.FID_Iryokikan]) != "")
			{
				//¶ 2026/12/22 CC チェックの付いた診療科を、診療科コードの順に出す（以前は、登録順の先頭 10 行のうちチェックの付いたもの）
				//¶ 2026/12/31 CC 科目が空の行と、診療科マスタに無い科目の行は出さない（QA-182）
				//¶ 2026/12/31 CC （FindRow は見つからないと先頭の行へ移るので、戻り値を見ないと先頭の科目が出ていた）
				DataRowView[] rows = dvIryokikan_shinryoka.DataView.FindRows(Cast.String(xrow[t_iryokikan.FID_Iryokikan]))
					.Where(x => Cast.Bool(x[t_iryokikan_shinryoka.FChk_Shinryoka]) == true)
					.Where(x => dvKamoku.FindRow(x[t_shinryoka.FID_Shinryoka]) == true)
					.OrderBy(x => shinryokaCode(x[t_shinryoka.FID_Shinryoka])).ToArray();

				for (int i = 0 ; i <= 9 ; i++)
				{

					if (i <= rows.Length - 1)
					{
						if(Cast.Bool(rows[i][t_iryokikan_shinryoka.FChk_Shinryoka]) == true)
						{
							dvKamoku.FindRow(rows[i][t_shinryoka.FID_Shinryoka]);
							kamoku += $"{Cast.String(dvKamoku.CurrentRow[t_shinryoka.FSRK_Code]).PadLeft(2, '0')}　";
						}
					}

					if (kamoku != "" && i == 4)
					{
						kamoku += Environment.NewLine;
					}
				}
			}
			if (kamoku != "")
			{
				setFieldValue(rep, CRepIryoKikanList.FFldKamoku0, kamoku);
			}
			else
			{
				setFieldValue(rep, CRepIryoKikanList.FFldKamoku0, "");
			}
		}

		//¶ 2026/12/22 CC 並べ替え用。診療科のコード（診療科マスタに無ければ最後）
		int shinryokaCode(object id)
		{
			if (dvKamoku.FindRow(id) == false)
			{
				return int.MaxValue;
			}
			return Cast.Int(dvKamoku.CurrentRow[t_shinryoka.FSRK_Code]);
		}

		/// <summary>
		/// 指定したレポートのフィールドを取得します。
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="name"></param>
		/// <returns></returns>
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

		/// <summary>
		/// レポートのフィールドに値を登録します。
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="value"></param>
		void setFieldValue(RepReport rep, string fldname, object value)
		{
			RepTextField fld = getField(rep, fldname);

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
