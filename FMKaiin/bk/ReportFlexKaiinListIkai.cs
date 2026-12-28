using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using C1.Win.C1Document;
using C1.Win.FlexReport;
using ComponentDB;
using ComponentDebug;
using ComponentIO;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 会員一覧表（参加医会）印刷
	/// 会員ごとに、登録されている会費（医師会の会費と、参加医会の会費）を、1 行に 1 つずつ出す。
	/// </summary>
	class ReportFlexKaiinListIkai
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepKaiinJohoFilename}";

		//¶ 2026/12/03 CC 1 ページの行数（レポート定義の、明細 1 行の高さ 195 に合わせた値）
		//¶ 2026/12/15 CC 68 → 70。レポート定義には 1 ページに 70 行入り、印刷と PDF は 70 行ずつで出ていた。68 のままだと、印刷と PDF で、ページの変わり目の 2 行が次のページにも出て、その分、最後の行が出なかった（プレビューは 68 行ずつで正しく出ていた）
		private int MAX_LINE = 70;

		//¶ 2026/12/03 CC 出力用のテーブルの項目
		const string F_Code = "Code";
		const string F_Name = "Name";
		const string F_KaihiCode = "KaihiCode";
		const string F_KaihiName = "KaihiName";

		private DBView outView;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="kaiins">出力する会員（t_kaiin の行。出力する順）</param>
		public ReportFlexKaiinListIkai(IEnumerable<DataRow> kaiins)
		{
			outView = new DBView(createTable(kaiins));
		}

		/// <summary>
		/// 出力用のテーブルを作る（1 行に、会費 1 つ。会員コードと氏名は、会員の先頭の行だけに入れる）
		/// </summary>
		DataTable createTable(IEnumerable<DataRow> kaiins)
		{
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Code, typeof(string));
			dt.Columns.Add(F_Name, typeof(string));
			dt.Columns.Add(F_KaihiCode, typeof(string));
			dt.Columns.Add(F_KaihiName, typeof(string));

			DataTable dtKaiinKaihi = AppGlobal.DB.GetFillTable(TableProp.t_kaiin_kaihi);
			DataTable dtKaihi = AppGlobal.DB.GetFillTable(TableProp.t_kaihi);

			//¶ 2026/12/03 CC 会費の ID から、コードと名称を引けるようにしておく
			Dictionary<int, DataRow> kaihis = new Dictionary<int, DataRow>();
			foreach (DataRow row in dtKaihi.Rows)
			{
				if (row.RowState == DataRowState.Deleted)
				{
					continue;
				}
				kaihis[Cast.Int(row[t_kaihi.FID_Kaihi])] = row;
			}

			int c = 0;
			foreach (DataRow kaiin in kaiins)
			{
				string code = Cast.String(kaiin[t_kaiin.FCD_Kaiin]).PadLeft(6, '0');
				string name = Cast.String(kaiin[t_kaiin.FKaiin_Name]);

				//¶ 2026/12/03 CC この会員の会費を、会費コードの順に並べる
				List<DataRow> rows = new List<DataRow>();
				foreach (DataRow row in dtKaiinKaihi.Select($"{t_kaiin_kaihi.FID_Kaiin} = {Cast.Int(kaiin[t_kaiin.FID_Kaiin])}"))
				{
					int id = Cast.Int(row[t_kaiin_kaihi.FID_Kaihi]);
					if (kaihis.ContainsKey(id) == true)
					{
						rows.Add(kaihis[id]);
					}
				}
				rows = rows.OrderBy(x => Cast.Int(x[t_kaihi.FCD_Kaihi])).ToList();

				if (rows.Count == 0)
				{
					//¶ 2026/12/03 CC 会費の登録が無い会員は、会員コードと氏名だけの行を出す
					dt.Rows.Add(code, name, "", "");
					c++;
					continue;
				}

				for (int i = 0; i < rows.Count; i++)
				{
					if(c%MAX_LINE == 0)
					{
						dt.Rows.Add(code, name, Cast.String(rows[i][t_kaihi.FCD_Kaihi]), Cast.String(rows[i][t_kaihi.FKaihi_Name]));
						c++;
					}
					else
					{
						dt.Rows.Add(i == 0 ? code : "", i == 0 ? name : "", Cast.String(rows[i][t_kaihi.FCD_Kaihi]), Cast.String(rows[i][t_kaihi.FKaihi_Name]));
						c++;
					}
				}
			}

			return dt;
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

			if (outView.Count == 0)
			{
				//¶ 2026/12/03 CC 出力するデータがない
				AppMsgBox.Show(AppMsgBoxIndex.NoPrintData);
				return false;
			}

			//¶ 2026/12/03 CC 最後のページも、枠を下まで出すために、空の行で 1 ページの行数にそろえる（医療機関一覧表と同じ）
			while (outView.Count % MAX_LINE != 0)
			{
				outView.Add(outView.NewRow());
			}

			ReportFlex.ReportInfo repinfo = new ReportFlex.ReportInfo
												(
													ReportFile,
													ReportProp.CRepKaiinListIkai,
													"会員一覧表（参加医会）", //¶ 2026/12/22 CC 帳票名を入れた（PDF 保存のファイル名の初期値と、印刷のスプール名になる）
													MAX_LINE,
													outView
												);

			repinfo.StartPage += Repinfo_StartPage;
			repinfo.PrintSection += Repinfo_PrintSection;

			//¶ 2026/12/03 CC 直接印刷
			if (isDirect == true)
			{
				repinfo.LoadReport();
				repinfo.Print();
			}
			else
			{
				//¶ 2026/12/03 CC プレビュー
				//¶ 2026/12/15 CC C1 の版として bk へ移した。プレビューは、C1 のビューアを持つ古い画面（FormReportPreview）で開く
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportKaiinListIkai が使う画面になったため）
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

			setFieldValue(rep, CRepKaiinListIkai.FFldDate, $"{DateTime.Now:yyyy/MM/dd HH:mm} 作成");
			setFieldValue(rep, CRepKaiinListIkai.FFldPage, ReportFlexCommon.GetPageNoText(e.Page, e.View.Count, MAX_LINE)); //¶ 2026/12/23 CC 「-ページ-」から「ページ/総ページ数」に変更
			setFieldValue(rep, CRepKaiinListIkai.FFldTitle2, AppGlobal.Basic.BAS_Name);
		}

		private void Repinfo_PrintSection(object sender, ReportFlex.ReportEventArgsEx e)
		{
			if (e.Source.Section != SectionTypeEnum.Detail)
			{
				return;
			}

			C1FlexReport rep = (C1FlexReport)sender;
			DataRow xrow = outView[( e.Page - 1 ) * MAX_LINE + e.Line].Row;

			setFieldValue(rep, CRepKaiinListIkai.FFldCode, xrow[F_Code]);
			setFieldValue(rep, CRepKaiinListIkai.FFldName, xrow[F_Name]);
			setFieldValue(rep, CRepKaiinListIkai.FFldKaihiCode, xrow[F_KaihiCode]);
			setFieldValue(rep, CRepKaiinListIkai.FFldKaihiName, xrow[F_KaihiName]);
			setFieldValue(rep, CRepKaiinListIkai.FFldBiko, "");
		}

		/// <summary>
		/// 指定したレポートのフィールドを取得します。
		/// </summary>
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
		void setFieldValue(C1FlexReport rep, string fldname, object value)
		{
			TextField fld = getField(rep, fldname);

			if (fld != null)
			{
				fld.Text = Cast.String(value);

				//¶ 2026/12/03 CC 文字が欄に収まらないときだけ、文字を縮める。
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
