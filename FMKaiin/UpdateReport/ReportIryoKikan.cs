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

		//¶ 2027/01/01 CC 住所のフォントの大きさと、段ごとに縮めるときの下限（ポイント）（QA-116）
		private const double AddFontSize = 8.25;
		private const double AddFontMin = 5;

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
			setAddress(rep, Cast.String(xrow[t_iryokikan.FIRK_Addr1]), Cast.String(xrow[t_iryokikan.FIRK_Addr2]));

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

		//¶ 2027/01/01 CC 追加（QA-116）
		/// <summary>
		/// 住所を出す。上下の 2 段があるときは、1 行の欄 2 つ（FldAdd1・FldAdd2）に分けて、幅に入らない段だけを縮める。
		/// 上の段だけのときは、2 段分の高さの欄（FldAdd）の縦の中央に出し、幅に入らなければ折り返す。
		/// </summary>
		/// <remarks>
		/// 以前は、2 段を改行でつないで FldAdd に出していたので、幅を超えた段が折り返し、下の段の終わりが欄の下で切れていた。
		/// FldAdd1・FldAdd2 の縦の位置は、FldAdd に 2 行を出したときの、1 行目と 2 行目の位置に合わせてある。
		/// </remarks>
		void setAddress(RepReport rep, string addr1, string addr2)
		{
			bool isTwo = ( addr2 != "" );

			setFieldValue(rep, CRepIryoKikanList.FFldAdd, isTwo ? "" : addr1);
			setFieldValue(rep, CRepIryoKikanList.FFldAdd1, isTwo ? addr1 : "");
			setFieldValue(rep, CRepIryoKikanList.FFldAdd2, addr2);

			//フォントの大きさは前の行の値を持ち越すので、どの欄も、行ごとに決め直す
			getField(rep, CRepIryoKikanList.FFldAdd).Font.Size = ( addr1.Length > 60 ) ? 6 : AddFontSize;
			fitAddressFont(getField(rep, CRepIryoKikanList.FFldAdd1));
			fitAddressFont(getField(rep, CRepIryoKikanList.FFldAdd2));
		}

		//¶ 2027/01/01 CC 追加（QA-116）
		/// <summary>
		/// 1 行の欄の文字が幅に入らないときだけ、フォントを小さくして収める。
		/// 下限の大きさでも入らない分は、帳票の部品が、横に縮めるか、末尾を「…」にする（RepTextField.ShrinkTextToFit）。
		/// </summary>
		void fitAddressFont(RepTextField fld)
		{
			//欄の内側の幅（twip）を、ポイントに直す（1 ポイント = 20 twip）
			double width = ( fld.Width - fld.MarginLeft - fld.MarginRight ) / 20.0;
			//フォントの大きさを 1 としたときの、文字の幅
			double textWidth = RepFontMetrics.Get(fld.Font.DrawName, fld.Font.Bold, fld.Font.Italic).MeasureWidth(fld.Text.TrimEnd());

			fld.Font.Size = ( textWidth * AddFontSize <= width ) ? AddFontSize : Math.Max(AddFontMin, width / textWidth);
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
