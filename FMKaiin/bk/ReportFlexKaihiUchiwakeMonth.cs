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
	/// 会費月別内訳
	/// </summary>
	public class ReportFlexKaihiUchiwakeMonth
	{
		/// <summary>レポートファイル名</summary>
		private string ReportFile = $"{AppConst.ReportFolder}{ReportProp.CRepKaihiFilename}";

		/// <summary>OP前・OP後サイン（右上の赤い丸囲みの文字）。初期値は「出さない」</summary>
		public ReportFlexCommon.eOpSign OpSign { get; set; }

		private int LINE_MAX_PAGE = 17; //¶ 2026/12/22 CC 14 → 17。レイアウト（Kaihi.flxr）のヘッダーとフッターを詰めたので、17 行で 1 ページに収まる

		/// <summary>選択中の年月</summary>
		public DateTime SelectedDateYM { get; set; }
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

		DBView dvHikiotoshi;
		DBView dvKaiin;

		SortedDictionary<int, List<eShiharai>> dics_shiharaiKoza;
		SortedDictionary<int, decimal?> dics_costTotal;

		/// <summary>
		/// 引落管理クラス(明細1行)
		/// </summary>
		class HikiotoshiData
		{
			public Kaiin Kaiin;
			public int CD_Kaihi; //¶ 2026/12/22 CC 並べ替え用の会費コード
			public string KaihiName;
			public decimal? Cost;
			public int BankIdx;
			public string Biko;

			/// <summary>
			/// コンストラクタ
			/// </summary>
			public HikiotoshiData()
			{
			}
		}

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public ReportFlexKaihiUchiwakeMonth()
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

			string where_hikiotoshi = $"{TableProp.t_hikiotoshi}.{t_hikiotoshi.FHiki_DateYM} = #{SelectedDateYM}#"; // 対象年月

			dvHikiotoshi = new DBView(AppGlobal.DB.FillQuery($"SELECT * FROM {TableProp.t_hikiotoshi} WHERE {where_hikiotoshi}"));
			dvHikiotoshi.SortQuery($"{t_hikiotoshi.FID_Kaiin}, {t_hikiotoshi.FID_Kaihi}");

			// 引落情報にデータあり
			if (dvHikiotoshi.Count > 0)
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
				if (toZai != 0) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_TypeZaiseki} <= {toZai}";

				// 条件:月別会費内訳 2択のため選択した対象のみ。コントロールは1つ。両方出す場合は空欄で。
				if (fromUchiwake != null) where_kaiin += $" AND {TableProp.t_kaiin}.{t_kaiin.FKaiin_KaihiUchiwake} = {fromUchiwake}";

				// 会員情報
				dvKaiin = new DBView(AppGlobal.DB.FillQuery($"SELECT {TableProp.t_kaiin}.{t_kaiin.FCD_Kaiin} FROM {TableProp.t_kaiin} WHERE {where_kaiin}"));

				// 対象月
				string selected_ym = AppSDate.GetYearMonthSeirekiSlash(SelectedDateYM);
				int selectedMonth = Cast.Int(selected_ym.Substring(selected_ym.Length - 2));

				// 会員別に集計しておく
				SortedDictionary<int, List<HikiotoshiData>> dics  = new SortedDictionary<int, List<HikiotoshiData>>();
				dics_shiharaiKoza = new SortedDictionary<int, List<eShiharai>>();
				dics_costTotal = new SortedDictionary<int, decimal?>();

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
						dvHikiotoshi.RowFilterQuery($"{t_hikiotoshi.FID_Kaiin} = {kin.ID}"); // 条件の会員でフィルタ

						if (dics.ContainsKey(kin.CD) == false)
						{
							dics.Add(kin.CD, new List<HikiotoshiData>());
							dics_shiharaiKoza.Add(kin.CD, new List<eShiharai>());
							dics_costTotal.Add(kin.CD, new decimal());
						}

						HikiotoshiData hd;

						// 引落データ
						for (int j = 0; j < dvHikiotoshi.Count; j++)
						{
							t_hikiotoshi tmprow = new t_hikiotoshi(dvHikiotoshi[j]);

							// 引落データの会費情報(コード,名称)
							Kaihi kh = AppGlobal.Kaihis.Get(tmprow.ID_Kaihi);

							// 引落情報の格納
							hd = new HikiotoshiData();
							hd.Kaiin = kin;
							hd.CD_Kaihi = kh.CD;
							hd.KaihiName = kh.XRow.Kaihi_Name_Null;
							hd.Cost = tmprow.Hiki_Cost;
							hd.BankIdx = (int)tmprow.Hiki_Shiharai;
							hd.Biko = kh.XRow.Kaihi_Biko_Null;

							// 会員ごと会費リスト追加
							dics[kin.CD].Add(hd);

							// 支払方法リストの処理
							if (dics_shiharaiKoza[kin.CD].Contains(tmprow.Hiki_Shiharai) == false)
							{
								dics_shiharaiKoza[kin.CD].Add(tmprow.Hiki_Shiharai);
							}

							// 会費合計の処理
							dics_costTotal[kin.CD] += hd.Cost;
						}

						//¶ 2026/12/22 CC 会員の中の行を、会費コードの順に並べる（以前は会費 ID の順）
						dics[kin.CD] = dics[kin.CD].OrderBy(x => x.CD_Kaihi).ToList();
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
						HikiotoshiData hd = kvp.Value[i];
						DataRow nrow = null;

						if (no < LINE_MAX_PAGE)
						{
							nrow = dt.NewRow();
							nrow[F_KaihiName] = hd.KaihiName;
							nrow[F_Cost] = hd.Cost;
							nrow[F_BankIdx] = hd.BankIdx;
							nrow[F_Biko] = hd.Biko;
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
													ReportProp.CRep04_KaihiUchiwakeMonth,
													"会費月別内訳",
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
				//¶ （FormReportPreview2 は、新しい帳票エンジンの版 ReportKaihiUchiwakeMonth が使う画面になったため）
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


				title = $"{AppSDate.GetYearMonth(SelectedDateYM)}　会費内訳";

				if (maxpages.ContainsKey(kin.ID) == true && maxpages[kin.ID] > 1)
				{
					pageno = $"{row[F_Page]}/{maxpages[kin.ID]}";
					//pageno = $"-{e.Page}-"; // 現行帳票踏襲の場合
				}
			}

			// 会員情報
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldCode, cd);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldPost, post);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldAddr1, addr1);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldAddr2, addr2);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldNameKikan, kikanname);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldName, name);

			// タイトル
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldTitle, title);

			// 会社名,TEL,FAX
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldCompanyName, AppGlobal.Basic.BAS_Name);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldCompanyTel, "TEL:" + AppGlobal.Basic.BAS_Tel1);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldCompanyFax, "FAX:" + AppGlobal.Basic.BAS_Fax);

			// 会費合計
			setCost_zero(rep, CRep04_KaihiUchiwakeMonth.FFldCostTotal, dics_costTotal[kin.CD]);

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
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBanklbl1, lblbank1);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep04_KaihiUchiwakeMonth.FFldBankName1];
			if (bankname1.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankName1, bankname1);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep04_KaihiUchiwakeMonth.FFldBankShitenName1];
			if (bankshitenname1.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankShitenName1, bankshitenname1);

			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankType1, bankkozatype1);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankNo1, bankkozano1);

			// --扱銀行2--
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBanklbl2, lblbank2);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep04_KaihiUchiwakeMonth.FFldBankName2];
			if (bankname2.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankName2, bankname2);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep04_KaihiUchiwakeMonth.FFldBankShitenName2];
			if (bankshitenname2.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankShitenName2, bankshitenname2);

			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankType2, bankkozatype2);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankNo2, bankkozano2);

			// --扱銀行3--
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBanklbl3, lblbank3);

			// 銀行名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep04_KaihiUchiwakeMonth.FFldBankName3];
			if (bankname3.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankName3, bankname3);

			// 銀行支店名(フォントサイズ調整)
			f = (TextField)rep.Fields[CRep04_KaihiUchiwakeMonth.FFldBankShitenName3];
			if (bankshitenname3.Length > 10)
			{
				f.Font.Size = 6;
			}
			else
			{
				f.Font.Size = (float)9.75;
			}
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankShitenName3, bankshitenname3);

			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankType3, bankkozatype3);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankNo3, bankkozano3);

			// --扱銀行9--
			// --扱銀行9--
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBanklbl4, lblbank9);
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankName4, bankname9);
			//setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBanklblTxt, bankgenkintxt);

			// 発行日
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldDateOut, $"{DateTime.Now:yyyy年MM月dd日}");

			// ページ番号
			setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldPage, pageno);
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

			if (row[F_KaihiName] != DBNull.Value) // 会費名が空なら空行とみなす (0円会費は\0、空行は空欄を実現するため下記コードとなっている)
			{
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldKaihiName, row[F_KaihiName]);
				setCost_zero(rep, CRep04_KaihiUchiwakeMonth.FFldCost, row[F_Cost]);
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankIdx, row[F_BankIdx]);
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBiko, row[F_Biko]);
			}
			else
			{
				// 各項目に空をセット
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldKaihiName, "");
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldCost, "");
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBankIdx, "");
				setFieldValue(rep, CRep04_KaihiUchiwakeMonth.FFldBiko, "");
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

