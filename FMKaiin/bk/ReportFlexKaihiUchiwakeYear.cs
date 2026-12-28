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
	/// [作成者 tanaka]
	/// 年会費内訳書
	/// </summary>
	public class ReportFlexKaihiUchiwakeYear
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepKaihiFilename}";

		/// <summary>OP前・OP後サイン（右上の赤い丸囲みの文字）。初期値は「出さない」</summary>
		public ReportFlexCommon.eOpSign OpSign { get; set; }

		private int LINE_MAX_PAGE = 17; //¶ 2026/12/22 CC 14 → 17。レイアウト（Kaihi.flxr）のヘッダーとフッターを詰めたので、17 行で 1 ページに収まる

		/// <summary>選択中の年</summary>
		public DateTime SelectedDateYear { get; set; }
		/// <summary>出力するビュー</summary>
		public DBView OutView { get; private set;}

		// 出力用DataTableのカラム
		const string F_Line		= "F_Line";
		const string F_Page		= "F_Page";
		const string F_ID_Kaiin = "F_ID_Kaiin";
		const string F_KaihiName = "F_KaihiName";
		const string F_Cost	= "F_Cost";
		const string F_BankIdx	= "F_BankIdx";
		const string F_Biko	= "F_Biko";

		/// <summary>会員ごと最大ページ数</summary>
		Dictionary<int, int> maxpages;

		DBView dvKaiinKaihi;
		DBView dvKaiin;

		SortedDictionary<int, List<eShiharai>> dics_shiharaiKoza;
		SortedDictionary<int, decimal?> dics_costTotal;

		/// <summary>
		/// 会費管理クラス(明細1行)
		/// </summary>
		class KaihiData
		{
			public Kaiin Kaiin;
			public string KaihiName;
			public decimal? Cost;
			public int BankIdx;
			public string Biko;

			/// <summary>
			/// コンストラクタ
			/// </summary>
			public KaihiData()
			{
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportFlexKaihiUchiwakeYear()
		{
		}

		/// <summary>
		/// 出力用ビュー作成
		/// <param name="fromId">出力対象会員From</param>
		/// <param name="toId">出力対象会員To</param>
		/// <param name="fromZaiseki">出力対象在籍区分From</param>
		/// <param name="toZaiseki">出力対象在籍区分To</param>
		/// <param name="fromUchiwake">出力対象月別会費内訳From</param>
		/// </summary>
		public void CreateView(object fromId = null, object toId = null, object fromZaiseki = null, object toZaiseki = null, object fromUchiwake = null)
		{
			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Line, typeof(int));
			dt.Columns.Add(F_Page, typeof(int));
			dt.Columns.Add(F_ID_Kaiin, typeof(int));
			dt.Columns.Add(F_KaihiName, typeof(string));
			dt.Columns.Add(F_Cost, typeof(string));
			dt.Columns.Add(F_BankIdx, typeof(string));
			dt.Columns.Add(F_Biko, typeof(string));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaiin},{F_Page},{F_Line}");

			dvKaiinKaihi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_kaiin_kaihi}"));
			dvKaiinKaihi.SortQuery($"{t_kaiin_kaihi.FID_Kaiin}, {t_kaiin_kaihi.FID_Kaihi}");

			//¶ 2026/12/07 CC 対象年（1～12 月）の会費調整を読む（年間会費徴収予定通知書と同じ扱い）
			DateTime taishoDateFrom = new DateTime(SelectedDateYear.Year, 1, 1);
			DateTime taishoDateTo = taishoDateFrom.AddYears(1);
			DBView dvKaiinChosei = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_kaiin_chosei} WHERE {TableProp.t_kaiin_chosei}.{t_kaiin_chosei.FKCS_DateYM} >= #{taishoDateFrom}# AND {TableProp.t_kaiin_chosei}.{t_kaiin_chosei.FKCS_DateYM} < #{taishoDateTo}#"));
			dvKaiinChosei.SortQuery($"{t_kaiin_chosei.FID_Kaiin}, {t_kaiin_chosei.FKCS_DateYM}, {t_kaiin_chosei.FID_Kaihi}");

			// 会員-会費にデータあり
			if (dvKaiinKaihi.Count > 0 || dvKaiinChosei.Count > 0) //¶ 2026/12/07 CC 調整だけの会員も出す
			{
				string where_kaiin = $"1 = 1";

				Kaiin fromKaiin = AppGlobal.Kaiins.Get(Cast.Int(fromId));
				Kaiin toKaiin	= AppGlobal.Kaiins.Get(Cast.Int(toId));

				// コードの指定が降順の場合の対応
				if (fromKaiin != null && toKaiin != null && fromKaiin.CD > toKaiin.CD)
				{
					Kaiin kai	= fromKaiin;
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
				if (toZai != 0)   where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_TypeZaiseki} <= {toZai}";

				// --enumで実装した版--
				//eTypeZaiseki fromZai = (eTypeZaiseki)fromZaiseki;
				//eTypeZaiseki toZai = (eTypeZaiseki)toZaiseki;

				//// コードの指定が降順の場合の対応
				//if (fromZai != eTypeZaiseki.None && toZai != eTypeZaiseki.None && (int)fromZai > (int)toZai)
				//{
				//	eTypeZaiseki zai = fromZai;
				//	fromZai = toZai;
				//	toZai = zai;
				//}

				//if (fromZai != eTypeZaiseki.None) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_TypeZaiseki} >= {(int)fromZai}";
				//if (toZai != eTypeZaiseki.None) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_TypeZaiseki} <= {(int)toZai}";
				// ----

				// 条件:月別会費内訳 2択のため選択した対象のみ。コントロールは1つ。両方出す場合は空欄で。
				if (fromUchiwake != null) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_KaihiUchiwake} = {fromUchiwake}";

				// 会員情報
				dvKaiin = new DBView(AppGlobal.DB.FillQuery($"SELECT {TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin} FROM {TableProp.t_kaiin} WHERE {where_kaiin}"));

				// 会員別に集計しておく
				SortedDictionary<int, List<KaihiData>> dics  = new SortedDictionary<int, List<KaihiData>>();
				dics_shiharaiKoza = new SortedDictionary<int, List<eShiharai>>();
				dics_costTotal = new SortedDictionary<int, decimal?>();

				maxpages = new Dictionary<int, int>();

				AppSDate.GetYearMonth(SelectedDateYear);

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
							dics_costTotal.Add(kin.CD, new decimal());
						}

						KaihiData kd;

						int selectYm = Cast.Int(AppSDate.GetYearMonthSeirekiSlash(SelectedDateYear).Replace("/", ""));
						// 入会月の算出 #6246
						int monthNyukai = 0;
						int nyukaiYm = Cast.Int(AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateNyukai).Replace("/", ""));
						if (AppSDate.GetYearSeireki(SelectedDateYear) == AppSDate.GetYearSeireki(kin.XRow.Kaiin_DateNyukai))
						{
							string nyukai_ym = AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateNyukai);
							monthNyukai = Cast.Int(nyukai_ym.Substring(nyukai_ym.Length - 2));
						}
						else if (selectYm < nyukaiYm) // #6270
						{
							monthNyukai = 13; // 入会年月以前の対象年月の場合、1～12より大きい値をセット
						}

						// 退会月の算出 #6246考慮漏れ
						// ※在籍区分:退会 かつ 退会年月日:値あり 以外は考慮しない
						int monthTaikai = 13;
						int taikaiYm = Cast.Int(AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateTaikai).Replace("/", ""));
						if (kin.XRow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai && kin.XRow.Kaiin_DateTaikai_Null != null &&
							AppSDate.GetYearSeireki(SelectedDateYear) == AppSDate.GetYearSeireki(kin.XRow.Kaiin_DateTaikai))
						{
							string taikai_ym = AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateTaikai);
							monthTaikai = Cast.Int(taikai_ym.Substring(taikai_ym.Length - 2));
						}
						else if (kin.XRow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai && kin.XRow.Kaiin_DateTaikai_Null != null && selectYm > taikaiYm) // #6270 //¶ 2026/12/25 CC 退会年月日が空の会員は対象外にする（空だと taikaiYm が 101 になり、全員が退会後の扱いで金額が 0 になっていた）
						{
							monthTaikai = 0; // 退会年月以降の対象年月の場合、1～12より小さい値をセット
						}

						//¶ 2026/12/23 CC 会費調整は、調整の行を作らず、同じ会費の行の金額に入れる（調整がある月は、月額の代わりに調整の金額。引落データ作成と同じ規則。利用者の指示）。
						//¶ 2026/12/23 CC 対象年の会員の調整を、会費コード → 年月の順に読み、会費・月ごとの金額（キーは 会費ID_月。同じ会費・月に 2 件以上あれば合計）にまとめる
						dvKaiinChosei.RowFilterQuery($"{t_kaiin_chosei.FID_Kaiin} = {kin.ID}");
						List<t_kaiin_chosei> choseis = new List<t_kaiin_chosei>();
						for (int k = 0; k < dvKaiinChosei.Count; k++)
						{
							choseis.Add(new t_kaiin_chosei(dvKaiinChosei[k]));
						}
						choseis = choseis.OrderBy(x => { Kaihi c = AppGlobal.Kaihis.Get(x.ID_Kaihi); return c == null ? int.MaxValue : c.CD; }).ThenBy(x => x.KCS_DateYM).ToList();

						Dictionary<string, decimal> choseiCosts = new Dictionary<string, decimal>();
						for (int k = 0; k < choseis.Count; k++)
						{
							string ckey = $"{choseis[k].ID_Kaihi}_{choseis[k].KCS_DateYM.Month}";
							if (choseiCosts.ContainsKey(ckey) == false)
							{
								choseiCosts.Add(ckey, 0m);
							}
							choseiCosts[ckey] += choseis[k].KCS_Cost;
						}

						//¶ 2026/12/23 CC 行を作った会費（会員の会費設定にある会費）。調整を入れるのは、その会費の最初の行だけ
						HashSet<int> settingKaihiIDs = new HashSet<int>();

						// 参加医会データ
						//¶ 2026/12/22 CC 会費コードの順に出す（以前は会員への登録順）
						List<Kaihi> sortedKaihis = kin.Kaihis.OrderBy(x => x.CD).ToList();
						for (int k = 0; k < sortedKaihis.Count; k++)
						{
							// 会費情報の格納
							kd = new KaihiData();
							kd.Kaiin = kin;
							kd.KaihiName = sortedKaihis[k].XRow.Kaihi_Name_Null;

							bool firstRow = (settingKaihiIDs.Contains(sortedKaihis[k].ID) == false);
							settingKaihiIDs.Add(sortedKaihis[k].ID);

							kd.Cost = 0;
							for (int j = 1; j <= 12; j++)
							{
								string ckey = $"{sortedKaihis[k].ID}_{j}";
								if (choseiCosts.ContainsKey(ckey) == true)
								{
									//¶ 2026/12/23 CC 調整がある月は、月額の代わりに調整の金額を足す（入会・退会の月には左右されない。以前の調整の行と同じ扱い）
									if (firstRow == true)
									{
										kd.Cost += choseiCosts[ckey];
									}
								}
								else
								// #6246 指定年の入会者の場合、入会月以前は加算しない
								//       指定年の退会者の場合、退会月以降は加算しない
								if (j >= monthNyukai && j <= monthTaikai)
								{
									kd.Cost += sortedKaihis[k].GetCost(j); // 年合計
								}
							}
							kd.BankIdx = (int)kin.GetShiharai(sortedKaihis[k].ID);
							kd.Biko = sortedKaihis[k].XRow.Kaihi_Biko;

							// 会員ごと会費リスト追加
							dics[kin.CD].Add(kd);

							// 支払方法リストの処理
							if (dics_shiharaiKoza[kin.CD].Contains(kin.GetShiharai(sortedKaihis[k].ID)) == false)
							{
								dics_shiharaiKoza[kin.CD].Add(kin.GetShiharai(sortedKaihis[k].ID));
							}

							// 会費合計の処理
							dics_costTotal[kin.CD] += kd.Cost;
						}

						//¶ 2026/12/23 CC 会費設定にない会費の調整だけ、行を足す（会費ごとに 1 行で、対象年の合計。扱銀行は、その会費の最初の調整の支払方法）
						Dictionary<int, KaihiData> extraRows = new Dictionary<int, KaihiData>();
						for (int k = 0; k < choseis.Count; k++)
						{
							t_kaiin_chosei crow = choseis[k];

							if (settingKaihiIDs.Contains(crow.ID_Kaihi) == true)
							{
								continue;
							}

							if (extraRows.ContainsKey(crow.ID_Kaihi) == false)
							{
								Kaihi kh = AppGlobal.Kaihis.Get(crow.ID_Kaihi);

								kd = new KaihiData();
								kd.Kaiin = kin;
								kd.KaihiName = kh == null ? "" : kh.XRow.Kaihi_Name_Null;
								kd.Cost = 0;
								kd.BankIdx = (int)crow.KCS_Shiharai;
								kd.Biko = "";
								extraRows.Add(crow.ID_Kaihi, kd);

								dics[kin.CD].Add(kd);

								if (dics_shiharaiKoza[kin.CD].Contains(crow.KCS_Shiharai) == false)
								{
									dics_shiharaiKoza[kin.CD].Add(crow.KCS_Shiharai);
								}
							}

							extraRows[crow.ID_Kaihi].Cost += crow.KCS_Cost;
							dics_costTotal[kin.CD] += crow.KCS_Cost;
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
							nrow[F_Cost] = kd.Cost;
							nrow[F_BankIdx] = kd.BankIdx;
							nrow[F_Biko] = kd.Biko;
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

			ReportFlex.ReportInfo repinfo = new ReportFlex.ReportInfo
												(
													ReportFile,
													ReportProp.CRep05_KaihiUchiwakeYear,
													"年会費内訳書",
													LINE_MAX_PAGE,
													OutView
												);

			repinfo.StartPage		+= Repinfo_StartPage;
			repinfo.StartSection	+= Repinfo_StartSection;
			repinfo.PrintSection	+= Repinfo_PrintSection;
			repinfo.EndPage			+= Repinfo_EndPage;

			//¶ 2026/12/22 CC OP前・OP後サイン。右上の「コード:」（下線が 542）の下。直径 850（約 15mm）
			repinfo.OpSign = new ReportFlexCommon.OpSignInfo(OpSign, SectionTypeEnum.PageHeader, 8810, 620, 850);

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
				//¶ 2026/12/15 CC C1 の版として bk へ移した。プレビューは、C1 のビューアを持つ古い画面（FormReportPreview）で開く
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportKaihiUchiwakeYear が使う画面になったため）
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

			TextField f;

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

				//¶ 2026/12/07 CC 対象年を入れる（会費月別内訳の「令和08年12月　会費内訳」にそろえ、年月の書式から年までを使う）
				string ym = AppSDate.GetYearMonth(SelectedDateYear);
				title = $"{ym.Substring(0, ym.IndexOf('年') + 1)}分　会費内訳";

				if (maxpages.ContainsKey(kin.ID) == true && maxpages[kin.ID] > 1)
				{
					pageno = $"{row[F_Page]}/{maxpages[kin.ID]}";
					//pageno = $"-{e.Page}-"; // 現行帳票踏襲の場合
				}
			}

			// 会員情報
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldCode, cd);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldPost, post);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldAddr1, addr1);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldAddr2, addr2);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldNameKikan, kikanname);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldName, name);

			// タイトル
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldTitle, title);

			// 年表示
			//string year = $"{AppSDate.GetYearSeireki(SelectedDateYear)}年分";
			//setFieldValue(rep, CRep.FFldDate, year);

			// 会社名,TEL,FAX
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldCompanyName, AppGlobal.Basic.BAS_Name);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldCompanyTel, "TEL:" + AppGlobal.Basic.BAS_Tel1);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldCompanyFax, "FAX:" + AppGlobal.Basic.BAS_Fax);

			// 会費合計
			setCost_zero(rep, CRep05_KaihiUchiwakeYear.FFldCostTotal, dics_costTotal[kin.CD]);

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
				t_bank_code bank;

				switch (dics_shiharaiKoza[kin.CD][i])
				{
					case eShiharai.Koza1:
						bank = AppGlobal.BankCodeMg.GetBankCodeRow(kin.XRow.Kaiin_BankCode1_Null, kin.XRow.Kaiin_BankShitenCode1_Null);
						if (bank != null)
						{
							//lblbank1 = "扱銀行 １．";
							bankname1 = bank.BCD_FullName;
							bankshitenname1 = bank.BCD_NameShiten;
							bankkozatype1 = enumKbn.DTypeKoza[(int)kin.XRow.Kaiin_BankKozaType1];
							bankkozano1 = kin.XRow.Kaiin_BankKozaNo1.PadLeft(7, '0');

						}
						break;

					case eShiharai.Koza2:
						bank = AppGlobal.BankCodeMg.GetBankCodeRow(kin.XRow.Kaiin_BankCode2_Null, kin.XRow.Kaiin_BankShitenCode2_Null);
						if (bank != null)
						{
							//lblbank2 = "扱銀行 ２．";
							bankname2 = bank.BCD_FullName;
							bankshitenname2 = bank.BCD_NameShiten;
							bankkozatype2 = enumKbn.DTypeKoza[(int)kin.XRow.Kaiin_BankKozaType2];
							bankkozano2 = kin.XRow.Kaiin_BankKozaNo2.PadLeft(7, '0');
						}
						break;

					case eShiharai.Koza3:
						bank = AppGlobal.BankCodeMg.GetBankCodeRow(kin.XRow.Kaiin_BankCode3_Null, kin.XRow.Kaiin_BankShitenCode3_Null);
						if (bank != null)
						{
							//lblbank3 = "扱銀行 ３．";
							bankname3 = bank.BCD_FullName;
							bankshitenname3 = bank.BCD_NameShiten;
							bankkozatype3 = enumKbn.DTypeKoza[(int)kin.XRow.Kaiin_BankKozaType3];
							bankkozano3 = kin.XRow.Kaiin_BankKozaNo3.PadLeft(7, '0');
						}
						break;

					case eShiharai.Genkin: // #6268
						//lblbank9 = "扱銀行 ９．";
						bankname9 = "現金";
						//bankgenkintxt = "※扱銀行 ９．は現金支払を示す"; // 注釈文言でも対応できるように準備
						break;
				}
			}

			// --扱銀行1--
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBanklbl1, lblbank1);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep05_KaihiUchiwakeYear.FFldBankName1];
			if (bankname1.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankName1, bankname1);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep05_KaihiUchiwakeYear.FFldBankShitenName1];
			if (bankshitenname1.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankShitenName1, bankshitenname1);

			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankType1, bankkozatype1);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankNo1, bankkozano1);

			// --扱銀行2--
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBanklbl2, lblbank2);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep05_KaihiUchiwakeYear.FFldBankName2];
			if (bankname2.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankName2, bankname2);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep05_KaihiUchiwakeYear.FFldBankShitenName2];
			if (bankshitenname2.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankShitenName2, bankshitenname2);

			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankType2, bankkozatype2);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankNo2, bankkozano2);

			// --扱銀行3--
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBanklbl3, lblbank3);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep05_KaihiUchiwakeYear.FFldBankName3];
			if (bankname3.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankName3, bankname3);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep05_KaihiUchiwakeYear.FFldBankShitenName3];
			if (bankshitenname3.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankShitenName3, bankshitenname3);

			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankType3, bankkozatype3);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankNo3, bankkozano3);

			// --扱銀行9--
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBanklbl4, lblbank9);
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankName4, bankname9);
			//setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBanklblTxt, bankgenkintxt);

			// 発行日
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldDateOut, $"{DateTime.Now:yyyy年MM月dd日}");

			// ページ番号
			setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldPage, pageno);
		}

		private void Repinfo_StartSection(object sender, ReportFlex.ReportEventArgsEx e)
		{
			C1FlexReport rep = (C1FlexReport)sender;

			int lineNo = (e.Page - 1) * LINE_MAX_PAGE + e.Line;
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

			int lineNo = (e.Page - 1) * LINE_MAX_PAGE + e.Line;

			C1FlexReport rep = (C1FlexReport)sender;

			DataRow row = OutView[lineNo].Row;

			if (row[F_KaihiName] != DBNull.Value) // 会費名が空なら空行とみなす
			{
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldKaihiName, row[F_KaihiName]);
				setCost_zero(rep, CRep05_KaihiUchiwakeYear.FFldCost, row[F_Cost]);
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankIdx, row[F_BankIdx]);
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBiko, row[F_Biko]);
			}
			else
			{
				// 各項目に空をセット
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldKaihiName, "");
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldCost, "");
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBankIdx, "");
				setFieldValue(rep, CRep05_KaihiUchiwakeYear.FFldBiko, "");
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
		/// 金額表示の編集 (0表示なし)
		/// </summary>
		/// <param name="rep"></param>
		/// <param name="fldname"></param>
		/// <param name="dec"></param>
		void setCost(C1FlexReport rep, string fldname, object val)
		{
			string cost = "";

			if (val != null)
			{
				cost = $"{Cast.Decimal(val).ToString("#,###")}";
			}

			setFieldValue(rep, fldname, cost);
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

