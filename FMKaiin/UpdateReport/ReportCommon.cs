using System;
using System.Drawing;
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
	}
}
