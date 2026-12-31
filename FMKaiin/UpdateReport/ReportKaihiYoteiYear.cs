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
	/// 年間会費徴収予定通知書
	/// </summary>
	public class ReportKaihiYoteiYear
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepKaihiFilename}";

		private int LINE_MAX_PAGE = 15;

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYM { get; set; } // 呼出し時にセットしておく

		/// <summary>出力するビュー</summary>
		public DBView OutView { get; private set;}

		// 出力用DataTableのカラム
		const string F_Line		= "F_Line";
		const string F_Page		= "F_Page";
		const string F_ID_Kaiin = "F_ID_Kaiin";
		const string F_KaihiName = "F_KaihiName";
		static readonly string[] F_Costs = { "F_Cost1", "FCost2", "F_Cost3", "F_Cost4", "F_Cost5", "F_Cost6",
											 "F_Cost7", "F_Cost8", "F_Cost9", "F_Cost10", "F_Cost11", "F_Cost12",};
		const string F_CostTotalKaihi = "F_CostTotalKaihi"; // 行の合計
		const string F_BankIdx	= "F_BankIdx"; // 扱銀行

		/// <summary>
		/// 帳票-月額field名
		/// </summary>
		string[] repCostsField;
		string[] repCostsColTotalField;

		/// <summary>表示対象月</summary>
		int selectedMonth;

		//¶ 2027/01/01 CC 追加（QA-125）
		/// <summary>金額を、欄の中で 1 行に収める</summary>
		readonly ReportCommon.OneLineFitter costFitter = new ReportCommon.OneLineFitter();

		/// <summary>会員ごと最大ページ数</summary>
		Dictionary<int, int> maxpages;

		DBView dvKaiinKaihi;
		DBView dvKaiinChosei;
		DBView dvKaiin;

		SortedDictionary<int, List<eShiharai>> dics_shiharaiKoza;
		SortedDictionary<int, Decimal?> dics_costTotal; // 会員別の総合計
		SortedDictionary<int, Dictionary<int, Decimal?>> dics_costTotalMonth; // 会員別の月別合計

		/// <summary>
		/// 会費管理クラス(明細1行)
		/// </summary>
		class KaihiData
		{
			public Kaiin Kaiin;
			public string KaihiName;
			public Dictionary<int, Decimal?> dics_cost; // 月額
			public decimal? CostTotalKaihi;
			public int BankIdx;

			/// <summary>
			/// コンストラクタ
			/// </summary>
			public KaihiData()
			{
				dics_cost = new Dictionary<int, Decimal?>();
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportKaihiYoteiYear()
		{
			repCostsField = new string[]
			{
				CRep10_KaihiYoteiYear.FFldCost1,  CRep10_KaihiYoteiYear.FFldCost2,
				CRep10_KaihiYoteiYear.FFldCost3,  CRep10_KaihiYoteiYear.FFldCost4,
				CRep10_KaihiYoteiYear.FFldCost5,  CRep10_KaihiYoteiYear.FFldCost6,
				CRep10_KaihiYoteiYear.FFldCost7,  CRep10_KaihiYoteiYear.FFldCost8,
				CRep10_KaihiYoteiYear.FFldCost9,  CRep10_KaihiYoteiYear.FFldCost10,
				CRep10_KaihiYoteiYear.FFldCost11, CRep10_KaihiYoteiYear.FFldCost12,
			};

			repCostsColTotalField = new string[]
			{
				CRep10_KaihiYoteiYear.FFldCostColTotal1,  CRep10_KaihiYoteiYear.FFldCostColTotal2,
				CRep10_KaihiYoteiYear.FFldCostColTotal3,  CRep10_KaihiYoteiYear.FFldCostColTotal4,
				CRep10_KaihiYoteiYear.FFldCostColTotal5,  CRep10_KaihiYoteiYear.FFldCostColTotal6,
				CRep10_KaihiYoteiYear.FFldCostColTotal7,  CRep10_KaihiYoteiYear.FFldCostColTotal8,
				CRep10_KaihiYoteiYear.FFldCostColTotal9,  CRep10_KaihiYoteiYear.FFldCostColTotal10,
				CRep10_KaihiYoteiYear.FFldCostColTotal11, CRep10_KaihiYoteiYear.FFldCostColTotal12,
			};
		}

		/// <summary>
		/// 出力用ビュー作成
		/// <param name="fromId">出力対象会員From</param>
		/// <param name="toId">出力対象会員To</param>
		/// <param name="fromZaiseki">出力対象在籍区分From</param>
		/// <param name="toZaiseki">出力対象在籍区分To</param>
		/// <param name="fromIryoId">出力対象医療機関From</param>
		/// <param name="toIryoId">出力対象医療機関To</param>
		/// </summary>
		public void CreateView(object fromId = null, object toId = null, object fromZaiseki = null, object toZaiseki = null, object fromIryoId = null, object toIryoId = null)
		{
			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Line, typeof(int));
			dt.Columns.Add(F_Page, typeof(int));
			dt.Columns.Add(F_ID_Kaiin, typeof(int));
			dt.Columns.Add(F_KaihiName, typeof(string));
			for (int i = 0; i < 12; i++)
			{
				dt.Columns.Add(F_Costs[i], typeof(string));
			}
			dt.Columns.Add(F_CostTotalKaihi, typeof(string));
			dt.Columns.Add(F_BankIdx, typeof(string));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaiin},{F_Page},{F_Line}");

			// 会費データ
			dvKaiinKaihi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_kaiin_kaihi}"));
			dvKaiinKaihi.SortQuery($"{t_kaiin_kaihi.FID_Kaiin}, {t_kaiin_kaihi.FID_Kaihi}");

			// 会費調整データ
			// 指定年内の確認のため、該当年の1月1日を作成
			DateTime taishoDateFrom = new DateTime(SelectedDateYM.Year, 1, 1);
			DateTime taishoDateTo = taishoDateFrom.AddYears(1); // 次年の1月1日 ※Whereでは含まないよう設定

			dvKaiinChosei = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_kaiin_chosei} WHERE {TableProp.t_kaiin_chosei}.{t_kaiin_chosei.FKCS_DateYM} >= #{taishoDateFrom}# AND {TableProp.t_kaiin_chosei}.{t_kaiin_chosei.FKCS_DateYM} < #{taishoDateTo}#"));
			dvKaiinChosei.SortQuery($"{t_kaiin_chosei.FID_Kaiin}, {t_kaiin_chosei.FID_Kaihi}");

			// 会員-会費 または 会費調整にデータあり
			if (dvKaiinKaihi.Count > 0 || dvKaiinChosei.Count > 0)
			{
				string where_kaiin = $"1 = 1";

				Kaiin fromKaiin = AppGlobal.Kaiins.Get(Cast.Int(fromId));
				Kaiin toKaiin	= AppGlobal.Kaiins.Get(Cast.Int(toId));

				// コードの指定が降順の場合の対応
				if (fromKaiin != null && toKaiin != null && fromKaiin.CD > toKaiin.CD)
				{
					Kaiin kai = fromKaiin;
					fromKaiin	= toKaiin;
					toKaiin		= kai;
				}
			
				if (fromKaiin != null) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin} >= {fromKaiin.CD}"; 
				if (toKaiin != null)   where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin} <= {toKaiin.CD}";

				// 条件:在籍区分
				int fromZai = Cast.Int(fromZaiseki);
				int toZai = Cast.Int(toZaiseki);

				// コードの指定が降順の場合の対応
				if (fromZai != 0 && toZai != 0 && fromZai > toZai)
				{
					int zai = fromZai;
					fromZai = toZai;
					toZai = zai;
				}

				if (fromZai != 0) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_TypeZaiseki} >= {fromZai}";
				if (toZai != 0) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_TypeZaiseki} <= {toZai}";

				// 条件:医療機関
				IryoKikan fromIryo = AppGlobal.IryoKikans.Get(Cast.Int(fromIryoId));
				IryoKikan toIryo = AppGlobal.IryoKikans.Get(Cast.Int(toIryoId));

				// コードの指定が降順の場合の対応
				if (fromIryo != null && toIryo != null && fromIryo.CD > toIryo.CD)
				{
					IryoKikan ir = fromIryo;
					fromIryo = toIryo;
					toIryo = ir;
				}

				if (fromIryo != null) where_kaiin += $" AND {TableProp.t_iryokikan}.{t_iryokikan.FIRK_Code} >= {fromIryo.CD}";
				if (toIryo != null) where_kaiin += $" AND {TableProp.t_iryokikan}.{t_iryokikan.FIRK_Code} <= {toIryo.CD}";

				// 会員情報
				string sqlstr = $"SELECT {TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin} FROM {TableProp.t_kaiin} LEFT OUTER JOIN {TableProp.t_iryokikan} ON {TableProp.t_kaiin}.{t_kaiin.FID_Iryokikan} = {TableProp.t_iryokikan}.{t_iryokikan.FID_Iryokikan}";
				dvKaiin = new DBView(AppGlobal.DB.FillQuery($"{sqlstr} WHERE {where_kaiin}"));

				// 対象月
				string selected_ym = AppSDate.GetYearMonthSeirekiSlash(SelectedDateYM);
				selectedMonth = Cast.Int(selected_ym.Substring(selected_ym.Length - 2));

				// 会員別に集計しておく
				SortedDictionary<int, List<KaihiData>> dics  = new SortedDictionary<int, List<KaihiData>>();
				dics_shiharaiKoza = new SortedDictionary<int, List<eShiharai>>();
				dics_costTotal = new SortedDictionary<int, Decimal?>();
				dics_costTotalMonth = new SortedDictionary<int, Dictionary<int, Decimal?>>();

				maxpages = new Dictionary<int, int>();

				// --会員のループ--
				for (int i = 0; i < dvKaiin.Count; i++)
				{
					// 会員情報取得
					t_kaiin xrow = new t_kaiin(dvKaiin[i]);
					//Kaiin kin = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
					Kaiin kin = AppGlobal.Kaiins.GetCode(xrow.CD_Kaiin);

					if (kin != null)
					{
						if (dics.ContainsKey(kin.CD) == false)
						{
							dics.Add(kin.CD, new List<KaihiData>());
							dics_shiharaiKoza.Add(kin.CD, new List<eShiharai>());
							dics_costTotal.Add(kin.CD, new Decimal());
							dics_costTotalMonth.Add(kin.CD, new Dictionary<int, Decimal?>());
						}

						int selectYm = Cast.Int(AppSDate.GetYearMonthSeirekiSlash(SelectedDateYM).Replace("/", ""));
						// 入会月の算出 #6270
						int monthNyukai = 0;
						int nyukaiYm = Cast.Int(AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateNyukai).Replace("/", ""));
						if (AppSDate.GetYearSeireki(SelectedDateYM) == AppSDate.GetYearSeireki(kin.XRow.Kaiin_DateNyukai))
						{
							string nyukai_ym = AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateNyukai);
							monthNyukai = Cast.Int(nyukai_ym.Substring(nyukai_ym.Length - 2));
						}
						else if (selectYm < nyukaiYm) // #6270
						{
							monthNyukai = 13; // 入会年月以前の対象年月の場合、1～12より大きい値をセット
						}

						// 退会月の算出 #6270
						// ※在籍区分:退会 かつ 退会年月日:値あり 以外は考慮しない
						int monthTaikai = 13;
						int taikaiYm = Cast.Int(AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateTaikai).Replace("/", ""));
						if (kin.XRow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai && kin.XRow.Kaiin_DateTaikai_Null != null &&
							AppSDate.GetYearSeireki(SelectedDateYM) == AppSDate.GetYearSeireki(kin.XRow.Kaiin_DateTaikai))
						{
							string taikai_ym = AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateTaikai);
							monthTaikai = Cast.Int(taikai_ym.Substring(taikai_ym.Length - 2));
						}
						else if (kin.XRow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai && kin.XRow.Kaiin_DateTaikai_Null != null && selectYm > taikaiYm) // #6270 //¶ 2026/12/25 CC 退会年月日が空の会員は対象外にする（空だと taikaiYm が 101 になり、全員が退会後の扱いで金額が 0 になっていた）
						{
							monthTaikai = 0; // 退会年月以降の対象年月の場合、1～12より小さい値をセット
						}

						//¶ 2026/12/23 CC 会費調整は、調整の行を作らず、同じ会費の行の、その月の金額に上書きする（引落データ作成と同じ規則。利用者の指示）。
						//¶ 2026/12/23 CC 会員の調整を、会費コード → 年月の順に読み、会費・月ごとの金額（キーは 会費ID_月。同じ会費・月に 2 件以上あれば合計）にまとめる
						dvKaiinChosei.RowFilterQuery($"{t_kaiin_chosei.FID_Kaiin} = {kin.ID}"); // 条件の会員でフィルタ
						List<t_kaiin_chosei> choseis = new List<t_kaiin_chosei>();
						for (int j = 0; j < dvKaiinChosei.Count; j++)
						{
							choseis.Add(new t_kaiin_chosei(dvKaiinChosei[j]));
						}
						choseis = choseis.OrderBy(x => { Kaihi c = AppGlobal.Kaihis.Get(x.ID_Kaihi); return c == null ? int.MaxValue : c.CD; }).ThenBy(x => x.KCS_DateYM).ToList();

						Dictionary<string, decimal> choseiCosts = new Dictionary<string, decimal>();
						for (int j = 0; j < choseis.Count; j++)
						{
							string ckey = $"{choseis[j].ID_Kaihi}_{choseis[j].KCS_DateYM.Month}";
							if (choseiCosts.ContainsKey(ckey) == false)
							{
								choseiCosts.Add(ckey, 0m);
							}
							choseiCosts[ckey] += choseis[j].KCS_Cost;
						}

						//¶ 2026/12/23 CC 行を作った会費（会員の会費設定にある会費）。調整を上書きするのは、その会費の最初の行だけ
						HashSet<int> settingKaihiIDs = new HashSet<int>();

						// 参加医会データ
						KaihiData kd;
						//¶ 2026/12/22 CC 会費コードの順に出す（以前は会員への登録順）
						List<Kaihi> sortedKaihis = kin.Kaihis.OrderBy(x => x.CD).ToList();
						for (int j = 0; j < sortedKaihis.Count; j++)
						{
							// 会費情報の格納
							kd = new KaihiData();
							kd.Kaiin = kin;
							kd.KaihiName = sortedKaihis[j].XRow.Kaihi_Name_Null;

							bool firstRow = (settingKaihiIDs.Contains(sortedKaihis[j].ID) == false);
							settingKaihiIDs.Add(sortedKaihis[j].ID);

							kd.CostTotalKaihi = 0;
							for (int k = 1; k <= 12; k++)
							{
								kd.dics_cost[k] = 0m; // 月額の初期化

								string ckey = $"{sortedKaihis[j].ID}_{k}";
								if (choseiCosts.ContainsKey(ckey) == true)
								{
									//¶ 2026/12/23 CC 調整がある月は、月額の代わりに調整の金額を出す（基準月以降。入会・退会の月には左右されない。以前の調整の行と同じ扱い）
									if (k >= selectedMonth && firstRow == true)
									{
										kd.dics_cost[k] = choseiCosts[ckey];
										kd.CostTotalKaihi += choseiCosts[ckey];
										AddFee(dics_costTotalMonth, kin.CD, k, choseiCosts[ckey]);
									}
								}
								else
								if (k >= selectedMonth && k >= monthNyukai && k <= monthTaikai)
								{
									// 基準月から印字あり
									// 当年で入会/退会の場合、入会月以前や退会月以降は印字なし
									kd.dics_cost[k] = sortedKaihis[j].GetCost(k); // 月額
									kd.CostTotalKaihi += sortedKaihis[j].GetCost(k); // 該当月を行合計に含める
									AddFee(dics_costTotalMonth, kin.CD, k, sortedKaihis[j].GetCost(k)); // 該当月の列合計に含める
								}
							}
							kd.BankIdx = (int)kin.GetShiharai(sortedKaihis[j].ID);

							// 会員ごと会費リストへ追加
							dics[kin.CD].Add(kd);

							// 支払方法リストの処理
							if (dics_shiharaiKoza[kin.CD].Contains(kin.GetShiharai(sortedKaihis[j].ID)) == false)
							{
								dics_shiharaiKoza[kin.CD].Add(kin.GetShiharai(sortedKaihis[j].ID));
							}

							//  会費合計(全行)の処理
							dics_costTotal[kin.CD] += kd.CostTotalKaihi;
						}

						// 調整額データ
						//¶ 2026/12/23 CC 会費設定にない会費の調整だけ、行を足す（会費ごとに 1 行。扱銀行は、その会費の最初の調整の支払方法）
						Dictionary<int, KaihiData> extraRows = new Dictionary<int, KaihiData>();
						for (int j = 0; j < choseis.Count; j++)
						{
							t_kaiin_chosei tmprow = choseis[j];

							if (settingKaihiIDs.Contains(tmprow.ID_Kaihi) == true)
							{
								continue;
							}

							KaihiData kd2;
							if (extraRows.ContainsKey(tmprow.ID_Kaihi) == true)
							{
								kd2 = extraRows[tmprow.ID_Kaihi];
							}
							else
							{
								// 調整データの会費情報
								Kaihi kh = AppGlobal.Kaihis.Get(tmprow.ID_Kaihi);

								// 会費情報の格納
								kd2 = new KaihiData();
								kd2.Kaiin = kin;
								//¶ 2026/12/31 CC 会費マスターに無い会費の調整額は、会費名を空欄にせず、印を出す（QA-121）
								kd2.KaihiName = kh == null ? ReportCommon.NoKaihiName : kh.XRow.Kaihi_Name_Null;
								kd2.CostTotalKaihi = 0;
								for (int k = 1; k <= 12; k++)
								{
									kd2.dics_cost[k] = 0m; // 月額の初期化
								}
								kd2.BankIdx = (int)tmprow.KCS_Shiharai;
								extraRows.Add(tmprow.ID_Kaihi, kd2);

								// 会員ごと会費リストへ追加
								dics[kin.CD].Add(kd2);

								// 支払方法リストの処理
								if (dics_shiharaiKoza[kin.CD].Contains(tmprow.KCS_Shiharai) == false)
								{
									dics_shiharaiKoza[kin.CD].Add(tmprow.KCS_Shiharai);
								}
							}

							int choseiMonth = tmprow.KCS_DateYM.Month; // 調整額の月
							if (choseiMonth >= selectedMonth)
							{
								// 調整月が基準月以降
								kd2.dics_cost[choseiMonth] += tmprow.KCS_Cost; // 月額
								kd2.CostTotalKaihi += tmprow.KCS_Cost; // 該当月を行合計に含める
								AddFee(dics_costTotalMonth, kin.CD, choseiMonth, tmprow.KCS_Cost); // 該当月の列合計に含める

								//  会費合計(全行)の処理
								dics_costTotal[kin.CD] += tmprow.KCS_Cost;
							}
						}
					}
				}

				int page = 1;

				// 出力用DBViewにデータ行を追加
				foreach(var kvp in dics)
				{
					Kaiin kin = AppGlobal.Kaiins.GetCode(kvp.Key);

					int line	= 0;
					int no		= 0;
					for(int i = 0; i < kvp.Value.Count; i++)
					{
						KaihiData kd = kvp.Value[i];
						DataRow nrow = null;

						if (no < LINE_MAX_PAGE)
						{
							nrow = dt.NewRow();
							nrow[F_KaihiName] = kd.KaihiName;
							for (int j = 1; j <= 12; j++)
							{
								nrow[F_Costs[j - 1]] = kd.dics_cost[j];
							}
							nrow[F_CostTotalKaihi] = kd.CostTotalKaihi;
							nrow[F_BankIdx] = kd.BankIdx;
							nrow[F_ID_Kaiin] = kin.ID;
							nrow[F_Line] = line;
							nrow[F_Page] = page;

							dv.Add(nrow);
							line++;
						}

						no++;
						if (no >= LINE_MAX_PAGE)
						{
							page++;
							line	= 0;
							no		= 0;
						}
					}

					//¶ 2026/12/15 CC ちょうど最大行で終わったときは、上のループで line が 0 に戻っている。以前の条件（line == LINE_MAX_PAGE）は成り立たず、次の対象のページ番号が 1 に戻らなかった
					if (line == 0) 
					{
						// 最大行まで表示されていれば、対象者が変わるので改ページ
						page = 1;
					}
					else
					if (line > 0)
					{
						// 残行を空欄で埋めて改ページ
						for (int i = line; i < LINE_MAX_PAGE; i++)
						{
							DataRow nrow = dv.NewRow();
							nrow[F_ID_Kaiin]	= kin.ID;
							nrow[F_Line]		= line;
							nrow[F_Page]		= page;
							dv.Add(nrow);

							line++;
							if (line >= LINE_MAX_PAGE)
							{
								page = 1;
								line = 0;
							}
						}
					}
				}
			}

			// 登録順のまま出力ビューへ反映
			OutView = new DBView(dt);

			// 会員別の最大ページ数を取得
			for (int i = 0; i < OutView.Count; i++)
			{
				int id	 = Cast.Int(OutView[i][F_ID_Kaiin]);
				int page = Cast.Int(OutView[i][F_Page]);

				if (maxpages.ContainsKey(id) == false)
				{
					maxpages.Add(id, 0);
				}
				maxpages[id] = page;
			}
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
													ReportProp.CRep10_KaihiYoteiYear,
													"年間会費徴収予定通知書",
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

			Kaiin kin = AppGlobal.Kaiins.Get(Cast.Int(row[F_ID_Kaiin]));

			string cd = "";
			string name = "";
			string post = "";
			string addr1 = "";
			string addr2 = "";
			string kikanname = "";
			string title = "";
			string pageno = "";

			RepTextField f;

			if (kin != null)
			{
				post = $"〒{kin.XRow.Kaiin_Post}";
				cd	 = kin.CodeString;
				name = $"{kin.XRow.Kaiin_Name}　様";

				// 医療機関名, 送付先住所
				IryoKikan ik = AppGlobal.IryoKikans.Get(kin.XRow.ID_Iryokikan);
				if (ik != null)
				{
					kikanname = ik.XRow.IRK_Name_Null;
					addr1 = $"{ik.XRow.IRK_Addr1_Null}";
					addr2 = $"{ik.XRow.IRK_Addr2_Null}";
				}

				// 送付先住所(自宅指定の場合)
				if (kin.XRow.Kaiin_BunshoSofusaki == false)
				{
					addr1 = $"{kin.XRow.Kaiin_Addr1}";
					addr2 = $"{kin.XRow.Kaiin_Addr2}";
				}

				title = $"年間会費徴収予定通知書";

				if (maxpages.ContainsKey(kin.ID) == true && maxpages[kin.ID] > 1)
				{
					pageno = $"{row[F_Page]}/{maxpages[kin.ID]}";
					//pageno = $"-{e.Page}-"; // 現行帳票踏襲の場合
				}
			}

			// 会員情報
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldCode, cd);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldPost, post);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldAddr1, addr1);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldAddr2, addr2);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldNameKikan, kikanname);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldName, name);

			// タイトル
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldTitle, title);

			// 年表示
			string year = $"{AppSDate.GetYearSeireki(SelectedDateYM)}年分";
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldDateYear, year);

			// 月分
			//string date = AppSDate.GetYearMonth(SelectedDateYM)+"分";
			//setFieldValue(rep, CRep10_KaihiYoteiYear.FFldDateYear, date);

			// 会社名,TEL,FAX
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldCompanyName, AppGlobal.Basic.BAS_Name);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldCompanyTel, "TEL:" + AppGlobal.Basic.BAS_Tel1);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldCompanyFax, "FAX:" + AppGlobal.Basic.BAS_Fax);

			// 会費合計(列)
			for (int j = 1; j <= 12; j++)
			{
				//¶ 2027/01/01 CC 空欄にするのは、行と同じく対象月より前の月だけ。金額の無い月は 0 を出す（QA-124）
				if (j >= selectedMonth)
				{
					if (dics_costTotalMonth[kin.CD].TryGetValue(j, out Decimal? dec))
					{
						setCost_zero(rep, repCostsColTotalField[j - 1], dec);
					}
					else
					{
						setCost_zero(rep, repCostsColTotalField[j - 1], 0); // 0表示
					}
				}
				else
				{
					setFieldValue(rep, repCostsColTotalField[j - 1], ""); // 空欄
				}
			}

			// 会費合計
			setCost_zero(rep, CRep10_KaihiYoteiYear.FFldCostTotal, dics_costTotal[kin.CD]);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldCostTotalDisp, $"{Cast.Decimal(dics_costTotal[kin.CD]).ToString("#,##0")}円");

			// 扱銀行
			string lblbank1 = "扱銀行 １．"; // #6268 ラベルは常時表示
			string bankname1 = "";
			string bankshitenname1 = "";
			string bankkozatype1 = "";
			string bankkozano1 = "";
			string lblbank2 = "扱銀行 ２．";
			string bankname2 = "";
			string bankshitenname2 = "";
			string bankkozatype2 = "";
			string bankkozano2 = "";
			string lblbank3 = "扱銀行 ３．";
			string bankname3 = "";
			string bankshitenname3 = "";
			string bankkozatype3 = "";
			string bankkozano3 = "";
			string lblbank9 = "扱銀行 ９．";
			string bankname9 = "";
			//string bankgenkintxt = ""; // 使用しないかも

			for (int i = 0; i < dics_shiharaiKoza[kin.CD].Count; i++)
			{
				//¶ 2026/12/31 CC 銀行コードマスタに無い銀行・支店でも、登録のある値は出し、名称には印を出す（QA-009）
				ReportCommon.KozaInfo koza = ReportCommon.GetKoza(kin.XRow, dics_shiharaiKoza[kin.CD][i]);

				switch (dics_shiharaiKoza[kin.CD][i])
				{
					case eShiharai.Koza1:
						//lblbank1 = "扱銀行 １．";
						bankname1 = koza.BankName;
						bankshitenname1 = koza.ShitenName;
						bankkozatype1 = enumKbn.DTypeKoza[(int)koza.KozaType];
						bankkozano1 = koza.KozaNo;
						break;

					case eShiharai.Koza2:
						//lblbank2 = "扱銀行 ２．";
						bankname2 = koza.BankName;
						bankshitenname2 = koza.ShitenName;
						bankkozatype2 = enumKbn.DTypeKoza[(int)koza.KozaType];
						bankkozano2 = koza.KozaNo;
						break;

					case eShiharai.Koza3:
						//lblbank3 = "扱銀行 ３．";
						bankname3 = koza.BankName;
						bankshitenname3 = koza.ShitenName;
						bankkozatype3 = enumKbn.DTypeKoza[(int)koza.KozaType];
						bankkozano3 = koza.KozaNo;
						break;

					case eShiharai.Genkin: // #6268
						//lblbank9 = "扱銀行 ９．";
						bankname9 = "現金";
						//bankgenkintxt = "※扱銀行 ９．は現金支払を示す"; // 注釈文言でも対応できるように準備
						break;
				}
			}

			// --扱銀行1--
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBanklbl1, lblbank1);

			// 銀行名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep10_KaihiYoteiYear.FFldBankName1];
			if (bankname1.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankName1, bankname1);

			// 銀行支店名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep10_KaihiYoteiYear.FFldBankShitenName1];
			if (bankshitenname1.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankShitenName1, bankshitenname1);

			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankType1, bankkozatype1);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankNo1, bankkozano1);

			// --扱銀行2--
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBanklbl2, lblbank2);

			// 銀行名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep10_KaihiYoteiYear.FFldBankName2];
			if (bankname2.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankName2, bankname2);

			// 銀行支店名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep10_KaihiYoteiYear.FFldBankShitenName2];
			if (bankshitenname2.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankShitenName2, bankshitenname2);

			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankType2, bankkozatype2);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankNo2, bankkozano2);

			// --扱銀行3--
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBanklbl3, lblbank3);

			// 銀行名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep10_KaihiYoteiYear.FFldBankName3];
			if (bankname3.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankName3, bankname3);

			// 銀行支店名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep10_KaihiYoteiYear.FFldBankShitenName3];
			if (bankshitenname3.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankShitenName3, bankshitenname3);

			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankType3, bankkozatype3);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankNo3, bankkozano3);

			// --扱銀行9--
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBanklbl4, lblbank9);
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankName4, bankname9);
			//setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBanklblTxt, bankgenkintxt);

			// 発行日
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldDateOut, $"{DateTime.Now:yyyy年MM月dd日 発行}");

			// ページ番号
			setFieldValue(rep, CRep10_KaihiYoteiYear.FFldPage, pageno);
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

			if (row[F_KaihiName] != DBNull.Value) // 会費名が空なら空行とみなす
			{
				setFieldValue(rep, CRep10_KaihiYoteiYear.FFldKaihiName, row[F_KaihiName]);
				// 会費1-12月 対象月以降は金額表示
				for (int j = 1; j <= 12; j++)
				{
					if (j >= selectedMonth)
					{
						setCost_zero(rep, repCostsField[j - 1], row[F_Costs[j - 1]]);
					}
					else
					{
						setCost(rep, repCostsField[j - 1], row[F_Costs[j - 1]]); // 空欄用
					}
				}
				setCost_zero(rep, CRep10_KaihiYoteiYear.FFldCostRowTotal, row[F_CostTotalKaihi]);

				setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankIdx, row[F_BankIdx]);
			}
			else
			{
				// 各項目に空をセット
				setFieldValue(rep, CRep10_KaihiYoteiYear.FFldKaihiName, "");
				for (int j = 1; j <= 12; j++)
				{
					setFieldValue(rep, repCostsField[j - 1], "");
				}
				setFieldValue(rep, CRep10_KaihiYoteiYear.FFldCostRowTotal, "");

				setFieldValue(rep, CRep10_KaihiYoteiYear.FFldBankIdx, "");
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
		/// 金額表示の編集 (0表示なし)
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="val">金額</param>
		void setCost(RepReport rep, string fldname, object val)
		{
			string cost = "";

			if (val != null)
			{
				cost = $"{Cast.Decimal(val).ToString("#,###")}";
			}

			setCostText(rep, fldname, cost);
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

			setCostText(rep, fldname, cost);
		}

		//¶ 2027/01/01 CC 追加（QA-125）
		/// <summary>
		/// 金額の欄に文字を入れ、1 行に収まらなければ、字を小さくする
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="cost">表示する金額</param>
		void setCostText(RepReport rep, string fldname, string cost)
		{
			setFieldValue(rep, fldname, cost);
			costFitter.Fit(getField(rep, fldname));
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

		/// <summary>
		/// 列合計のDictionaryセット
		/// </summary>
		void AddFee(SortedDictionary<int, Dictionary<int, Decimal?>> dics, int memberId, int month, decimal? fee)
		{
			// ① 会員ID(key)がまだ存在しない場合は、月別Dictionaryを新規作成して登録
			if (!dics.TryGetValue(memberId, out Dictionary<int, decimal?> monthlyFeeDics))
			{
				monthlyFeeDics = new Dictionary<int, decimal?>();
				dics[memberId] = monthlyFeeDics;
			}

			// ② 該当月(key)がまだ存在しない場合は 0 として初期化、存在する場合は加算
			if (monthlyFeeDics.TryGetValue(month, out decimal? currentFee))
			{
				monthlyFeeDics[month] = currentFee + fee;
			}
			else
			{
				monthlyFeeDics[month] = fee;
			}
		}
	}
}

