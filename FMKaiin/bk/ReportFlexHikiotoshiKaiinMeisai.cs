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
	/// 会員別引落明細表 tachi
	/// </summary>
	class ReportFlexHikiotoshiKaiinMeisai
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepHikiotoshiFilename}";

		private int LINE_MAX_PAGE = 73;

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYMFrom
		{
			get; set;
		} // 呼出し時にセットしておく

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYMTo
		{
			get; set;
		} // 呼出し時にセットしておく

		/// <summary>出力するビュー</summary>
		public DBView OutView
		{
			get; private set;
		}

		// 出力用DataTableのカラム
		const string F_ID_Kaiin = "F_ID_Kaiin";
		const string F_CD_Kaiin = "F_CD_Kaiin";
		const string F_Kaiin_Name = "F_Kaiin_Name";
		const string F_DateYMHiki = "F_DateYMHiki";
		const string F_Date = "F_Date";
		const string F_costHiki = "F_costHiki";
		const string F_CD_Ikai = "F_CD_Ikai";
		const string F_Ikai_Name = "F_Ikai_Name";
		const string F_RowType = "F_RowType";
		const string F_Line = "F_Line";

		private string name;
		private string cd;
		private string yd;

		//¶ 2026/12/23 CC 見出しの対象年月の欄の名前。レイアウト（Hikiotoshi.flxr の 11_HikiotoshiKaiinMeisai）に足した欄。
		//¶ 2026/12/23 CC XRep_Hikiotoshi.cs（自動生成）を作り直すと CRep11_HikiotoshiKaiinMeisai.FFldDateYear ができるので、そのときは置き換えられる
		const string FldDateYear = "FldDateYear";

		/// <summary>見出しに出す対象年月（CreateView で作る）</summary>
		string taishoYMText = "";


		//¶ 2026/12/15 CC 使われていないフィールド（総件数 rowCount、金額総合計 costTotal、会員ごと最大ページ数 maxPage、dvKaihi）を削除した（ビルドの警告 CS0414・CS0169）

		DBView dvHikiotoshi;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportFlexHikiotoshiKaiinMeisai()
		{
		}

		/// <summary>
		/// 出力用ビュー作成
		/// <param name="fromId">出力対象会費From</param>
		/// <param name="toId">出力対象会費To</param>
		/// <param name="fromCost">出力対象金額From</param>
		/// <param name="toCost">出力対象金額To</param>
		/// </summary>
		public void CreateView(object fromId = null, object toId = null, object fromCost = null, object toCost = null)
		{
			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_ID_Kaiin, typeof(int));
			dt.Columns.Add(F_CD_Kaiin, typeof(int));

			dt.Columns.Add(F_Kaiin_Name, typeof(string));
			dt.Columns.Add(F_DateYMHiki, typeof(string));
			dt.Columns.Add(F_Date, typeof(string));
			dt.Columns.Add(F_costHiki, typeof(string));

			dt.Columns.Add(F_CD_Ikai, typeof(int));
			dt.Columns.Add(F_Ikai_Name, typeof(string));

			dt.Columns.Add(F_RowType, typeof(int));
			dt.Columns.Add(F_Line, typeof(int));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaiin},{F_RowType},{F_CD_Ikai}");

			if(SelectedDateYMFrom > SelectedDateYMTo)
			{
				DateTime f = AppSDate.ParseDateFirstDay(SelectedDateYMTo);
				DateTime t = AppSDate.ParseDateLastDay(SelectedDateYMFrom);
				SelectedDateYMFrom = f;
				SelectedDateYMTo = t;
			}

			//¶ 2026/12/23 CC 見出しに出す対象年月（単月は「2026年12月」、複数月は「2026年10月 ～ 2026年12月」。ほかの引落の帳票と同じ書式）
			taishoYMText = $"対象年月：{AppSDate.GetYearMonthSeireki(SelectedDateYMFrom)}";
			if (SelectedDateYMFrom.Year != SelectedDateYMTo.Year || SelectedDateYMFrom.Month != SelectedDateYMTo.Month)
			{
				taishoYMText += $" ～ {AppSDate.GetYearMonthSeireki(SelectedDateYMTo)}";
			}

			string where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} >= #{SelectedDateYMFrom}#";

			if (SelectedDateYMTo != null)
			{
				where_hikiotoshi +=	$" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} <= #{SelectedDateYMTo}#"; // 対象年月
			}

			// 抽出条件:金額
			decimal fromCt = Cast.Decimal(fromCost);
			decimal toCt = Cast.Decimal(toCost);

			// コードの指定が降順の場合の対応
			if (fromCost != null && toCost != null && fromCt > toCt)
			{
				decimal ct = fromCt;
				fromCt = toCt;
				toCt = ct;
			}

			if (fromCt != 0)
				where_hikiotoshi += $" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Cost} >= {fromCt}";
			if (toCt != 0)
				where_hikiotoshi += $" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Cost} <= {toCt}";

			// 条件:会費マスタ
			Kaiin fromKkaiin = AppGlobal.Kaiins.Get(Cast.Int(fromId));
			Kaiin toKaiin = AppGlobal.Kaiins.Get(Cast.Int(toId));

			// コードの指定が降順の場合の対応
			//¶ 2026/12/22 CC 会員の範囲は、ID ではなく会員コードで比べる（画面に出ているのはコード）。引落テーブルには ID しか無いので、読み込んだ後に絞る
			if (fromKkaiin != null && toKaiin != null && fromKkaiin.CD > toKaiin.CD)
			{
				Kaiin kh = fromKkaiin;
				fromKkaiin = toKaiin;
				toKaiin = kh;
			}

			dvHikiotoshi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_hikiotoshi} WHERE {where_hikiotoshi}"));
			dvHikiotoshi.SortQuery($"{t_hikiotoshi.FID_Kaiin},{t_hikiotoshi.FHiki_DateYM},{t_hikiotoshi.FID_Kaihi} ");

			DBView dvKaiin = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_kaiin));
			dvKaiin.SortQuery(t_kaiin.FID_Kaiin);
			DBView dvIkai = new DBView(AppGlobal.DB.GetFillTable(TableProp.t_ishikai));
			dvIkai.SortQuery(t_ishikai.FID_Ishikai);

			int id_kaiin = 0;
			DateTime ymPrev = DateTime.MinValue; //¶ 2026/12/23 CC 直前の行の引落年月（月だけでなく、年も比べる）
			decimal monthcost = 0;
			decimal totalCost = 0;
			int line = 0;
			decimal allTotal = 0;

			//¶ 2026/12/22 CC 会員の範囲（コード）で絞り、会員コード → 会費コードの順に並べる（以前は会員 ID → 会費 ID の順）
			//¶ 2026/12/23 CC 複数月のときは、会員の中を 年月 → 会費コードの順にする（月が変わるたびに【月計】を足すため）
			List<DataRow> hikiRows = new List<DataRow>();
			for (int i = 0; i < dvHikiotoshi.Count; i++)
			{
				DataRow hrow = dvHikiotoshi[i].Row;
				Kaiin hkn = AppGlobal.Kaiins.Get(Cast.Int(hrow[t_hikiotoshi.FID_Kaiin]));

				if (hkn != null)
				{
					if (fromKkaiin != null && hkn.CD < fromKkaiin.CD)
					{
						continue;
					}
					if (toKaiin != null && hkn.CD > toKaiin.CD)
					{
						continue;
					}
				}

				hikiRows.Add(hrow);
			}
			hikiRows = hikiRows
				.OrderBy(x => sortKaiinCode(x))
				.ThenBy(x => Cast.Int(x[t_hikiotoshi.FID_Kaiin]))
				.ThenBy(x => Cast.DateTime(x[t_hikiotoshi.FHiki_DateYM]))
				.ThenBy(x => sortKaihiCode(x))
				.ToList();

			// 対象年月に引落データあり
			if (hikiRows.Count > 0)
			{
				for(int i = 0; i < hikiRows.Count;i++)
				{
					DataRow xrow = hikiRows[i];
					DataRow nrow = dv.NewRow();
					Kaiin kn = AppGlobal.Kaiins.Get(Cast.Int(xrow[t_hikiotoshi.FID_Kaiin]));
					Kaihi kih = AppGlobal.Kaihis.Get(Cast.Int(xrow[t_hikiotoshi.FID_Kaihi]));


					//¶ 2026/12/23 CC 【月計】は、会員が変わったときと、同じ会員で年月が変わったときに足す
					//¶ 2026/12/23 CC （以前は、複数月で会員が変わっても月が同じだと【月計】が出ず、金額が次の会員へ持ち越されていた。月だけを比べていたので、年も比べる）
					DateTime ym = Cast.DateTime(xrow[t_hikiotoshi.FHiki_DateYM]);
					bool kaiinChanged = id_kaiin != 0 && id_kaiin != kn.ID;
					bool monthChanged = id_kaiin != 0 && (ym.Year != ymPrev.Year || ym.Month != ymPrev.Month);

					if(kaiinChanged == true || monthChanged == true)
					{
						DataRow trow = dv.NewRow();

						trow[F_ID_Kaiin] = id_kaiin;
						trow[F_CD_Kaiin] = kn.CD;

						trow[F_Ikai_Name] = "【月計】";

						trow[F_costHiki] = monthcost;

						trow[F_RowType] = 1;

						line++;
						trow[F_Line] = line;

						monthcost = 0;

						dv.Add(trow);
					}

					if(kaiinChanged == true)
					{
						DataRow trow2 = dv.NewRow();

						trow2[F_ID_Kaiin] = id_kaiin;
						trow2[F_CD_Kaiin] = kn.CD;

						trow2[F_Ikai_Name] = "【会員計】";

						trow2[F_costHiki] = totalCost;

						trow2[F_RowType] = 2;

						line++;
						trow2[F_Line] = line;

						//id_kaiin = kn.ID;
						totalCost = 0;

						dv.Add(trow2);
					}

					nrow[F_ID_Kaiin] = kn.ID;
					nrow[F_CD_Kaiin] = kn.CD;
					nrow[F_Kaiin_Name] = kn.XRow.Kaiin_Name;

					nrow[F_DateYMHiki] = xrow[t_hikiotoshi.FHiki_DateYM];
					nrow[F_Date] = xrow[t_hikiotoshi.FHiki_DateYM];
					nrow[F_costHiki] = xrow[t_hikiotoshi.FHiki_Cost];
					monthcost += Cast.Decimal(xrow[t_hikiotoshi.FHiki_Cost]);
					totalCost += Cast.Decimal(xrow[t_hikiotoshi.FHiki_Cost]);
					allTotal += Cast.Decimal(xrow[t_hikiotoshi.FHiki_Cost]);

					nrow[F_CD_Ikai] = kih.CD;
					nrow[F_Ikai_Name] = kih.XRow.Kaihi_Name_Null;
					nrow[F_RowType] = 0;
					line++;
					nrow[F_Line] = line;

					if (id_kaiin == kn.ID)
					{
						nrow[F_CD_Kaiin] = 0;
						nrow[F_Kaiin_Name] = "";
						nrow[F_DateYMHiki] = "";
						nrow[F_Date] = xrow[t_hikiotoshi.FHiki_DateYM];

						//次頁の先頭は名前を表示する。(計行は表示しない)
						if ((line-1) % (LINE_MAX_PAGE) == 0)
						{
							nrow[F_Kaiin_Name] = kn.XRow.Kaiin_Name;
							nrow[F_CD_Kaiin] = kn.CD;
							nrow[F_DateYMHiki] = xrow[t_hikiotoshi.FHiki_DateYM];
						}
					}

					dv.Add(nrow);

					id_kaiin = kn.ID;
					ymPrev = ym;
				}
			}
			else
			{
				//¶ 2026/12/07 CC 引落データが 0 件なら、合計行も空行も足さずに空のビューを返す（ReportExec で「出力するデータがありません。」を出す。ほかの引落の帳票と同じ）
				OutView = dv;
				return;
			}

			DataRow trow3 = dv.NewRow();
			DataRow trow4 = dv.NewRow();

			trow3[F_ID_Kaiin] = id_kaiin;
			trow4[F_ID_Kaiin] = id_kaiin;

			trow3[F_Ikai_Name] = "【月計】";
			trow4[F_Ikai_Name] = "【会員計】";

			trow3[F_costHiki] = monthcost;
			trow4[F_costHiki] = totalCost;

			trow3[F_RowType] = 1;
			trow4[F_RowType] = 2;

			line++;
			trow3[F_Line] = line;
			line++;
			trow4[F_Line] = line;

			dv.Add(trow3);
			dv.Add(trow4);

			DataRow allTotalrow = dv.NewRow();
			allTotalrow[F_Ikai_Name] = "【総合計】";
			allTotalrow[F_costHiki] = allTotal;
			allTotalrow[F_RowType] = 3;
			line++;
			allTotalrow[F_Line] = line;
			dv.Add(allTotalrow);
			dv.SortQuery(F_Line);

			//月替わりの行に年月日を入れる
			bool monthflag = false;
			for(int i = 0; i < dv.Count; i++)
			{
				DataRow xrow = dv[i].Row;

				if(Cast.Int(xrow[F_RowType]) == 1)
				{
					monthflag =true;
				}

				if(monthflag == true && Cast.Int(xrow[F_RowType]) == 0)
				{					
					xrow[F_DateYMHiki] = xrow[F_Date];

					monthflag = false;
				}
			}

			while (dv.Count%LINE_MAX_PAGE != 0)
			{
				DataRow nrow = dv.NewRow();

				nrow[F_ID_Kaiin] = 9999999;
				nrow[F_RowType] = 4;

				nrow[F_Line] = line++;

				dv.Add(nrow);
			}

			OutView = dv;
			OutView.SortQuery(F_Line);
		}

		//¶ 2026/12/22 CC 並べ替え用。引落の行の会員コード（会員マスタに無ければ最後）
		int sortKaiinCode(DataRow hrow)
		{
			Kaiin kn = AppGlobal.Kaiins.Get(Cast.Int(hrow[t_hikiotoshi.FID_Kaiin]));
			return kn == null ? int.MaxValue : kn.CD;
		}

		//¶ 2026/12/22 CC 並べ替え用。引落の行の会費コード（会費マスタに無ければ最後）
		int sortKaihiCode(DataRow hrow)
		{
			Kaihi kih = AppGlobal.Kaihis.Get(Cast.Int(hrow[t_hikiotoshi.FID_Kaihi]));
			return kih == null ? int.MaxValue : kih.CD;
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
													ReportProp.CRep11_HikiotoshiKaiinMeisai,
													"会員別引落明細表",
													LINE_MAX_PAGE,
													OutView
												);

			repinfo.StartPage += Repinfo_StartPage;
			repinfo.PrintSection += Repinfo_PrintSection;
			repinfo.EndPage += Repinfo_EndPage;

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
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportHikiotoshiKaiinMeisai が使う画面になったため）
				FormReportPreview frm = new FormReportPreview(); //¶ 2026/12/04 CC 新しいプレビュー画面にした（ほかの帳票と同じ）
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

		private void Repinfo_EndPage(object sender, ReportFlex.ReportEventArgsEx e)
		{
		}

		/// <summary>
		/// ページ作成
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Repinfo_StartPage(object sender, ReportFlex.ReportEventArgsEx e)
		{
			C1FlexReport rep = (C1FlexReport)sender;

			int lineNo = ( e.Page - 1 ) * LINE_MAX_PAGE + e.Line;
			DataRow row = OutView[lineNo].Row;

			// 作成日時
			setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldDate, $"{DateTime.Now:yyyy/MM/dd HH:mm} 作成");

			// ページ番号
			setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldPage, ReportFlexCommon.GetPageNoText(e.Page, e.View.Count, LINE_MAX_PAGE)); //¶ 2026/12/23 CC 「- ページ -」から「ページ/総ページ数」に変更

			//会社名
			setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldCompanyName, AppGlobal.Basic.BAS_Name);

			//¶ 2026/12/23 CC 対象年月（単月・複数月の範囲）を、見出しの右側に出す
			setFieldValue(rep, FldDateYear, taishoYMText);
		}

		/// <summary>
		/// 行作成開始
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Repinfo_PrintSection(object sender, ReportFlex.ReportEventArgsEx e)
		{
			if (e.Source.Section != SectionTypeEnum.Detail)
			{
				return;
			}

			int lineNo = ( e.Page - 1 ) * LINE_MAX_PAGE + e.Line;

			C1FlexReport rep = (C1FlexReport)sender;

			DataRow row = OutView[lineNo].Row;

			//会員ｺｰﾄﾞ
			if(Cast.Int(row[F_RowType]) == 0 && Cast.Int(row[F_CD_Kaiin]) != 0)
			{				
				//¶ 2026/12/07 CC ほかの帳票と同じく、会員コードを 6 桁の 0 埋めにする（次ページの先頭に再表示するときも同じ）
				cd = Cast.String(row[F_CD_Kaiin]).PadLeft(6, '0');
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldCodeKaiin, cd);
			}
			else
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldCodeKaiin, "");
			}

			//会員名
			if(Cast.String(row[F_Kaiin_Name]) != "")
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldNameKaiin, row[F_Kaiin_Name]);
				name = Cast.String(row[F_Kaiin_Name]);
			}
			else
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldNameKaiin, "");
			}

			//引落年月
			DateTime date = Cast.DateTime(row[F_DateYMHiki]);
			if(date != DateTime.MinValue)
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldHikiotoshiDate, $"{date.Year}年{date.Month}月");
				yd = $"{date.Year}年{date.Month}月";
			}
			else
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldHikiotoshiDate, "");
			}

			//医師会会費ｺｰﾄﾞ
			if(Cast.String(row[F_CD_Ikai]) != "")
			{
				//¶ 2026/12/15 CC PadRight → PadLeft。5 桁に足りない会費コードは、左を 0 で埋める（以前は右を埋めていて、3 が 30000 と出た。ほかの帳票の会費コードは PadLeft）
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldCodeIkai, Cast.String(row[F_CD_Ikai]).PadLeft(5, '0'));
			}
			else
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldCodeIkai, "");
			}


			//医師会名
			setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldNameIkai, row[F_Ikai_Name]);
			if(Cast.Int(row[F_RowType]) == 0)
			{
				var tf =(TextField)rep.Fields[CRep11_HikiotoshiKaiinMeisai.FFldNameIkai];
				tf.Align = FieldAlignEnum.LeftMiddle;
			}
			else
			{
				var tf = (TextField)rep.Fields[CRep11_HikiotoshiKaiinMeisai.FFldNameIkai];
				tf.Align = FieldAlignEnum.RightMiddle;
			}


			//金額
			if (Cast.Int(row[F_RowType]) != 4)
			{
				setCost_zero(rep, CRep11_HikiotoshiKaiinMeisai.FFldCost, row[F_costHiki]);
			}
			else
			{
				setFieldValue(rep, CRep11_HikiotoshiKaiinMeisai.FFldCost, "");
			}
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
		/// 金額表示の編集 (0表示あり)
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="dec"></param>
		void setCost_zero(C1FlexReport rep, string fldname, object val)
		{
			string cost = "";

			if (val != null)
			{
				cost = $"{Cast.Decimal(val).ToString("#,##0")}";
			}

			setFieldValue(rep, fldname, cost);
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
