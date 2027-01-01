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
	/// 年間会費徴収明細書
	/// </summary>
	public class ReportChoshuMeisaiYear
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepHikiotoshiFilename}";

		private int LINE_MAX_PAGE = 15;

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYM { get; set; } // 呼出し時にセットしておく

		/// <summary>出力するビュー</summary>
		public DBView OutView { get; private set;}

		// 出力用DataTableのカラム
		const string F_Line		= "F_Line";
		const string F_Page		= "F_Page";
		const string F_ID_Kaiin = "F_ID_Kaiin";
		const string F_Shiharai = "F_Shiharai"; // 支払方法
		const string F_ID_Kaihi = "F_ID_Kaihi";
		const string F_CD_Kaiin = "F_CD_Kaiin";
		const string F_KaihiName = "F_KaihiName";
		static readonly string[] F_Costs = { "F_Cost1", "FCost2", "F_Cost3", "F_Cost4", "F_Cost5", "F_Cost6",
											 "F_Cost7", "F_Cost8", "F_Cost9", "F_Cost10", "F_Cost11", "F_Cost12",};
		const string F_CostTotalKaihi = "F_CostTotalKaihi"; // 行の合計

		/// <summary>
		/// 帳票-月額field名
		/// </summary>
		string[] repCostsField;
		string[] repCostsColTotalField;

		//¶ 2027/01/01 CC 追加（QA-125）
		/// <summary>金額を、欄の中で 1 行に収める</summary>
		readonly ReportCommon.OneLineFitter costFitter = new ReportCommon.OneLineFitter();

		/// <summary>会員ごと最大ページ数</summary>
		//Dictionary<int, int> maxpages;
		Dictionary<ShukeiKey, int> maxpages;

		/// <summary>会費マスターに無い会費の行があるか（CreateView で調べる）</summary>
		bool hasNoKaihi = false; //¶ 2026/12/31 CC 追加（QA-179）

		DBView dvHikiotoshi;
		DBView dvKaiin;

		/// <summary>dvHikiotoshi の行を、会員 ID ごとに分けたもの（中の順は dvHikiotoshi と同じ）</summary>
		ILookup<int?, t_hikiotoshi> hikiotoshiByKaiin; //¶ 2027/01/01 CC 追加（QA-135）

		Dictionary<ShukeiKey, Decimal?> dics_costTotal; // 会員,支払方法別の総合計
		Dictionary<ShukeiKey, Dictionary<int, Decimal?>> dics_costTotalMonth; // 会員,支払方法別の月別合計 <key, <月, 費用>>

		Dictionary<int, int> dics_monthNyukai; // <会員CD, 入会月> 出力対象年に該当なければ月=0
		Dictionary<int, int> dics_monthTaikai; // <会員CD, 退会月> 出力対象年に該当なければ月=13

		/// <summary>
		/// 集計用Keyクラス(会員CD,支払方法)
		/// </summary>
		class ShukeiKey : IEquatable<ShukeiKey>
		{
			public int CD_Kaiin { get; }
			public int shiharaiInfo { get; }

			public ShukeiKey(int cdKaiin, int shiharai)
			{
				CD_Kaiin = cdKaiin;
				shiharaiInfo = shiharai;
			}

			// 以下実装がないと、複合keyの値比較ができない
			// ※Dictionaryはクラスのインスタンスを"参照"で比較するため、変数が同値である別インスタンスは不一致となる
			public bool Equals(ShukeiKey other)
			{
				return other != null
					&& CD_Kaiin == other.CD_Kaiin
					&& shiharaiInfo == other.shiharaiInfo;
			}

			public override bool Equals(object obj)
			{
				return Equals(obj as ShukeiKey);
			}

			public override int GetHashCode()
			{
				unchecked
				{
					return (CD_Kaiin * 397) ^ shiharaiInfo;
				}
			}
		}

		/// <summary>
		/// 引落管理クラス(明細1行)
		/// </summary>
		class HikiotoshiData
		{
			public Kaiin Kaiin;
			public int ID_Kaihi; // 内部処理用
			public int CD_Kaihi; // 内部処理用
			public string KaihiName;
			public Dictionary<int, Decimal?> dics_cost; // 月額
			public decimal? CostTotalKaihi;

			/// <summary>
			/// コンストラクタ
			/// </summary>
			public HikiotoshiData()
			{
				dics_cost = new Dictionary<int, Decimal?>();
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportChoshuMeisaiYear()
		{
			repCostsField = new string[]
			{
				CRep16_ChoshuMeisaiYear.FFldCost1,  CRep16_ChoshuMeisaiYear.FFldCost2,
				CRep16_ChoshuMeisaiYear.FFldCost3,  CRep16_ChoshuMeisaiYear.FFldCost4,
				CRep16_ChoshuMeisaiYear.FFldCost5,  CRep16_ChoshuMeisaiYear.FFldCost6,
				CRep16_ChoshuMeisaiYear.FFldCost7,  CRep16_ChoshuMeisaiYear.FFldCost8,
				CRep16_ChoshuMeisaiYear.FFldCost9,  CRep16_ChoshuMeisaiYear.FFldCost10,
				CRep16_ChoshuMeisaiYear.FFldCost11, CRep16_ChoshuMeisaiYear.FFldCost12,
			};

			repCostsColTotalField = new string[]
			{
				CRep16_ChoshuMeisaiYear.FFldCostColTotal1,  CRep16_ChoshuMeisaiYear.FFldCostColTotal2,
				CRep16_ChoshuMeisaiYear.FFldCostColTotal3,  CRep16_ChoshuMeisaiYear.FFldCostColTotal4,
				CRep16_ChoshuMeisaiYear.FFldCostColTotal5,  CRep16_ChoshuMeisaiYear.FFldCostColTotal6,
				CRep16_ChoshuMeisaiYear.FFldCostColTotal7,  CRep16_ChoshuMeisaiYear.FFldCostColTotal8,
				CRep16_ChoshuMeisaiYear.FFldCostColTotal9,  CRep16_ChoshuMeisaiYear.FFldCostColTotal10,
				CRep16_ChoshuMeisaiYear.FFldCostColTotal11, CRep16_ChoshuMeisaiYear.FFldCostColTotal12,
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
		/// <param name="progress">進み具合（0 ～ 100 の％）を知らせる処理。知らせなくてよいときは null</param>
		/// </summary>
		/// <remarks>
		/// 進行状況の画面の裏（別スレッド）から呼ばれるので、この中で画面の部品に触らないこと（知らせは <see cref="ReportExec"/> で出す）。
		/// </remarks>
		public void CreateView(object fromId = null, object toId = null, object fromZaiseki = null, object toZaiseki = null, object fromIryoId = null, object toIryoId = null, Action<int> progress = null)
		{
			hasNoKaihi = false;
			int lastPerc = 0;

			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Line, typeof(int));
			dt.Columns.Add(F_Page, typeof(int));
			dt.Columns.Add(F_ID_Kaiin, typeof(int));
			dt.Columns.Add(F_Shiharai, typeof(int));
			dt.Columns.Add(F_ID_Kaihi, typeof(int));
			dt.Columns.Add(F_CD_Kaiin, typeof(int));
			dt.Columns.Add(F_KaihiName, typeof(string));
			for (int i = 0; i < 12; i++)
			{
				dt.Columns.Add(F_Costs[i], typeof(string));
			}
			dt.Columns.Add(F_CostTotalKaihi, typeof(string));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaiin},{F_Page},{F_Line}");

			// 年指定のため、該当年の1月1日を作成
			DateTime taishoDateFrom = new DateTime(SelectedDateYM.Year, 1, 1);
			DateTime taishoDateTo = taishoDateFrom.AddYears(1); // 次年の1月1日 ※Whereでは含まないよう設定

			dvHikiotoshi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_hikiotoshi} WHERE {t_hikiotoshi.FHiki_DateYM} >= #{taishoDateFrom}# AND {t_hikiotoshi.FHiki_DateYM } < #{taishoDateTo}#"));
			dvHikiotoshi.SortQuery($"{t_hikiotoshi.FID_Kaiin}, {t_hikiotoshi.FID_Kaihi}");

			// 対象年に引落データあり
			if (dvHikiotoshi.Count > 0)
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
				dvKaiin.SortQuery($"{t_kaiin.FCD_Kaiin}"); // 会員コード順に参照する

				// 会員,支払方法別に集計の準備
				// Dictionary<支払方法, <会費ID, 引落情報(1-12月)>>
				SortedDictionary<int, Dictionary<int, HikiotoshiData>> dics;

				dics_costTotal = new Dictionary<ShukeiKey, Decimal?>();
				dics_costTotalMonth = new Dictionary<ShukeiKey, Dictionary<int, Decimal?>>();
				dics_monthNyukai = new Dictionary<int, int>();
				dics_monthTaikai = new Dictionary<int, int>();

				maxpages = new Dictionary<ShukeiKey, int>();

				//¶ 2027/01/01 CC 引落データは、先に会員ごとに分けておく。以前は、会員と支払方法の組ごとに、1 年分の全行を絞り込み直していて、
				//¶ 2027/01/01 CC 会員 1,800 人・引落 44,000 行で 1 分を超えていた（QA-135）
				hikiotoshiByKaiin = Enumerable.Range(0, dvHikiotoshi.Count)
					.Select(x => new t_hikiotoshi(dvHikiotoshi[x]))
					.ToLookup(x => x.ID_Kaiin_Null);

				// --会員のループ--
				for (int i = 0; i < dvKaiin.Count; i++)
				{
					//¶ 2027/01/01 CC 進み具合は、ここまで（データベースからの取得）を 50％、会員ごとの集計を 50 ～ 100％ とする（％が変わったときだけ知らせる）
					int perc = 50 + 50 * i / dvKaiin.Count;
					if (progress != null && perc != lastPerc)
					{
						lastPerc = perc;
						progress(perc);
					}

					dics = new SortedDictionary<int, Dictionary<int, HikiotoshiData>>();

					// 会員情報取得
					t_kaiin xrow = new t_kaiin(dvKaiin[i]);
					//Kaiin kin = AppGlobal.Kaiins.Get(xrow.ID_Kaiin);
					Kaiin kin = AppGlobal.Kaiins.GetCode(xrow.CD_Kaiin);

					if (kin != null)
					{
						// 該当会員の 支払方法別の<会費ID, 引落情報(1-12月)>を作成
						createData(kin, dics);
					}

					int page = 1;

					// 出力用DBViewにデータ行を追加
					foreach (var kvp in dics) // key:支払方法
					{
						int shiharai = kvp.Key;

						int line = 0;
						int no = 0;

						//¶ 2026/12/22 CC 会費コードの順に出す（以前は会費 ID の順）
						foreach (var kvp2 in kvp.Value.OrderBy(x => x.Value.CD_Kaihi)) // key:会費ID value:月別会費
						{
							DataRow nrow = null;

							if (no < LINE_MAX_PAGE)
							{
								nrow = dt.NewRow();
								nrow[F_KaihiName] = kvp2.Value.KaihiName;
								for (int j = 1; j <= 12; j++)
								{
									if (kvp2.Value.dics_cost.TryGetValue(j, out Decimal? dec))
									{
										nrow[F_Costs[j - 1]] = kvp2.Value.dics_cost[j];
									}
									else
									{
										nrow[F_Costs[j - 1]] = 0; // 空欄用
									}
								}
								nrow[F_CostTotalKaihi] = kvp2.Value.CostTotalKaihi;

								nrow[F_ID_Kaiin] = kin.ID;
								nrow[F_Shiharai] = shiharai;
								nrow[F_ID_Kaihi] = kvp2.Key;
								nrow[F_CD_Kaiin] = kin.CD;
								nrow[F_Line] = line;
								nrow[F_Page] = page;

								dv.Add(nrow);
								line++;
							}

							no++;
							if (no >= LINE_MAX_PAGE)
							{
								page++;
								line = 0;
								no = 0;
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
							for (int k = line; k < LINE_MAX_PAGE; k++)
							{
								DataRow nrow = dv.NewRow();
								nrow[F_ID_Kaiin] = kin.ID;
								nrow[F_Shiharai] = shiharai;
								nrow[F_Line] = line;
								nrow[F_Page] = page;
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
			}

			// 登録順のまま出力ビューへ反映
			OutView = new DBView(dt);

			// 会員別の最大ページ数を取得 会員ごとページ数にするならidを利用
			for (int i = 0; i < OutView.Count; i++)
			{
				//int id	 = Cast.Int(OutView[i][F_ID_Kaiin]);
				int cd = Cast.Int(OutView[i][F_CD_Kaiin]);
				int shiharai = Cast.Int(OutView[i][F_Shiharai]);
				int page = Cast.Int(OutView[i][F_Page]);
				ShukeiKey key = new ShukeiKey(cd, shiharai);

				if (maxpages.ContainsKey(key) == false)
				{
					maxpages.Add(key, 0);
				}
				maxpages[key] = page;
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
													ReportProp.CRep16_ChoshuMeisaiYear,
													"年間会費徴収明細書",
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

			//¶ 2026/12/31 CC 会費マスターに無い会費の行があることを知らせる（QA-179）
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

			Kaiin kin = AppGlobal.Kaiins.Get(Cast.Int(row[F_ID_Kaiin]));
			int shiharai = Cast.Int(row[F_Shiharai]);
			ShukeiKey key = new ShukeiKey(kin.CD, shiharai);

			string cd = "";
			string name = "";
			string post = "";
			string addr1 = "";
			string addr2 = "";
			string kikanname = "";
			string title = "";
			string pageno = "";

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

				title = $"年間会費徴収明細書";

				if (maxpages.ContainsKey(key) == true && maxpages[key] > 1)
				{
					pageno = $"{row[F_Page]}/{maxpages[key]}";
				}
			}

			// 会員情報
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldCode, cd);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldPost, post);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldAddr1, addr1);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldAddr2, addr2);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldNameKikan, kikanname);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldName, name);

			// タイトル
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldTitle, title);

			// 年表示
			string year = $"{AppSDate.GetYearSeireki(SelectedDateYM)}年分";
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldDateYear, year);

			// 会社名,TEL,FAX
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldCompanyName, AppGlobal.Basic.BAS_Name);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldCompanyTel, "TEL:" + AppGlobal.Basic.BAS_Tel1);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldCompanyFax, "FAX:" + AppGlobal.Basic.BAS_Fax);

			// 会費合計(列)
			for (int i = 1; i <= 12; i++)
			{
				if (i >= dics_monthNyukai[kin.CD] && i <= dics_monthTaikai[kin.CD])
				{
					if (dics_costTotalMonth[key].TryGetValue(i, out Decimal? dec))
					{
						setCost_zero(rep, repCostsColTotalField[i - 1], dec);
					}
					else
					{
						setCost_zero(rep, repCostsColTotalField[i - 1], 0); // 0表示
					}
				}
				else
				{
					setFieldValue(rep, repCostsColTotalField[i - 1], ""); // 空欄
				}
			}

			// 会費合計
			setCost_zero(rep, CRep16_ChoshuMeisaiYear.FFldCostTotal, dics_costTotal[key]);
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldCostTotalDisp, $"{Cast.Decimal(dics_costTotal[key]).ToString("#,##0")}円");

			// 銀行情報
			// 現金の場合は名称空欄。口座登録なしでも空欄。
			//¶ 2026/12/31 CC 銀行コードマスタに無い銀行・支店は、名称に印を出す（QA-178）
			ReportCommon.KozaInfo koza = ReportCommon.GetKoza(kin.XRow, (eShiharai)shiharai);
			string bankname = koza.BankName;
			string bankshitenname = koza.ShitenName;

			RepTextField f;
			// 銀行名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep16_ChoshuMeisaiYear.FFldBankName];
			if (bankname.Length > 11)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldBankName, bankname);

			// 銀行支店名(フォントサイズ調整)
			f = (RepTextField)rep.Fields[CRep16_ChoshuMeisaiYear.FFldBankNameShiten];
			if (bankshitenname.Length > 11)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldBankNameShiten, bankshitenname);

			// 発行日
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldDateOut, $"{DateTime.Now:yyyy年MM月dd日}");

			// ページ番号
			setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldPage, pageno);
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
				int CdKaiin = Cast.Int(row[F_CD_Kaiin]);

				// 会費名
				setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldKaihiName, row[F_KaihiName]);
				// 会費1-12月 有効月は金額表示
				for (int i = 1; i <= 12; i++)
				{
					if (i >= dics_monthNyukai[CdKaiin] && i <= dics_monthTaikai[CdKaiin])
					{
						setCost_zero(rep, repCostsField[i - 1], row[F_Costs[i - 1]]);
					}
					else
					{
						setFieldValue(rep, repCostsField[i - 1], "");
					}
				}
				setCost_zero(rep, CRep16_ChoshuMeisaiYear.FFldCostRowTotal, row[F_CostTotalKaihi]);
			}
			else
			{
				// 各項目に空をセット
				setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldKaihiName, "");
				for (int i = 1; i <= 12; i++)
				{
					setFieldValue(rep, repCostsField[i - 1], "");
				}
				setFieldValue(rep, CRep16_ChoshuMeisaiYear.FFldCostRowTotal, "");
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
		/// <param name="dics">列合計のDictionary</param>
		/// <param name="key">会員CD,支払方法の複合key</param>
		/// <param name="month">該当月 1～12</param>
		/// <param name="fee">任意医会の該当月引落金額</param>
		/// </summary>
		//void AddFee(SortedDictionary<int, Dictionary<int, Decimal?>> dics, int memberId, int month, decimal? fee)
		void AddFee(Dictionary<ShukeiKey, Dictionary<int, Decimal?>> dics, ShukeiKey key, int month, decimal? fee)
		{
			// ① 複合keyがまだ存在しない場合は、月別Dictionaryを新規作成して登録
			if (!dics.TryGetValue(key, out Dictionary<int, decimal?> monthlyFeeDics))
			{
				monthlyFeeDics = new Dictionary<int, decimal?>();
				dics[key] = monthlyFeeDics;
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

		/// <summary>
		/// 該当会員の支払方法-明細行Dictionaryをセット
		/// <param name="kin">会員情報</param>
		/// <param name="dtDics">支払方法-明細行Dictionary 参照渡し</param>
		/// </summary>
		void createData(Kaiin kin, SortedDictionary<int, Dictionary<int, HikiotoshiData>> dtDics)
		{
			// 対象月(入会)
			if (dics_monthNyukai.ContainsKey(kin.CD) == false)
			{
				dics_monthNyukai.Add(kin.CD, 0); // 初期値0
			}
			// 指定年が入会年月日の年である場合、入会月以前を空欄表示 の準備
			//¶ 2026/12/29 CC 年は西暦で比べる（会費年別内訳・年間会費予定表と同じ）。元号つきの文字で比べると、改元のあった年に、同じ年でも元号が違って一致しない
			if (AppSDate.GetYearSeireki(SelectedDateYM) == AppSDate.GetYearSeireki(kin.XRow.Kaiin_DateNyukai))
			{
				string nyukai_ym = AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateNyukai);
				dics_monthNyukai[kin.CD] = Cast.Int(nyukai_ym.Substring(nyukai_ym.Length - 2));
			}
			// 対象月(退会)
			if (dics_monthTaikai.ContainsKey(kin.CD) == false)
			{
				dics_monthTaikai.Add(kin.CD, 13); // 初期値13
			}
			// 指定年が退会年月日の年である場合、退会月以降を空欄表示 の準備
			// ※在籍区分:退会 かつ 退会年月日:値あり 以外は考慮しない
			if (kin.XRow.Kaiin_TypeZaiseki == eTypeZaiseki.Taikai && kin.XRow.Kaiin_DateTaikai_Null != null &&
				AppSDate.GetYearSeireki(SelectedDateYM) == AppSDate.GetYearSeireki(kin.XRow.Kaiin_DateTaikai)) //¶ 2026/12/29 CC 年は西暦で比べる（入会と同じ理由）
			{
				string taikai_ym = AppSDate.GetYearMonthSeirekiSlash(kin.XRow.Kaiin_DateTaikai);
				dics_monthTaikai[kin.CD] = Cast.Int(taikai_ym.Substring(taikai_ym.Length - 2));
			}

			// 支払方法ループ
			foreach (eShiharai hoho in new eShiharai[] { eShiharai.None, eShiharai.Koza1, eShiharai.Koza2, eShiharai.Koza3, eShiharai.Genkin })
			{
				// 会費管理用Dictionary
				Dictionary<int, HikiotoshiData> dics_kaihi = new Dictionary<int, HikiotoshiData>();

				// key値の作成
				ShukeiKey key = new ShukeiKey(kin.CD, (int)hoho);

				// 引落データ（条件の会員+支払方法の行。支払方法が空の行は、どの支払方法にも入れない）
				foreach (t_hikiotoshi tmprow in hikiotoshiByKaiin[kin.ID].Where(x => x.Hiki_Shiharai_Null == (int)hoho))
				{
					if (dtDics.ContainsKey((int)hoho) == false)
					{
						dtDics.Add((int)hoho, new Dictionary<int, HikiotoshiData>());
						dics_costTotal.Add(key, new Decimal());
						dics_costTotalMonth.Add(key, new Dictionary<int, Decimal?>());
					}

					// 引落データの会費情報(コード,名称)
					Kaihi kh = AppGlobal.Kaihis.Get(tmprow.ID_Kaihi);
					if (dics_kaihi.ContainsKey(tmprow.ID_Kaihi) == false)
					{
						dics_kaihi.Add(tmprow.ID_Kaihi, new HikiotoshiData());

						// 引落情報の格納
						dics_kaihi[tmprow.ID_Kaihi].Kaiin = kin;
						dics_kaihi[tmprow.ID_Kaihi].ID_Kaihi = tmprow.ID_Kaihi;
						if (kh != null)
						{
							dics_kaihi[tmprow.ID_Kaihi].CD_Kaihi = kh.CD;
							dics_kaihi[tmprow.ID_Kaihi].KaihiName = kh.XRow.Kaihi_Name_Null;
						}
						else
						{
							//¶ 2026/12/31 CC 会費マスターに無い会費も、会費 ID ごとに 1 行で最後に出し、合計に入れる。
							//¶ 2026/12/31 CC 以前は知らせなしに落としていて、合計が引落データと合わなかった（QA-179）
							dics_kaihi[tmprow.ID_Kaihi].CD_Kaihi = ReportCommon.NoKaihiCD;
							dics_kaihi[tmprow.ID_Kaihi].KaihiName = ReportCommon.NoKaihiName;
							hasNoKaihi = true;
						}
						dics_kaihi[tmprow.ID_Kaihi].CostTotalKaihi = 0; // 行合計の初期化
					}

					// 引落データが何月か
					string selected_ym = AppSDate.GetYearMonthSeirekiSlash(tmprow.Hiki_DateYM);
					int selectedMonth = Cast.Int(selected_ym.Substring(selected_ym.Length - 2));

					if (selectedMonth >= dics_monthNyukai[kin.CD] && selectedMonth <= dics_monthTaikai[kin.CD])
					{
						// 該当会費の該当月へ値をセット
						dics_kaihi[tmprow.ID_Kaihi].dics_cost[selectedMonth] = tmprow.Hiki_Cost; // 月額
						dics_kaihi[tmprow.ID_Kaihi].CostTotalKaihi += tmprow.Hiki_Cost; // 該当月を行合計に含める
						AddFee(dics_costTotalMonth, key, selectedMonth, tmprow.Hiki_Cost); // 該当月の列合計に含める
						dics_costTotal[key] += tmprow.Hiki_Cost; // 全体合計へ1レコードずつ加算
					}
				}

				if (dics_kaihi.Count > 0)
				{
					// 引落データが存在した場合、会員ごと支払方法ごとに会費Dicを追加
					dtDics[(int)hoho] = dics_kaihi;
				}
			}
		}
	}
}

