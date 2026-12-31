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
	/// 医療機関情報印刷
	/// tachi
	/// </summary>
	class ReportIryoKikanJoho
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
		public ReportCommon.eOpSign OpSign { get; set; }

		private int MAX_LINE = 1;
		private string FldKamoku = "F_Kamoku";

		//¶ 2026/12/31 CC 2 行以上入る欄の文字を縮めるときの、大きさの刻みと下限（ポイント）（QA-111）
		private const double FitFontStep = 0.25;
		private const double FitFontMin = 5;

		/// <summary>設計したフォントの大きさ（縮めた欄を、次のページで元の大きさに戻すために使う）</summary>
		private Dictionary<string, double> designFontSizes = new Dictionary<string, double>();

		/// <summary>
		/// 
		/// </summary>
		public ReportIryoKikanJoho(DBView _outview)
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

			RepReportInfo repinfo = new RepReportInfo
												(
													ReportFile,
													ReportProp.CRepIryoKikan,
													//¶ 2026/12/15 CC 印刷ジョブ名に、帳票の名前を入れた（以前は空で、PDF の最初のファイル名が定義の中の英字の名前になっていた）
													"医療機関情報",
													MAX_LINE,
													outView
												);

			repinfo.StartPage += Repinfo_StartPage;
			repinfo.PrintSection += Repinfo_PrintSection;

			//¶ 2026/12/22 CC OP前・OP後サイン。題名の右端。直径 850（約 15mm）。ページヘッダーの高さ（876）に収める
			ReportCommon.SetOpSign(repinfo, new ReportCommon.OpSignInfo(OpSign, RepSectionType.PageHeader, 9700, 0, 850));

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

		private void Repinfo_StartPage(object sender, RepReportEventArgs e)
		{
			RepReport rep = (RepReport)sender;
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

		private void Repinfo_PrintSection(object sender, RepReportEventArgs e)
		{
			if (e.Source.Section != RepSectionType.Detail)
			{
				return;
			}

			RepReport rep = (RepReport)sender;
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
			//¶ 2026/12/31 CC 未設定（空か 0）、または開設主体マスターに無いときは空欄にする（QA-114）
			//¶ 2026/12/31 CC （FindRow は見つからないと先頭の行へ移るので、戻り値を見ないと先頭の「国」が出ていた）
			string kaisetsu = "";
			if (dvKaisetsuShutai.FindRow(xrow[t_iryokikan.FIRK_KaisetsuShutai]) == true)
			{
				kaisetsu = $"{dvKaisetsuShutai.CurrentRow[t_kaisetsushutai.FKST_Name]}";
			}
			setFieldValue(rep, CRepIryoKikan.FF_Kaisetsu, kaisetsu);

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
			//¶ 2026/12/31 CC 開設主体と同じく、未設定（空か 0）、または組コードマスターに無いときは空欄にする（QA-114）
			string kumimei = "";
			if (dvKumi.FindRow(xrow[t_iryokikan.FIRK_KumiCode]) == true)
			{
				kumimei = $"{Cast.String(xrow[t_iryokikan.FIRK_KumiCode]).PadLeft(2, '0')}　{dvKumi.CurrentRow[t_kumicd.FKMC_Name]}";
			}
			setFieldValue(rep, CRepIryoKikan.FF_Kumimei, kumimei);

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
				//¶ 2026/12/31 CC 科目が空の行と、診療科マスタに無い科目の行は出さない（QA-182）
				//¶ 2026/12/31 CC （FindRow は見つからないと先頭の行へ移るので、戻り値を見ないと先頭の科目が出ていた）
				DataRowView[] rows = dvIryokikan_shinryoka.DataView.FindRows(Cast.String(xrow[t_iryokikan.FID_Iryokikan]))
					.Where(x => dvKamoku.FindRow(x[t_shinryoka.FID_Shinryoka]) == true)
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

		//¶ 2026/12/31 CC 帳票の部品と同じ測り方に変えた。使うのは、2 行以上入る欄だけ（QA-111）
		/// <summary>
		/// 欄の幅で改行した文字が、いまのフォントの大きさでは、欄の高さに収まらないかどうかを調べる。
		/// </summary>
		bool isOverflow(RepTextField fld, string text)
		{
			//¶ 2026/12/31 CC 欄の内側の大きさ（twip）を、ポイントに直す（1 ポイント = 20 twip）
			double width = ( fld.Width - fld.MarginLeft - fld.MarginRight ) / 20.0;
			double height = ( fld.Height - fld.MarginTop - fld.MarginBottom ) / 20.0;

			RepFontMetrics metrics = RepFontMetrics.Get(fld.Font.DrawName, fld.Font.Bold, fld.Font.Italic);
			int lines = RepLineBreaker.Split(text, metrics, width / fld.Font.Size).Count;

			return ( lines * metrics.LineHeight * fld.Font.Size > height );
		}

		//¶ 2026/12/31 CC 追加（QA-111）
		/// <summary>
		/// 2 行以上入る欄で、改行しても収まらない文字を、フォントを小さくして収める。下限の大きさでも収まらなければ、省いて「…」を付ける。
		/// 1 行しか入らない欄は、何もしない（帳票の部品が、横に縮めるか、末尾を「…」にする。RepTextField.ShrinkTextToFit）。
		/// </summary>
		void fitText(RepTextField fld)
		{
			//¶ 2026/12/31 CC フォントの大きさは前のページの値を持ち越すので、設計した大きさに戻す
			if (designFontSizes.ContainsKey(fld.Name) == false)
			{
				designFontSizes.Add(fld.Name, fld.Font.Size);
			}
			fld.Font.Size = designFontSizes[fld.Name];

			//¶ 2026/12/31 CC 改行しない欄と、2 行が入らない高さの欄は、帳票の部品に任せる
			if (fld.WordWrap == false || isOverflow(fld, "1\n2") == true)
			{
				return;
			}

			while (isOverflow(fld, fld.Text) == true && fld.Font.Size - FitFontStep >= FitFontMin)
			{
				fld.Font.Size -= FitFontStep;
			}

			if (isOverflow(fld, fld.Text) == true)
			{
				fld.Text = omitTail(fld, fld.Text);
			}
		}

		//¶ 2026/12/31 CC 追加（QA-111）
		/// <summary>
		/// 欄に収まる所まで末尾を省いて、「…」を付ける。
		/// </summary>
		string omitTail(RepTextField fld, string text)
		{
			//¶ 2026/12/31 CC 字の途中（サロゲートの組など）で切らないように、文字要素の区切りで切る
			int[] starts = System.Globalization.StringInfo.ParseCombiningCharacters(text);

			//¶ 2026/12/31 CC 残す文字要素の数を、収まる数（fit）と収まらない数（over）の間を半分ずつ狭めて求める
			int fit = 0;
			int over = starts.Length;
			while (over - fit > 1)
			{
				int mid = ( fit + over ) / 2;
				if (isOverflow(fld, text.Substring(0, starts[mid]) + "…") == true)
				{
					over = mid;
				}
				else
				{
					fit = mid;
				}
			}

			return text.Substring(0, starts[fit]).TrimEnd() + "…";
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

				//¶ 2026/12/31 CC 欄に収まらない文字は、帳票の部品の動き（改行・横に縮める・末尾を「…」にする）に任せ、
				//¶ 2026/12/31 CC 足りない分（2 行以上入る欄で、改行しても収まらないとき）だけ、ここで補う（QA-111）
				fitText(fld);
			}
			else
			{
				ErrLog.WriteLine($"レポートフィールド「{fldname}」は見つかりません。");
			}
		}
	}
}
