using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using C1.Win.C1Document;
using C1.Win.FlexReport;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
	/// <summary>
	/// 医療機関情報印刷
	/// tachi
	/// </summary>
	class ReportFlexIryoKikanJoho
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepIryoKikanFilename}";

		private DBView outView;
		private DBView dvIryokikan_shinryoka;
		private DBView dvKamoku;
		private DBView dvKumi;
		private DBView dvKaisetsuShutai;
		private DBView dvTantosha;

		/// <summary>OP前・OP後サイン（右上の赤い丸囲みの文字）。初期値は「出さない」</summary>
		public ReportFlexCommon.eOpSign OpSign { get; set; }

		private int MAX_LINE = 1;
		private string FldKamoku = "F_Kamoku";

		/// <summary>
		/// 
		/// </summary>
		public ReportFlexIryoKikanJoho(DBView _outview)
		{
			outView = _outview;
			dvIryokikan_shinryoka = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_iryokikan_shinryoka));
			dvIryokikan_shinryoka.SortQuery(t_iryokikan_shinryoka.FID_Iryokikan);

			dvKamoku = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_shinryoka));
			dvKamoku.SortQuery(t_shinryoka.FID_Shinryoka);

			dvKumi = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kumicd));
			dvKumi.SortQuery(t_kumicd.FID_KumiCode);

			dvKaisetsuShutai = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaisetsushutai));
			dvKaisetsuShutai.SortQuery(t_kaisetsushutai.FID_Kaisetsushutai);

			dvTantosha = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_tantosha));
			dvTantosha.SortQuery(t_tantosha.FID_Tanto);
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

			ReportFlex.ReportInfo repinfo = new ReportFlex.ReportInfo
												(
													ReportFile,
													ReportProp.CRepIryoKikan,
													"医療機関情報", //¶ 2026/12/22 CC 帳票名を入れた（PDF 保存のファイル名の初期値と、印刷のスプール名になる）
													MAX_LINE,
													outView
												);

			repinfo.StartPage += Repinfo_StartPage;
			repinfo.PrintSection += Repinfo_PrintSection;

			//¶ 2026/12/22 CC OP前・OP後サイン。題名の右端。直径 850（約 15mm）。ページヘッダーの高さ（876）に収める
			repinfo.OpSign = new ReportFlexCommon.OpSignInfo(OpSign, SectionTypeEnum.PageHeader, 9700, 0, 850);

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
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportIryoKikanJoho が使う画面になったため）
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
			DataRow xrow = outView[( e.Page - 1 ) * MAX_LINE + e.Line].Row;

			//¶ 2026/12/03 CC 「最終更新日」には、その医療機関の最終更新日を出す（それまでは、印刷した日時を出していた）。
			//¶ 2026/12/03 CC 表示は、基本情報の日付表示（和暦・西暦）に従う
			object lastUpdate = xrow[t_iryokikan.FLastUpdate];
			setFieldValue(rep, CRepIryoKikan.FF_Date, ( lastUpdate == null || lastUpdate == DBNull.Value ) ? "" : AppSDate.GetDate(Cast.DateTime(lastUpdate)));
			
			//担当者
			//¶ 2026/12/22 CC 最終更新者が空、または担当者マスターに無いときは空欄にする
			//¶ 2026/12/22 CC （FindRow は見つからないと先頭の行へ移るので、戻り値を見ないと先頭の担当者（SU）の名前が出ていた）
			string lastUser = "";
			if (dvTantosha.FindRow(xrow[t_iryokikan.FLastUpdateUser]) == true)
			{
				lastUser = $"{dvTantosha.CurrentRow[t_tantosha.FTNT_Name]}";
			}
			setFieldValue(rep, CRepIryoKikan.FF_LastUpdate, lastUser);
		}

		private void Repinfo_PrintSection(object sender, ReportFlex.ReportEventArgsEx e)
		{
			if (e.Source.Section != SectionTypeEnum.Detail)
			{
				return;
			}

			C1FlexReport rep = (C1FlexReport)sender;
			DataRow xrow = outView[( e.Page - 1 ) * MAX_LINE + e.Line].Row;

			setFieldValue(rep, CRepIryoKikan.FF_Code, xrow[t_iryokikan.FIRK_Code]);
			setFieldValue(rep, CRepIryoKikan.FF_Name, xrow[t_iryokikan.FIRK_Name]);
			setFieldValue(rep, CRepIryoKikan.FF_Kana, xrow[t_iryokikan.FIRK_Kana]);

			setFieldValue(rep, CRepIryoKikan.FF_Tsusho, xrow[t_iryokikan.FIRK_Tsusho]);
			setFieldValue(rep, CRepIryoKikan.FF_TsushoKana, xrow[t_iryokikan.FIRK_TsushoKana]);

			setFieldValue(rep, CRepIryoKikan.FF_Post, xrow[t_iryokikan.FIRK_Post]);
			setFieldValue(rep, CRepIryoKikan.FF_Add0, xrow[t_iryokikan.FIRK_Addr1]);
			setFieldValue(rep, CRepIryoKikan.FF_Add2, xrow[t_iryokikan.FIRK_Addr2]);

			setFieldValue(rep, CRepIryoKikan.FF_Tel, xrow[t_iryokikan.FIRK_Tel1]);
			setFieldValue(rep, CRepIryoKikan.FF_Fax, xrow[t_iryokikan.FIRK_Fax1]);

			//開設主体
			dvKaisetsuShutai.FindRow(xrow[t_iryokikan.FIRK_KaisetsuShutai]);
			setFieldValue(rep, CRepIryoKikan.FF_Kaisetsu, dvKaisetsuShutai.CurrentRow[t_kaisetsushutai.FKST_Name]);

			//病床有無
			string umu = Cast.Bool(xrow[t_iryokikan.FIRK_ByoshoUmu])?"有":"無";
			setFieldValue(rep, CRepIryoKikan.FF_ByoshoUmu, umu);

			setFieldValue(rep, CRepIryoKikan.FF_Count, xrow[t_iryokikan.FIRK_Kyoka]);

			//併設施設
			if(Cast.Bool(xrow[t_iryokikan.FIRK_Kaigo]) == true)
			{
				setFieldValue(rep, CRepIryoKikan.FF_Heisetsu, "介護施設");
			}
			else
			{
				setFieldValue(rep, CRepIryoKikan.FF_Heisetsu, xrow[t_iryokikan.FIRK_Memo]);
			}
			
			//組ｺｰﾄﾞ
			dvKumi.FindRow(xrow[t_iryokikan.FIRK_KumiCode]);
			setFieldValue(rep, CRepIryoKikan.FF_Kumimei, $"{Cast.String(xrow[t_iryokikan.FIRK_KumiCode]).PadLeft(2, '0')}　{dvKumi.CurrentRow[t_kumicd.FKMC_Name]}");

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
			setFieldValue(rep, CRepIryoKikan.FF_Taikai, taikai);

			//診療科目
			if (Cast.String(xrow[t_iryokikan.FID_Iryokikan]) != "")
			{
				//¶ 2026/12/22 CC 診療科コードの順に出す（以前は登録順）
				DataRowView[] rows = dvIryokikan_shinryoka.DataView.FindRows(Cast.String(xrow[t_iryokikan.FID_Iryokikan]))
					.OrderBy(x => shinryokaCode(x[t_shinryoka.FID_Shinryoka])).ToArray();

				for (int i = 0 ; i <= 9 ; i++)
				{

					if (i <= rows.Length - 1)
					{
						dvKamoku.FindRow(rows[i][t_shinryoka.FID_Shinryoka]);

						string kamoku = $"{Cast.String(dvKamoku.CurrentRow[t_shinryoka.FSRK_Code]).PadLeft(2, '0')}　{dvKamoku.CurrentRow[t_shinryoka.FSRK_Name]}";

						if(Cast.Bool(rows[i][t_iryokikan_shinryoka.FChk_Shinryoka]) == true)
						kamoku += " *";

						setFieldValue(rep, FldKamoku + i, kamoku);
					}
					else
					{
						setFieldValue(rep, FldKamoku + i, "");
					}
				}
			}
			else
			{
				for (int i = 0 ; i <= 9 ; i++)
				{
					setFieldValue(rep, FldKamoku + i, "");
				}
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
		/// [作成者 CC]
		/// フィールドの文字が、設計したフォントの大きさのままでは、欄に収まらないかどうかを調べる。
		/// 折り返さない欄（WordWrap が false）は幅で、折り返す欄は、折り返した後の高さで判定する。
		/// </summary>
		bool isOverflow(TextField fld)
		{
			string text = fld.Text;
			if (string.IsNullOrEmpty(text) == true)
			{
				return false;
			}

			//¶ 2026/12/03 CC 欄の内側の大きさ（twip）を、ポイントに直す（1 ポイント = 20 twip）
			float width = (float)( ( fld.Width - fld.MarginLeft - fld.MarginRight ) / 20.0 );
			float height = (float)( ( fld.Height - fld.MarginTop - fld.MarginBottom ) / 20.0 );
			if (width <= 0 || height <= 0)
			{
				return false;
			}

			//¶ 2026/12/03 CC 測った大きさと、実際の印字の差を見込んで、少し余裕を取る
			const float Allowance = 1.05f;

			using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(1, 1))
			using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
			using (System.Drawing.Font font = new System.Drawing.Font(fld.Font.Name, (float)fld.Font.Size, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point))
			using (System.Drawing.StringFormat format = new System.Drawing.StringFormat(System.Drawing.StringFormat.GenericTypographic))
			{
				g.PageUnit = System.Drawing.GraphicsUnit.Point;
				format.FormatFlags |= System.Drawing.StringFormatFlags.MeasureTrailingSpaces;

				if (fld.WordWrap == false)
				{
					format.FormatFlags |= System.Drawing.StringFormatFlags.NoWrap;
					System.Drawing.SizeF size = g.MeasureString(text, font, new System.Drawing.PointF(0, 0), format);
					return ( size.Width * Allowance > width );
				}
				else
				{
					System.Drawing.SizeF size = g.MeasureString(text, font, new System.Drawing.SizeF(width / Allowance, 100000f), format);
					return ( size.Height * Allowance > height );
				}
			}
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

				//¶ 2026/12/03 CC 文字が欄に収まらないときだけ、文字を縮める（会員情報の帳票と同じ処理）。
				//¶ 2026/12/03 CC TextFitMode.AutoFontSize は、収まる文字も欄いっぱいまで拡大するので、収まるときは None に戻す
				fld.TextFitMode = isOverflow(fld) ? TextFitMode.AutoFontSize : TextFitMode.None;
			}
			else
			{
				ErrLog.WriteLine($"レポートフィールド「{fldname}」は見つかりません。");
			}
		}
	}
}
