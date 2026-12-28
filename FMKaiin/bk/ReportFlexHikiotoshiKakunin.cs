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
	/// 引落金額確認表
	/// </summary>
	public class ReportFlexHikiotoshiKakunin
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepHikiotoshiFilename}";

		private int LINE_MAX_PAGE = 32;

		/// <summary>選択中の月度</summary>
		public DateTime SelectedDateYM { get; set; } // 呼出し時にセットしておく

		/// <summary>対象年月の終了（複数月のときだけセットする。null のときは、SelectedDateYM の単月）</summary>
		public DateTime? SelectedDateYMTo { get; set; } //¶ 2026/12/23 CC 追加

		/// <summary>出力するビュー</summary>
		public DBView OutView { get; private set;}

		// 出力用DataTableのカラム
		const string F_Line		= "F_Line";
		const string F_Page		= "F_Page";
		const string F_ID_Kaiin = "F_ID_Kaiin";
		const string F_CD_Kaiin = "F_CD_Kaiin";
		const string F_Kaiin_Name = "F_Kaiin_Name";
		const string F_Kaiin_BankKozaNameKana = "F_Kaiin_BankKozaNameKana";
		const string F_Kaiin_BankCode = "F_Kaiin_BankCode";
		const string F_Kaiin_BankName = "F_Kaiin_BankName";
		const string F_Kaiin_BankShitenCode = "F_Kaiin_BankShitenCode";
		const string F_Kaiin_BankShitenName = "F_Kaiin_BankShitenName";
		const string F_Kaiin_BankKozaType = "F_Kaiin_BankKozaType";
		const string F_Kaiin_BankKozaNo = "F_Kaiin_BankKozaNo";
		const string F_costHiki = "F_costHiki";

		//¶ 2026/12/23 CC 引落データを会員 × 支払方法ごとに合計した列の名前（Hiki_Cost と同じ名前にすると、Jet が循環参照のエラーにする）
		const string F_SumCost = "SumCost";

		//¶ 2026/12/23 CC 見出しの対象年月の欄（レイアウト Hikiotoshi.flxr の 14_HikiotoshiKakunin に足した欄）。
		//¶ 2026/12/23 CC XRep_Hikiotoshi.cs（自動生成）を作り直すと CRep14_HikiotoshiKakunin.FFldDateYear ができるので、そのときは置き換えられる
		const string FldDateYear = "FldDateYear";

		/// <summary>見出しに出す対象年月（CreateView で作る）</summary>
		string taishoYMText = "";

		/// <summary>会員ごと最大ページ数</summary>
		//Dictionary<int, int> maxpages;
		int maxPage = 0;

		DBView dvHikiotoshi;

		/// <summary>
		/// 引落管理クラス(明細1行)
		/// </summary>
		class HikiotoshiData
		{
			public Kaiin Kaiin;
			public string CD_Kaiin; // 会員コード
			public string Kaiin_Name; // 氏名
			public string Kaiin_BankKozaNameKana; // 口座名義
			public string Kaiin_BankCode; // 銀行コード
			public string Kaiin_BankName; // 銀行名
			public string Kaiin_BankShitenCode; // 支店コード
			public string Kaiin_BankShitenName; // 支店名
			public string Kaiin_BankKozaType; // 口座区分 (名称か数値か)
			public string Kaiin_BankKozaNo; // 口座番号
			public decimal? costHiki; // 引落金額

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
		public ReportFlexHikiotoshiKakunin()
		{
		}

		/// <summary>
		/// 出力用ビュー作成
		/// <param name="fromId">出力対象会員From</param>
		/// <param name="toId">出力対象会員To</param>
		/// <param name="fromShiharai">出力対象支払方法From</param>
		/// <param name="toShiharai">出力対象支払方法To</param>
		/// </summary>
		public void CreateView(object fromId = null, object toId = null, object fromShiharai = null, object toShiharai = null)
		{
			/// <summary>総件数</summary>
			int rowCount = 0;
			/// <summary>金額総合計</summary>
			decimal costTotal = 0m;

			// 出力用テーブルの作成
			DataTable dt = new DataTable();
			dt.Columns.Add(F_Line, typeof(int));
			dt.Columns.Add(F_Page, typeof(int));
			dt.Columns.Add(F_ID_Kaiin, typeof(int));
			dt.Columns.Add(F_CD_Kaiin, typeof(string));
			dt.Columns.Add(F_Kaiin_Name, typeof(string));
			dt.Columns.Add(F_Kaiin_BankKozaNameKana, typeof(string));
			dt.Columns.Add(F_Kaiin_BankCode, typeof(string));
			dt.Columns.Add(F_Kaiin_BankName, typeof(string));
			dt.Columns.Add(F_Kaiin_BankShitenCode, typeof(string));
			dt.Columns.Add(F_Kaiin_BankShitenName, typeof(string));
			dt.Columns.Add(F_Kaiin_BankKozaType, typeof(string));
			dt.Columns.Add(F_Kaiin_BankKozaNo, typeof(string));
			dt.Columns.Add(F_costHiki, typeof(string));

			DBView dv = new DBView(dt);
			dv.SortQuery($"{F_ID_Kaiin},{F_Page},{F_Line}");

			// 年指定のため、該当年の1月1日を作成
			//DateTime taishoDateFrom = new DateTime(SelectedDateYM.Year, 1, 1);
			//DateTime taishoDateTo = taishoDateFrom.AddYears(1); // 次年の1月1日 ※Whereでは含まないよう設定

			//¶ 2026/12/23 CC 対象年月。終了の月が無いとき・開始と同じときは単月（以前と同じ条件）。複数月のときは範囲
			DateTime ymFrom = SelectedDateYM;
			DateTime ymTo = SelectedDateYMTo == null ? SelectedDateYM : SelectedDateYMTo.Value;
			if (ymFrom > ymTo)
			{
				// 開始と終了が逆の場合の対応
				DateTime ym = ymFrom;
				ymFrom = ymTo;
				ymTo = ym;
			}
			bool fukusu = (ymFrom != ymTo); //¶ 2026/12/23 CC 複数月か

			//¶ 2026/12/23 CC 見出しに出す対象年月（単月は「2026年12月」、複数月は「2026年10月 ～ 2026年12月」）
			taishoYMText = $"対象年月：{AppSDate.GetYearMonthSeireki(ymFrom)}";
			if (fukusu == true)
			{
				taishoYMText += $" ～ {AppSDate.GetYearMonthSeireki(ymTo)}";
			}

			string where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} = #{ymFrom}#"; // 対象年月
			if (fukusu == true)
			{
				where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} >= #{ymFrom}# AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} <= #{ymTo}#";
			}

			// 抽出条件:支払方法
			int fromSh = Cast.Int(fromShiharai);
			int toSh = Cast.Int(toShiharai);

			// コードの指定が降順の場合の対応
			if (fromSh != 0 && toSh != 0 && fromSh > toSh)
			{
				int sh = fromSh;
				fromSh = toSh;
				toSh = sh;
			}

			if (fromSh != 0) where_hikiotoshi += $" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Shiharai} >= {fromSh}";
			if (toSh != 0) where_hikiotoshi += $" AND {TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_Shiharai} <= {toSh}";

			//¶ 2026/12/23 CC SQL の側で、会員 × 支払方法ごとに金額を合計して読む（複数月のときは、期間の合計になる）。
			//¶ 2026/12/23 CC 以前は、引落の全行を読み、会員マスタの件数ぶん絞り込み直して足していた（会員マスタの件数 × 引落の行数）
			dvHikiotoshi = new DBView(AppGlobal.DB.FillQuery(
				$"SELECT {t_hikiotoshi.FID_Kaiin}, {t_hikiotoshi.FHiki_Shiharai}, SUM({t_hikiotoshi.FHiki_Cost}) AS {F_SumCost}" +
				$" FROM {TableProp.t_hikiotoshi} WHERE {where_hikiotoshi}" +
				$" GROUP BY {t_hikiotoshi.FID_Kaiin}, {t_hikiotoshi.FHiki_Shiharai}"));

			// 対象年月に引落データあり
			if (dvHikiotoshi.Count > 0)
			{
				Kaiin fromKaiin = AppGlobal.Kaiins.Get(Cast.Int(fromId));
				Kaiin toKaiin	= AppGlobal.Kaiins.Get(Cast.Int(toId));

				// コードの指定が降順の場合の対応
				if (fromKaiin != null && toKaiin != null && fromKaiin.CD > toKaiin.CD)
				{
					Kaiin kai = fromKaiin;
					fromKaiin	= toKaiin;
					toKaiin		= kai;
				}
			
				// 会員別に集計の準備
				// Dictionary<会員CD, <支払方法, 金額>>
				SortedDictionary<int, Dictionary<eShiharai, HikiotoshiData>> dics = new SortedDictionary<int, Dictionary<eShiharai, HikiotoshiData>>();

				//maxpages = new Dictionary<int, int>();

				//¶ 2026/12/23 CC 合計済みの行（会員 × 支払方法）を 1 回たどる。会員マスタに無い会員の行は、以前と同じく出さない
				for (int i = 0; i < dvHikiotoshi.Count; i++)
				{
					DataRow srow = dvHikiotoshi[i].Row;
					Kaiin kin = AppGlobal.Kaiins.Get(Cast.Int(srow[t_hikiotoshi.FID_Kaiin]));

					//¶ 2026/12/23 CC 会員コードの範囲（以前は、会員マスタを読む SQL の条件だった）
					if (kin != null && fromKaiin != null && kin.CD < fromKaiin.CD) kin = null;
					if (kin != null && toKaiin != null && kin.CD > toKaiin.CD) kin = null;

					if (kin != null)
					{
						eShiharai shiharai = (eShiharai)Cast.Int(srow[t_hikiotoshi.FHiki_Shiharai]);
						decimal sumCost = Cast.Decimal(srow[F_SumCost]);

						if (dics.ContainsKey(kin.CD) == false)
						{
							dics.Add(kin.CD, new Dictionary<eShiharai, HikiotoshiData>());
						}

						// 支払方法別引落金額Dictionary
						Dictionary<eShiharai, HikiotoshiData> dics_hiki = dics[kin.CD];

						// 会員ごとに該当支払方法のDictionaryがない場合、作成
						if (dics_hiki.ContainsKey(shiharai) == false)
						{
							dics_hiki.Add(shiharai, new HikiotoshiData());
							dics_hiki[shiharai].costHiki = 0; // 行合計の初期化

							// 会員情報
							dics_hiki[shiharai].Kaiin = kin;
							dics_hiki[shiharai].CD_Kaiin = kin.CodeString; // 0埋め？
							dics_hiki[shiharai].Kaiin_Name = kin.XRow.Kaiin_Name; // 氏名

							// 銀行情報
							t_bank_code bank;
							switch (shiharai)
							{
								case eShiharai.Koza1:
									bank = AppGlobal.BankCodeMg.GetBankCodeRow(kin.XRow.Kaiin_BankCode1_Null, kin.XRow.Kaiin_BankShitenCode1_Null);
									if (bank != null)
									{
										dics_hiki[shiharai].Kaiin_BankKozaNameKana = kin.XRow.Kaiin_BankKozaName1; // 口座名義
										dics_hiki[shiharai].Kaiin_BankCode = Cast.String(kin.XRow.Kaiin_BankCode1).PadLeft(4, '0'); // 銀行コード
										dics_hiki[shiharai].Kaiin_BankName = bank.BCD_FullName; // 銀行名
										dics_hiki[shiharai].Kaiin_BankShitenCode = Cast.String(kin.XRow.Kaiin_BankShitenCode1).PadLeft(3, '0'); // 支店コード
										dics_hiki[shiharai].Kaiin_BankShitenName = bank.BCD_NameShiten; // 支店名
										dics_hiki[shiharai].Kaiin_BankKozaType = enumKbn.DTypeKoza[(int)kin.XRow.Kaiin_BankKozaType1]; // 口座区分 (名称か数値か)
										dics_hiki[shiharai].Kaiin_BankKozaNo = kin.XRow.Kaiin_BankKozaNo1.PadLeft(7, '0'); // 口座番号
									}
									break;

								case eShiharai.Koza2:
									bank = AppGlobal.BankCodeMg.GetBankCodeRow(kin.XRow.Kaiin_BankCode2_Null, kin.XRow.Kaiin_BankShitenCode2_Null);
									if (bank != null)
									{
										dics_hiki[shiharai].Kaiin_BankKozaNameKana = kin.XRow.Kaiin_BankKozaName2; // 口座名義
										dics_hiki[shiharai].Kaiin_BankCode = Cast.String(kin.XRow.Kaiin_BankCode2).PadLeft(4, '0'); // 銀行コード
										dics_hiki[shiharai].Kaiin_BankName = bank.BCD_FullName; // 銀行名
										dics_hiki[shiharai].Kaiin_BankShitenCode = Cast.String(kin.XRow.Kaiin_BankShitenCode2).PadLeft(3, '0'); // 支店コード
										dics_hiki[shiharai].Kaiin_BankShitenName = bank.BCD_NameShiten; // 支店名
										dics_hiki[shiharai].Kaiin_BankKozaType = enumKbn.DTypeKoza[(int)kin.XRow.Kaiin_BankKozaType2]; // 口座区分 (名称か数値か)
										dics_hiki[shiharai].Kaiin_BankKozaNo = kin.XRow.Kaiin_BankKozaNo2.PadLeft(7, '0'); // 口座番号
									}
									break;

								case eShiharai.Koza3:
									bank = AppGlobal.BankCodeMg.GetBankCodeRow(kin.XRow.Kaiin_BankCode3_Null, kin.XRow.Kaiin_BankShitenCode3_Null);
									if (bank != null)
									{
										dics_hiki[shiharai].Kaiin_BankKozaNameKana = kin.XRow.Kaiin_BankKozaName3; // 口座名義
										dics_hiki[shiharai].Kaiin_BankCode = Cast.String(kin.XRow.Kaiin_BankCode3).PadLeft(4, '0'); // 銀行コード
										dics_hiki[shiharai].Kaiin_BankName = bank.BCD_FullName; // 銀行名
										dics_hiki[shiharai].Kaiin_BankShitenCode = Cast.String(kin.XRow.Kaiin_BankShitenCode3).PadLeft(3, '0'); // 支店コード
										dics_hiki[shiharai].Kaiin_BankShitenName = bank.BCD_NameShiten; // 支店名
										dics_hiki[shiharai].Kaiin_BankKozaType = enumKbn.DTypeKoza[(int)kin.XRow.Kaiin_BankKozaType3]; // 口座区分 (名称か数値か)
										dics_hiki[shiharai].Kaiin_BankKozaNo = kin.XRow.Kaiin_BankKozaNo3.PadLeft(7, '0'); // 口座番号
									}
									break;

								case eShiharai.Genkin:
									dics_hiki[shiharai].Kaiin_BankKozaNameKana = ""; // 口座名義
									dics_hiki[shiharai].Kaiin_BankCode = "9999"; // 銀行コード
									dics_hiki[shiharai].Kaiin_BankName = ""; // 銀行名
									dics_hiki[shiharai].Kaiin_BankShitenCode = "999"; // 支店コード
									dics_hiki[shiharai].Kaiin_BankShitenName = ""; // 支店名
									dics_hiki[shiharai].Kaiin_BankKozaType = ""; // 口座区分 (名称か数値か)
									dics_hiki[shiharai].Kaiin_BankKozaNo = "0000000"; // 口座番号
									break;
							}

							// 総合計の処理
							rowCount++;
						}


						dics_hiki[shiharai].costHiki += sumCost; // 引落金額の加算
						costTotal += sumCost;
					}
				}

				int page = 1;
				int line = 0;
				int no = 0;
				int preId = 0; // 集計キー

				// 出力用DBViewにデータ行を追加
				foreach (var kvp in dics) // 会員-Dic
				{
					Kaiin kin = AppGlobal.Kaiins.GetCode(kvp.Key);

					//¶ 2026/12/22 CC 支払方法の順（口座 1 → 2 → 3 → 現金）に出す（以前は、会費 ID の順で最初に現れた支払方法の順）
					foreach (var kvp2 in kvp.Value.OrderBy(x => (int)x.Key)) // Dic支払方法-引落クラス
					{
						DataRow nrow = null;

						if (no < LINE_MAX_PAGE)
						{
							nrow = dt.NewRow();

							if(preId == kin.ID && line > 0) 
							{
								// 前行と同じID かつ ページ先頭行以外
								// 同じ集計キーの場合、2行目以降は空欄の仕様
								nrow[F_CD_Kaiin] = ""; // コード:空欄
								nrow[F_Kaiin_Name] = ""; // 名称:空欄
							}
							else
							{
								nrow[F_CD_Kaiin] = kvp2.Value.CD_Kaiin;
								nrow[F_Kaiin_Name] = kvp2.Value.Kaiin_Name;
							}
							nrow[F_Kaiin_BankKozaNameKana] = kvp2.Value.Kaiin_BankKozaNameKana;
							nrow[F_Kaiin_BankCode] = kvp2.Value.Kaiin_BankCode;
							nrow[F_Kaiin_BankName] = kvp2.Value.Kaiin_BankName;
							nrow[F_Kaiin_BankShitenCode] = kvp2.Value.Kaiin_BankShitenCode;
							nrow[F_Kaiin_BankShitenName] = kvp2.Value.Kaiin_BankShitenName;
							nrow[F_Kaiin_BankKozaType] = kvp2.Value.Kaiin_BankKozaType;
							nrow[F_Kaiin_BankKozaNo] = kvp2.Value.Kaiin_BankKozaNo;
							nrow[F_costHiki] = kvp2.Value.costHiki;

							nrow[F_ID_Kaiin] = kin.ID;
							nrow[F_Line] = line;
							nrow[F_Page] = page;

							dv.Add(nrow);
							line++;

							maxPage = page;
							preId = kin.ID; // 直近で処理したIDを保持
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
				nrowTotal[F_CD_Kaiin] = "";
				nrowTotal[F_Kaiin_Name] = "";
				nrowTotal[F_Kaiin_BankKozaNameKana] = "";
				nrowTotal[F_Kaiin_BankCode] = "";
				nrowTotal[F_Kaiin_BankName] = "";
				nrowTotal[F_Kaiin_BankShitenCode] = "";
				nrowTotal[F_Kaiin_BankShitenName] = "";
				nrowTotal[F_Kaiin_BankKozaType] = "【総合計】";
				nrowTotal[F_Kaiin_BankKozaNo] = $"{ rowCount.ToString("#,##0")}件";
				nrowTotal[F_costHiki] = costTotal;

				nrowTotal[F_ID_Kaiin] = -2; // 総合計行はIDなし→-2としておく
				nrowTotal[F_Line] = line;
				nrowTotal[F_Page] = page;

				dv.Add(nrowTotal);
				line++;

				// 会員別集計を全出力した後、lineがMAXでなければ空行を追加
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
													ReportProp.CRep14_HikiotoshiKakunin,
													"引落金額確認表",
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
				//¶ 2026/12/15 CC C1 の版として bk へ移した。プレビューは、C1 のビューアを持つ古い画面（FormReportPreview）で開く
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportHikiotoshiKakunin が使う画面になったため）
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

			string title = $"引落金額確認表";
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
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldTitle, title);

			// 月分
			//string date = AppSDate.GetYearMonth(SelectedDateYM)+"分";
			//setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldDateYear, date);

			// 会社名
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldCompanyName, AppGlobal.Basic.BAS_Name);

			//¶ 2026/12/23 CC 対象年月（見出しの右側）
			setFieldValue(rep, FldDateYear, taishoYMText);

			// 作成日時
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldDate, $"{DateTime.Now:yyyy/MM/dd HH:mm} 作成");

			// ページ番号
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldPage, pageno);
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

			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldKaiinCode, row[F_CD_Kaiin]);
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldKaiinName, row[F_Kaiin_Name]);

			TextField f;
			// 銀行口座名義(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep14_HikiotoshiKakunin.FFldBankKozaName];
			if (Cast.String(row[F_Kaiin_BankKozaNameKana]).Length > 35)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankKozaName, row[F_Kaiin_BankKozaNameKana]);

			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankCode, row[F_Kaiin_BankCode]);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep14_HikiotoshiKakunin.FFldBankName];
			if (Cast.String(row[F_Kaiin_BankName]).Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankName, row[F_Kaiin_BankName]);

			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankCodeShiten, row[F_Kaiin_BankShitenCode]);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep14_HikiotoshiKakunin.FFldBankNameShiten];
			if (Cast.String(row[F_Kaiin_BankShitenName]).Length > 9)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankNameShiten, row[F_Kaiin_BankShitenName]);

			f = (TextField)rep.Fields[CRep14_HikiotoshiKakunin.FFldBankKozaType];
			if (Cast.Int(row[F_ID_Kaiin]) < 0) // 合計行の場合、入りきらなかったためラベル用フォントサイズへ
			{
				f.Font.Size = 7;
				f.Align = FieldAlignEnum.CenterMiddle; // 中央(右寄せかも)
			}
			else
			{
				f.Font.Size = (float)8.25;
			}
			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankKozaType, row[F_Kaiin_BankKozaType]);

			setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldBankKozaNo, row[F_Kaiin_BankKozaNo]);

			if (row[F_ID_Kaiin] != DBNull.Value) // 会員IDが空を空行と判断
			{
				setCost_zero(rep, CRep14_HikiotoshiKakunin.FFldCostTotal, row[F_costHiki]);
			}
			else
			{
				setFieldValue(rep, CRep14_HikiotoshiKakunin.FFldCostTotal, ""); // 0を表示しないため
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

