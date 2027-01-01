using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using ComponentIO;
using ComponentPrint;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 帳票クラス（Report○○）で共通に使う処理
	/// </summary>
	public static class ReportCommon
	{
		/// <summary>
		/// OP前・OP後サインの区分
		/// </summary>
		public enum eOpSign
		{
			/// <summary>出さない</summary>
			None = 0,
			/// <summary>OP前</summary>
			Mae = 1,
			/// <summary>OP後</summary>
			Ato = 2,
		}

		/// <summary>
		/// OP前・OP後サイン（帳票の右上に出す、赤い丸囲みの文字）の指定。
		/// 位置と大きさは twip。位置は、置くセクションの左上から測る。
		/// </summary>
		public class OpSignInfo
		{
			/// <summary>区分</summary>
			public eOpSign Kind { get; }
			/// <summary>置くセクション</summary>
			public RepSectionType Section { get; }
			/// <summary>丸の左端</summary>
			public double Left { get; }
			/// <summary>丸の上端</summary>
			public double Top { get; }
			/// <summary>丸の直径</summary>
			public double Size { get; }

			/// <summary>
			/// コンストラクタ
			/// </summary>
			/// <param name="kind">区分</param>
			/// <param name="section">置くセクション</param>
			/// <param name="left">丸の左端</param>
			/// <param name="top">丸の上端</param>
			/// <param name="size">丸の直径</param>
			public OpSignInfo(eOpSign kind, RepSectionType section, double left, double top, double size)
			{
				Kind = kind;
				Section = section;
				Left = left;
				Top = top;
				Size = size;
			}
		}

		/// <summary>OP前・OP後サインの丸のフィールド名</summary>
		public const string OpSignCircleName = "FldOpSignCircle";
		/// <summary>OP前・OP後サインの文字のフィールド名</summary>
		public const string OpSignTextName = "FldOpSignText";

		/// <summary>
		/// 帳票に、OP前・OP後サイン（赤い丸と、その中の文字）を出すように設定する。
		/// 帳票の定義（.rep）には項目を置かず、定義を読み込むたびに足す。区分が「出さない」のときは何もしない。
		/// </summary>
		/// <param name="repinfo">帳票。LoadReport を呼ぶ前（プレビューに渡す前）のもの</param>
		/// <param name="info">サインの指定</param>
		public static void SetOpSign(RepReportInfo repinfo, OpSignInfo info)
		{
			if (info.Kind == eOpSign.None)
			{
				return;
			}

			repinfo.ReportLoaded += (sender, e) => addOpSign(((RepReportInfo)sender).Report, info);
		}

		/// <summary>
		/// 読み込んだ帳票に、サインの丸と文字の項目を足す
		/// </summary>
		static void addOpSign(RepReport rep, OpSignInfo info)
		{
			Color color = Color.Red;

			// 丸（塗りつぶしなし）
			RepShapeField circle = new RepShapeField(RepShapeType.Ellipse);
			circle.Name = OpSignCircleName;
			circle.Section = info.Section;
			circle.Left = info.Left;
			circle.Top = info.Top;
			circle.Width = info.Size;
			circle.Height = info.Size;
			circle.LineWidth = 25;
			circle.LineColor = color;
			rep.Fields.Add(circle);

			// 文字（丸と同じ位置・大きさの欄の中央に置く）。文字の大きさは丸の直径に合わせる（15mm で 14pt、12mm で 12pt）
			RepTextField text = new RepTextField();
			text.Name = OpSignTextName;
			text.Section = info.Section;
			text.Left = info.Left;
			text.Top = info.Top;
			text.Width = info.Size;
			// 文字が丸の中心より少し下に出るので、欄の高さを縮めて上へ寄せる（直径の 2% ぶん。上の位置は変えない＝負の値にしない）
			text.Height = info.Size - 2 * Math.Round(info.Size * 0.02);
			text.Align = RepAlign.CenterMiddle;
			text.WordWrap = false;
			text.ForeColor = color;
			// ＭＳ ゴシックの太字は線が細いので、太字の字形を持つ Meiryo UI にする
			text.Font.Name = "Meiryo UI";
			text.Font.Size = Math.Round(info.Size / 60);
			text.Font.Bold = true;
			text.Text = (info.Kind == eOpSign.Mae) ? "OP前" : "OP後";
			rep.Fields.Add(text);
		}

		//¶ 2026/12/31 CC ここから GetKoza・createKoza まで追加（QA-009・QA-178）
		/// <summary>銀行コードマスタに無い銀行の、銀行名の代わりに出す文字</summary>
		public const string UnknownBankName = "＊銀行不明＊";
		/// <summary>銀行コードマスタに無い支店の、支店名の代わりに出す文字</summary>
		public const string UnknownShitenName = "＊支店不明＊";

		/// <summary>
		/// 帳票に出す銀行名を取得します。登録されている銀行が銀行コードマスタに無いときは <see cref="UnknownBankName"/>、銀行コードが未登録（0）のときは空文字。
		/// 銀行に渡すもの（FB データ、総合振込）には使わないこと。余計な文字があると、受け付けられないおそれがあるため。
		/// </summary>
		/// <param name="bankCode">銀行コード</param>
		/// <param name="shitenCode">支店コード</param>
		public static string GetBankName(int bankCode, int shitenCode)
		{
			t_bank_code shiten = AppGlobal.BankCodeMg.GetBankCodeRow(bankCode, shitenCode);
			if (shiten != null)
			{
				return shiten.BCD_FullName;
			}

			BankCode bank = AppGlobal.BankCodeMg.GetBankCode(bankCode);
			if (bank != null)
			{
				return bank.Name;
			}

			return (bankCode == 0) ? "" : UnknownBankName;
		}

		/// <summary>
		/// 帳票に出す支店名を取得します。登録されている支店か、その銀行が銀行コードマスタに無いときは <see cref="UnknownShitenName"/>、支店コードが未登録（0）のときは空文字。
		/// 銀行に渡すもの（FB データ、総合振込）には使わないこと。余計な文字があると、受け付けられないおそれがあるため。
		/// </summary>
		/// <param name="bankCode">銀行コード</param>
		/// <param name="shitenCode">支店コード</param>
		public static string GetShitenName(int bankCode, int shitenCode)
		{
			t_bank_code shiten = AppGlobal.BankCodeMg.GetBankCodeRow(bankCode, shitenCode);
			if (shiten != null)
			{
				return shiten.BCD_NameShiten;
			}

			// 登録されている銀行が銀行コードマスタに無いときは、支店コードが未登録でも、支店を不明とする
			bool unknownBank = (bankCode != 0 && AppGlobal.BankCodeMg.GetBankCode(bankCode) == null);

			return (shitenCode == 0 && unknownBank == false) ? "" : UnknownShitenName;
		}

		/// <summary>
		/// 帳票に出す口座の値。登録の無い値は、空文字（口座区分は None）
		/// </summary>
		public class KozaInfo
		{
			/// <summary>銀行コード（4 桁）</summary>
			public string BankCode { get; internal set; } = "";
			/// <summary>銀行名（<see cref="GetBankName"/> の値）</summary>
			public string BankName { get; internal set; } = "";
			/// <summary>支店コード（3 桁）</summary>
			public string ShitenCode { get; internal set; } = "";
			/// <summary>支店名（<see cref="GetShitenName"/> の値）</summary>
			public string ShitenName { get; internal set; } = "";
			/// <summary>口座区分</summary>
			public eTypeKoza KozaType { get; internal set; } = eTypeKoza.None;
			/// <summary>口座番号（7 桁）</summary>
			public string KozaNo { get; internal set; } = "";
			/// <summary>口座名義</summary>
			public string KozaName { get; internal set; } = "";
		}

		/// <summary>
		/// 会員の指定口座のうち、支払方法に当たる口座の値を取得します。口座引落でない支払方法は、すべて登録なしで返します。
		/// </summary>
		/// <param name="xrow">会員</param>
		/// <param name="shiharai">支払方法</param>
		public static KozaInfo GetKoza(t_kaiin xrow, eShiharai shiharai)
		{
			switch (shiharai)
			{
				case eShiharai.Koza1:
					return createKoza(xrow.Kaiin_BankCode1, xrow.Kaiin_BankShitenCode1, xrow.Kaiin_BankKozaType1, xrow.Kaiin_BankKozaNo1, xrow.Kaiin_BankKozaName1);

				case eShiharai.Koza2:
					return createKoza(xrow.Kaiin_BankCode2, xrow.Kaiin_BankShitenCode2, xrow.Kaiin_BankKozaType2, xrow.Kaiin_BankKozaNo2, xrow.Kaiin_BankKozaName2);

				case eShiharai.Koza3:
					return createKoza(xrow.Kaiin_BankCode3, xrow.Kaiin_BankShitenCode3, xrow.Kaiin_BankKozaType3, xrow.Kaiin_BankKozaNo3, xrow.Kaiin_BankKozaName3);
			}

			return new KozaInfo();
		}

		/// <summary>
		/// 会費（医会）の振込先の口座の値を取得します。口座名義はカナです。
		/// </summary>
		/// <param name="xrow">会費</param>
		public static KozaInfo GetKoza(t_kaihi xrow)
		{
			return createKoza(xrow.Kaihi_BankCode, xrow.Kaihi_BankCodeShiten, xrow.Kaihi_BankKozaType, xrow.Kaihi_BankKozaNo, xrow.Kaihi_BankKozaNameKana);
		}

		/// <summary>
		/// 登録されている値から、帳票に出す口座の値を作ります。
		/// 銀行コードマスタに無い銀行・支店は、名称の代わりに印（<see cref="UnknownBankName"/>・<see cref="UnknownShitenName"/>）を出し、登録のある値はそのまま出します。
		/// </summary>
		static KozaInfo createKoza(int bankCode, int shitenCode, eTypeKoza kozaType, string kozaNo, string kozaName)
		{
			KozaInfo koza = new KozaInfo();

			// 未入力のコードは、NULL のほかに 0 でも入っている。口座区分だけが残っていても、口座の登録は無いものとする
			if (bankCode == 0 && shitenCode == 0 && kozaNo == "" && kozaName == "")
			{
				return koza;
			}

			if (bankCode != 0)
			{
				koza.BankCode = bankCode.ToString().PadLeft(4, '0');
			}
			koza.ShitenCode = GetShitenCodeText(bankCode, shitenCode);

			koza.BankName = GetBankName(bankCode, shitenCode);
			koza.ShitenName = GetShitenName(bankCode, shitenCode);

			koza.KozaType = kozaType;
			koza.KozaNo = GetKozaNoText(kozaNo);
			koza.KozaName = kozaName;

			return koza;
		}

		/// <summary>
		/// 帳票に出す支店コード（3 桁）。未登録のときは空にする（QA-012）
		/// </summary>
		public static string GetShitenCodeText(int bankCode, int shitenCode)
		{
			// 支店コードの 000 は、その銀行の支店として銀行コードマスタにあるときだけ、登録ありとする
			if (shitenCode == 0 && AppGlobal.BankCodeMg.GetBankCodeRow(bankCode, shitenCode) == null)
			{
				return "";
			}
			return shitenCode.ToString().PadLeft(3, '0');
		}

		/// <summary>
		/// 帳票に出す口座番号（7 桁）。未登録のときは空にする（QA-012）
		/// </summary>
		public static string GetKozaNoText(string kozaNo)
		{
			string no = kozaNo.Trim();

			return no == "" ? "" : no.PadLeft(7, '0');
		}

		//¶ 2026/12/31 CC 追加（QA-118・QA-130・QA-179）
		// 会費マスターに無い会費の引落データ。旧データ移行で会費をクリアすると残る。落とすと合計が引落データと合わなくなるので、帳票に出して知らせる
		/// <summary>会費マスターに無い会費の、並べ替え用の会費コード（最後に並べる）</summary>
		public const int NoKaihiCD = int.MaxValue;
		/// <summary>会費マスターに無い会費をまとめた行の、会費 ID の代わりの値（会費マスターの ID とは重ならない）</summary>
		public const int NoKaihiID = -1;
		/// <summary>会費マスターに無い会費の行に出す会費名（会費コードの欄は空にする）</summary>
		public const string NoKaihiName = "＊会費不明＊";

		/// <summary>
		/// 会費マスターに無い会費の引落データを帳票に出すことを知らせます。帳票を出す前（プレビューを開く前）に 1 回だけ呼びます。
		/// </summary>
		/// <param name="exists">帳票に、会費マスターに無い会費の行があるか。無いときは何もしない</param>
		public static void ShowNoKaihi(bool exists)
		{
			if (exists == true)
			{
				AppMsgBox.Show(AppMsgBoxIndex.NotFoundHikiotoshiKaihi);
			}
		}

		//¶ 2027/01/01 CC 追加（QA-181）
		/// <summary>
		/// 会員マスターに無い会員の引落データを帳票に出すときの、氏名の欄の文字を返します（会員コードの欄は空にする）。
		/// 落とすと合計が引落データと合わなくなるので、氏名の代わりに会員 ID を出します。
		/// </summary>
		/// <param name="kaiinID">会員 ID</param>
		public static string GetNoKaiinName(int kaiinID)
		{
			return $"（会員マスタなし ID:{kaiinID}）";
		}

		//¶ 2027/01/01 CC 追加（QA-113）
		/// <summary>
		/// 帳票に出す、医療機関の併設施設を返します。介護施設・その他の両方がオンなら並べて出します。その他の名称は、その他がオンのときだけ出します。
		/// </summary>
		/// <param name="irk">医療機関（t_iryokikan の行）</param>
		public static string GetHeisetsuText(DataRow irk)
		{
			string heisetsu = "";
			if (Cast.Bool(irk[t_iryokikan.FIRK_Kaigo]) == true)
			{
				heisetsu = "介護施設";
			}
			if (Cast.Bool(irk[t_iryokikan.FIRK_Etc]) == true)
			{
				string etc = "その他";
				if (Cast.String(irk[t_iryokikan.FIRK_Memo]).Trim() != "")
				{
					etc += $"：{Cast.String(irk[t_iryokikan.FIRK_Memo]).Trim()}";
				}
				heisetsu = $"{heisetsu}　{etc}".Trim('　');
			}
			return heisetsu;
		}

		/// <summary>
		/// ページ番号の文字列（ページ/総ページ数）を返します。全体が 1 ページのときは空文字。
		/// </summary>
		/// <param name="page">現在のページ(1～)</param>
		/// <param name="rowCount">帳票に出す行の総数</param>
		/// <param name="maxLine">1 ページの行数</param>
		public static string GetPageNoText(int page, int rowCount, int maxLine)
		{
			if (maxLine <= 0)
			{
				return "";
			}

			int maxPage = (rowCount / maxLine) + ((rowCount % maxLine) != 0 ? 1 : 0);
			if (maxPage <= 1)
			{
				return "";
			}

			return $"{page}/{maxPage}";
		}

		//¶ 2027/01/01 CC 追加（QA-125）
		/// <summary>
		/// 金額のように、途中で折り返したり「…」で切れたりすると読み違える文字を、字を小さくして、欄の中で 1 行に収める。
		/// 2 行が入る高さの欄で使う（1 行しか入らない高さの欄は、帳票の部品が横に縮める。RepTextField.ShrinkTextToFit）。
		/// 欄の設計した字の大きさを覚えておくので、帳票クラスごとに 1 つ作って使い続ける。
		/// </summary>
		public class OneLineFitter
		{
			/// <summary>欄ごとの、設計した字の大きさ</summary>
			readonly Dictionary<string, double> designSizes = new Dictionary<string, double>();

			/// <summary>
			/// 欄に入っている文字に合わせて、字の大きさを決める。設計した大きさで 1 行に入る文字は、その大きさのまま。
			/// 欄に文字を入れるたびに呼ぶこと（字の大きさは、前の行・前のページの値が残るため）。
			/// </summary>
			/// <param name="fld">フィールド</param>
			public void Fit(RepTextField fld)
			{
				if (fld == null)
				{
					return;
				}

				if (designSizes.TryGetValue(fld.Name, out double size) == false)
				{
					size = fld.Font.Size;
					designSizes.Add(fld.Name, size);
				}

				// 欄の内側の幅を、ポイントに直す（1 ポイント = 20 twip）。文字の幅は、字の大きさを 1 とした割合
				double width = (fld.Width - fld.MarginLeft - fld.MarginRight) / 20.0;
				double textWidth = RepFontMetrics.Get(fld.Font.DrawName, fld.Font.Bold, fld.Font.Italic).MeasureWidth(fld.Text);

				if (textWidth > width / size)
				{
					// 欄の幅ちょうどにすると、計算の誤差で折り返すことがあるので、わずかに小さくする。
					// 切れたり割れたりして読み違えるよりよいので、下限は設けない
					size = (width - 0.01) / textWidth;
				}
				fld.Font.Size = size;
			}
		}
	}
}
