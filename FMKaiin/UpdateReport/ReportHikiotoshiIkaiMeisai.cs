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
	/// [作成者 tanaka]
	/// 所属医会別引落明細表
	/// </summary>
	public class ReportHikiotoshiIkaiMeisai
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepHikiotoshiFilename}";

		private int LINE_MAX_PAGE = 50; // #6310 横→縦のため行数修正

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYM { get; set; } // 呼出し時にセットしておく

		/// <summary>複数月のときの終了の月度。単月のときは null のままにする</summary>
		public DateTime? SelectedDateYMTo { get; set; } //¶ 2026/12/22 CC 追加

		/// <summary>出力するビュー</summary>
		public DBView OutView { get; private set;}

		// 出力用DataTableのカラム
		const string F_Line		= "F_Line";
		const string F_Page		= "F_Page";
		const string F_ID_Kaihi = "F_ID_Kaihi";
		const string F_CD_Kaihi = "F_CD_Kaihi";
		const string F_Kaihi_Name = "F_Kaihi_Name";
		const string F_CD_Kaiin = "F_CD_Kaiin"; // 0埋め
		const string F_Kaiin_Name = "F_Kaiin_Name";
		const string F_DateYMHiki = "F_DateYMHiki";
		const string F_costHiki = "F_costHiki";

		/// <summary>会員ごと最大ページ数</summary>
		//Dictionary<int, int> maxpages;
		int maxPage = 0;

		/// <summary>見出しに出す対象年月（CreateView で作る）</summary>
		string taishoYMText = "";

		DBView dvHikiotoshi;

		/// <summary>会費マスターに無い会費の行があるか（CreateView で調べる）</summary>
		bool hasNoKaihi = false; //¶ 2026/12/31 CC 追加

		/// <summary>
		/// 引落管理クラス(明細1行)
		/// </summary>
		class HikiotoshiData
		{
			public string CD_Kaihi; // 医会コード
			public string Kaihi_Name; // 医会名
			public string CD_Kaiin; // 会員コード
			public string Kaiin_Name; // 氏名
			public string DateYMHiki; // 引落年月
			public decimal costHiki; // 引落金額
			public int KaiinCD; //¶ 2026/12/22 CC 会員コード（並べ替え用の数値）
			public int ID_Kaiin; //¶ 2026/12/22 CC 会員 ID（同じ会員の行かどうかの判定用）
			public DateTime DateYM; //¶ 2026/12/22 CC 引落年月（並べ替え用）
			public bool IsTotal; //¶ 2026/12/22 CC 合計行なら true

			/// <summary>
			/// コンストラクタ
			/// </summary>
			public HikiotoshiData()
			{
				costHiki = 0m;
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportHikiotoshiIkaiMeisai()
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
			hasNoKaihi = false;

			/// <summary>総件数</summary>
			int rowCount = 0;
			/// <summary>金額総合計</summary>
			decimal costTotal = 0m;

			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Line, typeof(int));
			dt.Columns.Add(F_Page, typeof(int));
			dt.Columns.Add(F_ID_Kaihi, typeof(int));
			dt.Columns.Add(F_CD_Kaihi, typeof(string));
			dt.Columns.Add(F_Kaihi_Name, typeof(string));
			dt.Columns.Add(F_CD_Kaiin, typeof(string));
			dt.Columns.Add(F_Kaiin_Name, typeof(string));
			dt.Columns.Add(F_DateYMHiki, typeof(string));
			dt.Columns.Add(F_costHiki, typeof(string));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaihi},{F_Page},{F_Line}");

			//¶ 2026/12/22 CC 対象年月。終了の月が無いとき・開始と同じときは単月（以前と同じ条件）。複数月のときは範囲
			DateTime ymFrom = SelectedDateYM;
			DateTime ymTo = SelectedDateYMTo == null ? SelectedDateYM : SelectedDateYMTo.Value;
			if (ymFrom > ymTo)
			{
				// 開始と終了が逆の場合の対応
				DateTime ym = ymFrom;
				ymFrom = ymTo;
				ymTo = ym;
			}

			//¶ 2026/12/22 CC 見出しに出す対象年月（単月は「2026年12月」、複数月は「2026年10月 ～ 2026年12月」。明細の引落年月と同じ書式）
			taishoYMText = $"対象年月：{AppSDate.GetYearMonthSeireki(ymFrom)}";
			if (ymFrom != ymTo)
			{
				taishoYMText += $" ～ {AppSDate.GetYearMonthSeireki(ymTo)}";
			}

			string where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} = #{ymFrom}#"; // 対象年月
			if (ymFrom != ymTo)
			{
				where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} >= #{ymFrom}# AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} <= #{ymTo}#";
			}

			// 抽出条件:金額
			decimal fromCt = Cast.Decimal(fromCost);
			decimal toCt = Cast.Decimal(toCost);

			// コードの指定が降順の場合の対応
			//if (fromCt != 0 && toCt != 0 && fromCt > toCt)
			if (fromCost != null && toCost != null && fromCt > toCt) // 入力コントロールの空欄をチェック
			{
				decimal ct = fromCt;
				fromCt = toCt;
				toCt = ct;
			}

			//¶ 2026/12/31 CC 空欄のときだけ絞らない。0 も値として扱う（以前は、0 を空欄と同じにしていた。QA-128）
			if (fromCost != null) where_hikiotoshi += $" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Cost} >= {fromCt}";
			if (toCost != null) where_hikiotoshi += $" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Cost} <= {toCt}";

			dvHikiotoshi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_hikiotoshi} WHERE {where_hikiotoshi}"));
			dvHikiotoshi.SortQuery($"{t_hikiotoshi.FID_Kaihi}, {t_hikiotoshi.FID_Kaiin}");

			// 対象年月に引落データあり
			if (dvHikiotoshi.Count > 0)
			{
				// 条件:会費マスタ
				Kaihi fromKaihi = AppGlobal.Kaihis.Get(Cast.Int(fromId));
				Kaihi toKaihi = AppGlobal.Kaihis.Get(Cast.Int(toId));

				// コードの指定が降順の場合の対応
				if (fromKaihi != null && toKaihi != null && fromKaihi.CD > toKaihi.CD)
				{
					Kaihi kh = fromKaihi;
					fromKaihi = toKaihi;
					toKaihi = kh;
				}

				// 医会別に集計の準備
				// Dictionary<医会CD, List引落>
				SortedDictionary<int, List<HikiotoshiData>> dics = new SortedDictionary<int, List<HikiotoshiData>>();

				//¶ 2026/12/22 CC 引落データを 1 回たどって、医会ごとのリストに入れる。
				//¶ 2026/12/22 CC 以前は、会費マスタの件数ぶん、引落データの全行を絞り込み直していた（会費マスタの件数 × 引落の行数）。月の数が増えても遅くならないように変えた
				for (int j = 0; j < dvHikiotoshi.Count; j++)
				{
					t_hikiotoshi tmprow = new t_hikiotoshi(dvHikiotoshi[j]);

					// 医会会費情報取得
					Kaihi kih = AppGlobal.Kaihis.Get(tmprow.ID_Kaihi);

					//¶ 2026/12/31 CC 会費マスターに無い会費の引落は、「＊会費不明＊」として最後にまとめて出す。
					//¶ 2026/12/31 CC 以前は知らせなしに落としていて、件数と合計が引落データと合わなかった（QA-130）
					if (kih == null)
					{
						// 医会を指定して絞っているときは、指定した医会だけにする
						if (fromKaihi != null || toKaihi != null)
						{
							continue;
						}
						hasNoKaihi = true;
					}
					else
					{
						// 条件の医会の範囲外
						if (fromKaihi != null && kih.CD < fromKaihi.CD)
						{
							continue;
						}
						if (toKaihi != null && kih.CD > toKaihi.CD)
						{
							continue;
						}
					}
					int kaihiCD = kih == null ? ReportCommon.NoKaihiCD : kih.CD;

					// 会員情報の取得
					Kaiin kin = AppGlobal.Kaiins.Get(tmprow.ID_Kaiin);

					// 情報の格納
					HikiotoshiData hd = new HikiotoshiData();
					hd.CD_Kaihi = kih == null ? "" : Cast.String(kih.CD);
					hd.Kaihi_Name = kih == null ? ReportCommon.NoKaihiName : kih.XRow.Kaihi_Name_Null;
					if (kin != null)
					{
						hd.CD_Kaiin = kin.CodeString;
						hd.Kaiin_Name = kin.XRow.Kaiin_Name_Null;
						hd.KaiinCD = kin.CD;
					}
					else
					{
						//¶ 2026/12/22 CC 会員マスタに無い会員の引落。以前は、ここで例外になっていた。
						//¶ 2026/12/22 CC 行を落とすと合計が引落データと合わなくなるので、名前の欄に ID を出して、医会の最後に並べる
						hd.CD_Kaiin = "";
						hd.Kaiin_Name = $"（会員マスタなし ID:{tmprow.ID_Kaiin}）";
						hd.KaiinCD = int.MaxValue;
					}
					hd.ID_Kaiin = tmprow.ID_Kaiin;
					hd.DateYMHiki = AppSDate.GetYearMonthSeireki(tmprow.Hiki_DateYM);
					hd.costHiki = tmprow.Hiki_Cost;
					hd.DateYM = tmprow.Hiki_DateYM;

					// 医会ごと引落リスト追加
					if (dics.ContainsKey(kaihiCD) == false)
					{
						dics.Add(kaihiCD, new List<HikiotoshiData>());
					}
					dics[kaihiCD].Add(hd);
				}

				//¶ 2026/12/22 CC 医会ごとに、会員コード → 年月の順に並べて、合計行を足す
				foreach (int cd in dics.Keys.ToList())
				{
					List<HikiotoshiData> list = dics[cd].OrderBy(x => x.KaiinCD).ThenBy(x => x.ID_Kaiin).ThenBy(x => x.DateYM).ToList();

					int totalRow = list.Count; // 会費ごと件数
					decimal totalKaihi = list.Sum(x => x.costHiki); // 会費ごと合計

					// 総合計の処理
					rowCount += totalRow;
					costTotal += totalKaihi;

					// 医会ごと合計行の追加
					HikiotoshiData hd = new HikiotoshiData();
					hd.CD_Kaihi = "";
					hd.Kaihi_Name = "";
					hd.CD_Kaiin = "";
					hd.Kaiin_Name = "　　　　　　　　　　　【合計】";
					hd.DateYMHiki = $"{totalRow.ToString("#,##0")}件";
					hd.costHiki = totalKaihi;
					hd.IsTotal = true;
					list.Add(hd);

					dics[cd] = list;
				}

				//¶ 2026/12/31 CC 医会で絞った後が 0 件なら、合計行も空行も足さずに空のビューを返す（ReportExec で「出力するデータがありません。」を出す。会員別引落明細表と同じ）。
				//¶ 2026/12/31 CC 以前は、絞る前の件数だけを見ていたので、0 件・0 円の帳票が出ていた（QA-013）
				if (dics.Count == 0)
				{
					OutView = new DBView(dt);
					return;
				}

				int page = 1;
				int line = 0;
				int no = 0;
				int preId = 0; // 集計キー
				int preKaiinID = -1; //¶ 2026/12/22 CC 前の行の会員 ID（-1 は会員なし）

				// 出力用DBViewにデータ行を追加
				foreach (var kvp in dics) // 医会会費-Dic
				{
					Kaihi kih = AppGlobal.Kaihis.GetCode(kvp.Key);
					int kaihiID = kih == null ? ReportCommon.NoKaihiID : kih.ID; //¶ 2026/12/31 CC 会費マスターに無い会費

					for (int i = 0; i < kvp.Value.Count; i++)
					{
						HikiotoshiData hd = kvp.Value[i];
						DataRow nrow = null;

						if (no < LINE_MAX_PAGE)
						{
							nrow = dt.NewRow();
							bool sameKaihi = (preId == kaihiID); //¶ 2026/12/22 CC 前の行と同じ医会か

							if (preId == kaihiID && line > 0)
							{
								// 前行と同じID かつ ページ先頭行以外
								// 同じ集計キーの場合、2行目以降は空欄の仕様
								nrow[F_CD_Kaihi] = ""; // コード:空欄
								nrow[F_Kaihi_Name] = ""; // 名称:空欄
							}
							else
							{
								nrow[F_CD_Kaihi] = hd.CD_Kaihi;
								nrow[F_Kaihi_Name] = hd.Kaihi_Name;
							}
							//¶ 2026/12/22 CC 複数月のとき、同じ会員の 2 行目以降は、会員コードと氏名を空欄にする（ページの先頭行には出す）
							if (hd.IsTotal == false && sameKaihi == true && preKaiinID == hd.ID_Kaiin && line > 0)
							{
								nrow[F_CD_Kaiin] = "";
								nrow[F_Kaiin_Name] = "";
							}
							else
							{
								nrow[F_CD_Kaiin] = hd.CD_Kaiin;
								nrow[F_Kaiin_Name] = hd.Kaiin_Name;
							}
							nrow[F_DateYMHiki] = hd.DateYMHiki;
							nrow[F_costHiki] = hd.costHiki;

							nrow[F_ID_Kaihi] = kaihiID; // 医会会費ID
							nrow[F_Line] = line;
							nrow[F_Page] = page;

							dv.Add(nrow);
							line++;

							preId = kaihiID; // 直近で処理したIDを保持
							preKaiinID = hd.IsTotal == true ? -1 : hd.ID_Kaiin; //¶ 2026/12/22 CC 直近で処理した会員（合計行は会員なし）
						}

						no++;
						if (no >= LINE_MAX_PAGE)
						{
							page++; // 改ページ
							line = 0;
							no = 0;
						}

					}
				}
				// 総合計行をAdd フッタ表示から明細行表示へ変更 #6250
				DataRow nrowTotal = null;
				nrowTotal = dt.NewRow();
				nrowTotal[F_CD_Kaihi] = "";
				nrowTotal[F_Kaihi_Name] = "";
				nrowTotal[F_CD_Kaiin] = "";
				nrowTotal[F_Kaiin_Name] = "　　　　　　　　　　　【総合計】";
				nrowTotal[F_DateYMHiki] = $"{ rowCount.ToString("#,##0")}件";
				nrowTotal[F_costHiki] = costTotal;

				nrowTotal[F_ID_Kaihi] = -2; // 総合計行はIDなし→-2としておく
				nrowTotal[F_Line] = line;
				nrowTotal[F_Page] = page;

				dv.Add(nrowTotal);
				line++;

				//¶ 2026/12/22 CC 最大ページ数は、総合計の行があるページ。以前は、下の空行埋めの中でだけ入れていたので、
				//¶ 2026/12/22 CC 総合計の行でちょうどページが埋まると（空行が 0 行）、0 のままになり、ページ番号が出なかった
				maxPage = page;

				// 会費別集計を全出力した後、lineがMAXでなければ空行を追加
				if (line == LINE_MAX_PAGE)
				{
					// 最大行まで表示されていれば、改ページ
					page = 1;
				}
				else
				if (line > 0)
				{
					// 残行を空欄で埋めて改ページ
					for (int i = line; i < LINE_MAX_PAGE; i++)
					{
						DataRow nrow = dv.NewRow();
						nrow[F_Line] = line;
						nrow[F_Page] = page;
						dv.Add(nrow);

						maxPage = page;

						line++;
						if (line >= LINE_MAX_PAGE)
						{
							page = 1;
							line = 0;
						}
					}
				}
			}

			// 登録順のまま出力ビューへ反映
			OutView = new DBView(dt);

			// 会員別の最大ページ数を取得
			//for (int i = 0; i < OutView.Count; i++)
			//{
			//	int id = Cast.Int(OutView[i][F_ID_Kaiin]);
			//	int page = Cast.Int(OutView[i][F_Page]);

			//	if (maxpages.ContainsKey(id) == false)
			//	{
			//		maxpages.Add(id, 0);
			//	}
			//	maxpages[id] = page;
			//}

			// 最大ページ数を取得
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
													ReportProp.CRep12_HikiotoshiIkaiMeisai,
													"所属医会別引落明細表",
													LINE_MAX_PAGE,
													OutView
												);

			repinfo.StartPage		+= Repinfo_StartPage;
			repinfo.StartSection	+= Repinfo_StartSection;
			repinfo.PrintSection	+= Repinfo_PrintSection;
			repinfo.EndPage			+= Repinfo_EndPage;

			if(repinfo.View.Count == 0)
			{
				//出力するデータがない
				AppMsgBox.Show(AppMsgBoxIndex.NoPrintData);
				return false;
			}

			//¶ 2026/12/31 CC 会費マスターに無い会費の行があることを知らせる
			ReportCommon.ShowNoKaihi(hasNoKaihi);

			//直接印刷
			if(isDirect == true)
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

		private void Repinfo_EndPage(object sender, RepReportEventArgs e)
		{
		}

		/// <summary>
		/// ページ作成
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Repinfo_StartPage(object sender, RepReportEventArgs e)
		{
			RepReport rep = (RepReport)sender;

			int lineNo = (e.Page - 1) * LINE_MAX_PAGE + e.Line;
			DataRow row = OutView[lineNo].Row;

			//Kaiin kin = AppGlobal.Kaiins.Get(Cast.Int(row[F_ID_Kaiin]));
			Kaihi kih = AppGlobal.Kaihis.Get(Cast.Int(row[F_ID_Kaihi]));

			string title = $"所属医会別引落明細表";
			string pageno = "";

			//if (maxpages.ContainsKey(kin.ID) == true && maxpages[kin.ID] > 1)
			//{
			//	pageno = $"{row[F_Page]}/{maxpages[kin.ID]}";
			//}
			if (maxPage > 1)
			{
				pageno = $"{row[F_Page]}/{maxPage}";
				//pageno = $"-{e.Page}-"; // 現行帳票踏襲の場合
			}

			// タイトル
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldTitle, title);

			// 月分
			//string date = AppSDate.GetYearMonth(SelectedDateYM)+"分";
			//setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldDateYear, date);
			//¶ 2026/12/22 CC 対象年月（単月・複数月の範囲）を、見出しの右側に出す
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldDateYear, taishoYMText);

			// 会社名
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldCompanyName, AppGlobal.Basic.BAS_Name);

			// 作成日時
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldDate, $"{DateTime.Now:yyyy/MM/dd HH:mm} 作成");

			// ページ番号
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldPage, pageno);
		}

		private void Repinfo_StartSection(object sender, RepReportEventArgs e)
		{
			RepReport rep = (RepReport)sender;

			int lineNo = (e.Page - 1) * LINE_MAX_PAGE + e.Line;
		}

		/// <summary>
		/// 行作成開始
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void Repinfo_PrintSection(object sender, RepReportEventArgs e)
		{
			if (e.Source.Section != RepSectionType.Detail)
			{
				return;
			}

			int lineNo = (e.Page - 1) * LINE_MAX_PAGE + e.Line;

			RepReport rep = (RepReport)sender;

			DataRow row = OutView[lineNo].Row;

			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldIkaiCode, row[F_CD_Kaihi]);
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldIkaiName, row[F_Kaihi_Name]);
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldKaiinCode, row[F_CD_Kaiin]);
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldKaiinName, row[F_Kaiin_Name]);
			setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldHikiDateYM, row[F_DateYMHiki]);

			if (row[F_ID_Kaihi] != DBNull.Value) // 会費ID空を空行と判断
			{
				setCost_zero(rep, CRep12_HikiotoshiIkaiMeisai.FFldCostTotal, row[F_costHiki]);
			}
			else
			{
				setFieldValue(rep, CRep12_HikiotoshiIkaiMeisai.FFldCostTotal, ""); // 0を表示しないため
			}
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
		/// 金額表示の編集 (0表示あり)
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="val">金額</param>
		void setCost_zero(RepReport rep, string fldname, object val)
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

