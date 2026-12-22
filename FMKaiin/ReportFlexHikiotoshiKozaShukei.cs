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
	/// 引落口座別集計表
	/// </summary>
	public class ReportFlexHikiotoshiKozaShukei
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepHikiotoshiFilename}";

		private int LINE_MAX_PAGE = 32;

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYM { get; set; } // 呼出し時にセットしておく

		/// <summary>出力するビュー</summary>
		public DBView OutView { get; private set;}

		// 出力用DataTableのカラム
		const string F_Line		= "F_Line";
		const string F_Page		= "F_Page";
		const string F_ID_Kaihi = "F_ID_Kaihi";
		const string F_KaihiGun = "F_KaihiGun";
		const string F_Kaihi_Name = "F_Kaihi_Name";
		const string F_Kaihi_BankCode = "F_Kaihi_BankCode";
		const string F_Kaihi_BankName = "F_Kaihi_BankName";
		const string F_Kaihi_BankShitenCode = "F_Kaihi_BankShitenCode";
		const string F_Kaihi_BankShitenName = "F_Kaihi_BankShitenName";
		const string F_Kaihi_BankKozaNo = "F_Kaihi_BankKozaNo";
		const string F_Kaihi_BankKozaNameKana = "F_Kaihi_BankKozaNameKana";
		const string F_costHiki = "F_costHiki";

		/// <summary>会員ごと最大ページ数</summary>
		//Dictionary<int, int> maxpages;
		int maxPage = 0;

		DBView dvHikiotoshi;
		DBView dvKaihi;

		/// <summary>
		/// 引落管理クラス(明細1行)
		/// </summary>
		class HikiotoshiData
		{
			public string KaihiGun; // 会費群
			public string Kaihi_Name; // 医会名
			public string Kaihi_BankCode; // 銀行コード
			public string Kaihi_BankName; // 銀行名
			public string Kaihi_BankShitenCode; // 支店コード
			public string Kaihi_BankShitenName; // 支店名
			public string Kaihi_BankKozaNo; // 口座番号
			public string Kaihi_BankKozaNameKana; // 口座名義
			public decimal costHiki; // 引落金額
			public int ID_Kaihi; // 会費ID
			public int CD_Kaihi; // 会費CD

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
		public ReportFlexHikiotoshiKozaShukei()
		{
		}

		/// <summary>
		/// 出力用ビュー作成
		/// <param name="fromId">出力対象会費From</param>
		/// <param name="toId">出力対象会費To</param>
		/// </summary>
		public void CreateView(object fromId = null, object toId = null)
		{
			/// <summary>金額総合計</summary>
			decimal costTotal = 0m;

			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Line, typeof(int));
			dt.Columns.Add(F_Page, typeof(int));
			dt.Columns.Add(F_ID_Kaihi, typeof(int));
			dt.Columns.Add(F_KaihiGun, typeof(string));
			dt.Columns.Add(F_Kaihi_Name, typeof(string));
			dt.Columns.Add(F_Kaihi_BankCode, typeof(string));
			dt.Columns.Add(F_Kaihi_BankName, typeof(string));
			dt.Columns.Add(F_Kaihi_BankShitenCode, typeof(string));
			dt.Columns.Add(F_Kaihi_BankShitenName, typeof(string));
			dt.Columns.Add(F_Kaihi_BankKozaNo, typeof(string));
			dt.Columns.Add(F_Kaihi_BankKozaNameKana, typeof(string));
			dt.Columns.Add(F_costHiki, typeof(string));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaihi},{F_Page},{F_Line}");

			string where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} = #{SelectedDateYM}#"; // 対象年月
			dvHikiotoshi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_hikiotoshi} WHERE {where_hikiotoshi}"));
			dvHikiotoshi.SortQuery($"{t_hikiotoshi.FID_Kaihi}, {t_hikiotoshi.FID_Kaiin}");

			// 対象年月に引落データあり
			if (dvHikiotoshi.Count > 0)
			{
				string where_kaihi = $"1 = 1";

				// 条件:会費マスタ
				//Kaihi fromKaihi = AppGlobal.Kaihis.Get(Cast.Int(fromId));
				//Kaihi toKaihi = AppGlobal.Kaihis.Get(Cast.Int(toId));

				//// コードの指定が降順の場合の対応
				//if (fromKaihi != null && toKaihi != null && fromKaihi.CD > toKaihi.CD)
				//{
				//	Kaihi kh = fromKaihi;
				//	fromKaihi = toKaihi;
				//	toKaihi = kh;
				//}

				//if (fromKaihi != null) where_kaihi += $" AND {TableProp.t_kaihi}.{t_kaihi.FCD_Kaihi} >= {fromKaihi.CD}";
				//if (toKaihi != null) where_kaihi += $" AND {TableProp.t_kaihi}.{t_kaihi.FCD_Kaihi} <= {toKaihi.CD}";

				// 会費情報
				//where_kaihi += $" AND {TableProp.t_kaihi}.{t_kaihi.FKaihi_GunCode} > 0"; // 会費群の条件追加
				//¶ 2026/12/07 CC 次の行で会費群の順に並べるので、会費群の列も読む（無いと並べ替えが例外になる）
				dvKaihi = new DBView(AppGlobal.DB.FillQuery($"SELECT {TableProp.t_kaihi}.{t_kaihi.FCD_Kaihi}, {TableProp.t_kaihi}.{t_kaihi.FKaihi_GunCode} FROM {TableProp.t_kaihi} WHERE {where_kaihi}"));
				dvKaihi.SortQuery($"{t_kaihi.FKaihi_GunCode}, {t_kaihi.FCD_Kaihi}"); // 会費群,会費コード順

				// 会費群別に集計の準備
				// Dictionary<会費群, 引落リスト>
				SortedDictionary<int, List<HikiotoshiData>> dics = new SortedDictionary<int, List<HikiotoshiData>>();
				// Dictionary<会費CD, 引落>
				SortedDictionary<int, HikiotoshiData> dicsEtc = new SortedDictionary<int, HikiotoshiData>(); // 会費群空欄の会費ごと引落データ

				SortedDictionary<int, decimal> dics_costSubtotal = new SortedDictionary<int, decimal>(); // 会費群-小計

				//maxpages = new Dictionary<int, int>();

				// --会費のループ--
				for (int i = 0; i < dvKaihi.Count; i++)
				{
					// 医会会費情報取得
					t_kaihi xrow = new t_kaihi(dvKaihi[i]);
					//Kaihi kih = AppGlobal.Kaihis.Get(xrow.ID_Kaihi);
					Kaihi kih = AppGlobal.Kaihis.GetCode(xrow.CD_Kaihi);

					if (kih != null)
					{
						dvHikiotoshi.RowFilterQuery($"{t_hikiotoshi.FID_Kaihi} = {kih.ID}"); // 条件の医会でフィルタ

						HikiotoshiData hd = new HikiotoshiData();
						hd.costHiki = 0m;

						// 医会会費情報セット
						hd.ID_Kaihi = kih.ID; // 内部用
						hd.CD_Kaihi = kih.CD; // 内部用
						if (kih.XRow.Kaihi_GunCode > 0)
						{
							hd.KaihiGun = Cast.String(kih.XRow.Kaihi_GunCode);
						}
						else
						{
							// 会費群なしの場合、空欄としておく
							// ※帳票仕様的に会費群がない医会は集計/表示しないのかもしれないが、引落情報がある医会は集計・出力する方針で開発。
							hd.KaihiGun = "";
						}
						hd.Kaihi_Name = kih.XRow.Kaihi_Name_Null;

						// 銀行情報セット
						t_bank_code bank;
						bank = AppGlobal.BankCodeMg.GetBankCodeRow(kih.XRow.Kaihi_BankCode_Null, kih.XRow.Kaihi_BankCodeShiten_Null);
						if (bank != null)
						{
							hd.Kaihi_BankCode = Cast.String(kih.XRow.Kaihi_BankCode_Null).PadLeft(4, '0');
							hd.Kaihi_BankName = bank.BCD_FullName;
							hd.Kaihi_BankShitenCode = Cast.String(kih.XRow.Kaihi_BankCodeShiten_Null).PadLeft(3, '0');
							hd.Kaihi_BankShitenName = bank.BCD_NameShiten;
							hd.Kaihi_BankKozaNo = kih.XRow.Kaihi_BankKozaNo.PadLeft(7, '0'); ;
							hd.Kaihi_BankKozaNameKana = kih.XRow.Kaihi_BankKozaNameKana_Null;
						}
						else // 初期値をセット
						{
							hd.Kaihi_BankCode = "0000";
							hd.Kaihi_BankName = "";
							hd.Kaihi_BankShitenCode = "000";
							hd.Kaihi_BankShitenName = "";
							hd.Kaihi_BankKozaNo = "";
							hd.Kaihi_BankKozaNameKana = "";
						}

						// 引落金額の集計
						int j = 0;
						for (j = 0; j < dvHikiotoshi.Count; j++)
						{
							t_hikiotoshi tmprow = new t_hikiotoshi(dvHikiotoshi[j]);

							// 引落金額の加算
							hd.costHiki += tmprow.Hiki_Cost; // ある1医会の集計
						}

						// 引落情報が存在する場合、該当医会の集計データをAdd
						if (j > 0)
						{
							if (kih.XRow.Kaihi_GunCode > 0)
							{
								// 該当会費群のデータなしの場合、Dictionaryへ追加
								if (dics.ContainsKey(kih.XRow.Kaihi_GunCode) == false)
								{
									dics.Add(kih.XRow.Kaihi_GunCode, new List<HikiotoshiData>());
								}
								dics[kih.XRow.Kaihi_GunCode].Add(hd); // 集計データ追加

								// (小計用)該当会費群のデータなしの場合、Dictionaryへ追加
								if (dics_costSubtotal.ContainsKey(kih.XRow.Kaihi_GunCode) == false)
								{
									dics_costSubtotal.Add(kih.XRow.Kaihi_GunCode, new decimal());
									dics_costSubtotal[kih.XRow.Kaihi_GunCode] = 0m;
								}
								dics_costSubtotal[kih.XRow.Kaihi_GunCode] += hd.costHiki; // 該当の会費群へ小計を加算
							}
							else
							{
								if (dics.ContainsKey(kih.CD) == false)
								{
									dicsEtc.Add(kih.CD, new HikiotoshiData());
								}
								dicsEtc[kih.CD] = hd; // 会費群なしの集計Dicへ追加
							}

							// 総合計へ加算
							costTotal += hd.costHiki;
						}
					}
				}

				int page = 1;
				int line = 0;
				int no = 0;

				// 出力用DBViewにデータ行を追加 (会費群)
				foreach (var kvp in dics) // 医会会費群-Dic
				{
					for (int i = 0; i < kvp.Value.Count; i++)
					{
						HikiotoshiData hd = kvp.Value[i];
						DataRow nrow = null;

						Kaihi kih = AppGlobal.Kaihis.GetCode(hd.CD_Kaihi);

						if (no < LINE_MAX_PAGE)
						{

							// 医会会費 集計行の追加
							nrow = dt.NewRow();
							nrow[F_KaihiGun] = hd.KaihiGun;
							nrow[F_Kaihi_Name] = hd.Kaihi_Name;
							nrow[F_Kaihi_BankCode] = hd.Kaihi_BankCode;
							nrow[F_Kaihi_BankName] = hd.Kaihi_BankName;
							nrow[F_Kaihi_BankShitenCode] = hd.Kaihi_BankShitenCode;
							nrow[F_Kaihi_BankShitenName] = hd.Kaihi_BankShitenName;
							nrow[F_Kaihi_BankKozaNo] = hd.Kaihi_BankKozaNo;
							nrow[F_Kaihi_BankKozaNameKana] = hd.Kaihi_BankKozaNameKana;
							nrow[F_costHiki] = hd.costHiki;

							nrow[F_ID_Kaihi] = kih.ID; // 医会会費ID
							nrow[F_Line] = line;
							nrow[F_Page] = page;

							dv.Add(nrow);
							line++;
						}

						no++;
						if (no >= LINE_MAX_PAGE)
						{
							page++; // 改ページ
							line = 0;
							no = 0;
						}
					}

					// 小計
					if (no < LINE_MAX_PAGE)
					{
						DataRow nrowSub = null;
						nrowSub = dt.NewRow();
						nrowSub[F_KaihiGun] = "";
						nrowSub[F_Kaihi_Name] = "";
						nrowSub[F_Kaihi_BankCode] = "";
						nrowSub[F_Kaihi_BankName] = "";
						nrowSub[F_Kaihi_BankShitenCode] = "";
						nrowSub[F_Kaihi_BankShitenName] = "";
						nrowSub[F_Kaihi_BankKozaNo] = "";
						nrowSub[F_Kaihi_BankKozaNameKana] = "　　　　　　　　　　　　【小計】";
						nrowSub[F_costHiki] = dics_costSubtotal[kvp.Key];

						nrowSub[F_ID_Kaihi] = kvp.Key; // 小計行はIDなし→会費群を記録
						nrowSub[F_Line] = line;
						nrowSub[F_Page] = page;

						dv.Add(nrowSub);
						line++;
					}
					no++;
					if (no >= LINE_MAX_PAGE)
					{
						page++; // 改ページ
						line = 0;
						no = 0;
					}
				}

				//--医会に会費群:空欄が存在しないなら、処理不要--
				decimal etcSubtotal = 0m;
				foreach (var kvp2 in dicsEtc) // 群なしの医会CD-Dic →現行sys全医会の会費群設定情報が不明なため群なし引落医会も出す
				{
					Kaihi kih = AppGlobal.Kaihis.GetCode(kvp2.Key);

					HikiotoshiData hd = kvp2.Value;
					DataRow nrow = null;

					if (no < LINE_MAX_PAGE)
					{
						// 医会会費 集計行の追加
						nrow = dt.NewRow();
						nrow[F_KaihiGun] = hd.KaihiGun;
						nrow[F_Kaihi_Name] = hd.Kaihi_Name;
						nrow[F_Kaihi_BankCode] = hd.Kaihi_BankCode;
						nrow[F_Kaihi_BankName] = hd.Kaihi_BankName;
						nrow[F_Kaihi_BankShitenCode] = hd.Kaihi_BankShitenCode;
						nrow[F_Kaihi_BankShitenName] = hd.Kaihi_BankShitenName;
						nrow[F_Kaihi_BankKozaNo] = hd.Kaihi_BankKozaNo;
						nrow[F_Kaihi_BankKozaNameKana] = hd.Kaihi_BankKozaNameKana;
						nrow[F_costHiki] = hd.costHiki;

						nrow[F_ID_Kaihi] = kih.ID; // 医会会費ID
						nrow[F_Line] = line;
						nrow[F_Page] = page;

						dv.Add(nrow);
						line++;

						etcSubtotal += hd.costHiki; // 小計用
					}

					no++;
					if (no >= LINE_MAX_PAGE)
					{
						page++; // 改ページ
						line = 0;
						no = 0;
					}
				}
				// 小計
				//¶ 2026/12/07 CC 会費群が空欄の会費が無いときは、小計行（0 円）を出さない
				if (dicsEtc.Count > 0 && no < LINE_MAX_PAGE)
				{
					DataRow nrowSub = null;
					nrowSub = dt.NewRow();
					nrowSub[F_KaihiGun] = "";
					nrowSub[F_Kaihi_Name] = "";
					nrowSub[F_Kaihi_BankCode] = "";
					nrowSub[F_Kaihi_BankName] = "";
					nrowSub[F_Kaihi_BankShitenCode] = "";
					nrowSub[F_Kaihi_BankShitenName] = "";
					nrowSub[F_Kaihi_BankKozaNo] = "";
					nrowSub[F_Kaihi_BankKozaNameKana] = "　　　　　　　　　　　　【小計】"; // 会費群なしのデータ合計分
					nrowSub[F_costHiki] = etcSubtotal;

					nrowSub[F_ID_Kaihi] = -1; // 小計行はIDなし→-1としておく
					nrowSub[F_Line] = line;
					nrowSub[F_Page] = page;

					dv.Add(nrowSub);
					line++;
				}
				//¶ 2026/12/07 CC 小計行を出さないときは、行数も進めない（進めると改ページの位置がずれる）
				if (dicsEtc.Count > 0)
				{
					no++;
					if (no >= LINE_MAX_PAGE)
					{
						page++; // 改ページ
						line = 0;
						no = 0;
					}
				}
				//--ここまで--

				// 総合計行をAdd フッタ表示から明細行表示へ変更 #6250
				DataRow nrowTotal = null;
				nrowTotal = dt.NewRow();
				nrowTotal[F_KaihiGun] = "";
				nrowTotal[F_Kaihi_Name] = "";
				nrowTotal[F_Kaihi_BankCode] = "";
				nrowTotal[F_Kaihi_BankName] = "";
				nrowTotal[F_Kaihi_BankShitenCode] = "";
				nrowTotal[F_Kaihi_BankShitenName] = "";
				nrowTotal[F_Kaihi_BankKozaNo] = "";
				nrowTotal[F_Kaihi_BankKozaNameKana] = "　　　　　　　　　　　　【総合計】";
				nrowTotal[F_costHiki] = costTotal;

				nrowTotal[F_ID_Kaihi] = -2; // 総合計行はIDなし→-2としておく
				nrowTotal[F_Line] = line;
				nrowTotal[F_Page] = page;

				dv.Add(nrowTotal);
				line++;

				//¶ 2026/12/22 CC 最大ページ数は、総合計の行があるページ。以前は、下の空行埋めの中でだけ入れていたので、
				//¶ 2026/12/22 CC 総合計の行でちょうどページが埋まると（空行が 0 行）、0 のままになり、ページ番号が出なかった
				maxPage = page;

				// 集計を全出力した後、lineがMAXでなければ空行を追加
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

			ReportFlex.ReportInfo repinfo = new ReportFlex.ReportInfo
												(
													ReportFile,
													ReportProp.CRep17_HikiotoshiKozaShukei,
													"引落口座別集計表",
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

			//Kaiin kin = AppGlobal.Kaiins.Get(Cast.Int(row[F_ID_Kaiin]));
			Kaihi kih = AppGlobal.Kaihis.Get(Cast.Int(row[F_ID_Kaihi]));

			string title = $"引落口座別集計表";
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
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldTitle, title);

			// 月分
			//string date = AppSDate.GetYearMonth(SelectedDateYM)+"分";
			//setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldDateYear, date);

			// 会社名
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldCompanyName, AppGlobal.Basic.BAS_Name);

			// 作成日時
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldDate, $"{DateTime.Now:yyyy/MM/dd HH:mm} 作成");

			// ページ番号
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldPage, pageno);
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
			TextField f;

			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldKaihiGun, row[F_KaihiGun]);

			// 医会名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep17_HikiotoshiKozaShukei.FFldIkaiName];
			if (Cast.String(row[F_Kaihi_Name]).Length > 18)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldIkaiName, row[F_Kaihi_Name]);

			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldBankCode, row[F_Kaihi_BankCode]);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep17_HikiotoshiKozaShukei.FFldBankName];
			if (Cast.String(row[F_Kaihi_BankName]).Length > 11)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldBankName, row[F_Kaihi_BankName]);

			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldBankCodeShiten, row[F_Kaihi_BankShitenCode]);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep17_HikiotoshiKozaShukei.FFldBankNameShiten];
			if (Cast.String(row[F_Kaihi_BankShitenName]).Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldBankNameShiten, row[F_Kaihi_BankShitenName]);

			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldBankKozaNo, row[F_Kaihi_BankKozaNo]);

			// 銀行口座名義(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep17_HikiotoshiKozaShukei.FFldBankKozaName];
			if (Cast.String(row[F_Kaihi_BankKozaNameKana]).Length > 35)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldBankKozaName, row[F_Kaihi_BankKozaNameKana]);

			if (row[F_ID_Kaihi] != DBNull.Value) // 会費コード空を空行と判断
			{
				setCost_zero(rep, CRep17_HikiotoshiKozaShukei.FFldCostTotal, row[F_costHiki]);
			}
			else
			{
				setFieldValue(rep, CRep17_HikiotoshiKozaShukei.FFldCostTotal, ""); // 0を表示しないため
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

