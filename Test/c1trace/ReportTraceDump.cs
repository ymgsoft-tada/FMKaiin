// 計測用のビルドにだけ入れる（build.sh が、コンパイルの対象に足す）。製品には入らない。
//
// 一括の描画（PDF・印刷）で、区画のイベントが終わった時点の、その区画の項目の値を、ファイルへ書く。
// 新しい帳票エンジンに同じ値を渡して、C1 と同じ出力になるかを確かめるための入力にする。
// 環境変数 FMK_DUMP に、書く先のファイルを指定したときだけ動く。
//
// 記録の形（1 行に 1 つ。タブ区切り。文字の中のタブ・改行・\ は、\t・\n・\r・\\ に置き換える）:
//   REP   帳票の名前  1 ページの行数(MaxLine)  最大ページ数  行数  定義ファイルの名前
//   PAGE  start|end   C1 のページ
//   SEC   S|P         区画  C1 のページ  区画を表示するか(1・0)        S = StartSection の後、P = PrintSection の後
//   T     名前 表示 Left Top Width Height MarginLeft MarginTop MarginRight MarginBottom
//         フォントの名前 大きさ 太字 斜体 下線 Align TextFitMode WordWrap 文字の色(AARRGGBB) 文字        文字の項目
//   H     名前 表示 Left Top Width Height                                                              そのほかの項目（線など）
// T・H は、直前の SEC の区画に置かれた項目。位置と大きさの単位は twip。
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using C1.Win.FlexReport;

namespace App
{
	public static class ReportTraceDump
	{
		static readonly string path = Environment.GetEnvironmentVariable("FMK_DUMP");
		static readonly object gate = new object();
		static StreamWriter writer;

		/// <summary>一括の描画に使う帳票に、値の記録をつなぐ。ReportFlex.cs のイベントの処理より後に呼ばれるように、後からつなぐこと</summary>
		/// <param name="rep">一括の描画に使う帳票</param>
		/// <param name="info">帳票の名前・1 ページの行数・最大ページ数・行数・定義ファイルの名前を、タブ区切りで返す（描画を始めた時点の値を取るため、関数で受け取る）</param>
		public static void Hook(C1FlexReport rep, Func<string> info)
		{
			if (string.IsNullOrEmpty(path) == true)
			{
				return;
			}
			rep.StartReport += delegate (object sender, EventArgs e) { Write("REP\t" + info()); };
			rep.StartPage += delegate (object sender, ReportEventArgs e) { Write("PAGE\tstart\t" + e.Page); };
			rep.EndPage += delegate (object sender, ReportEventArgs e) { Write("PAGE\tend\t" + e.Page); };
			rep.StartSection += delegate (object sender, ReportEventArgs e) { WriteSection("S", (C1FlexReport)sender, e); };
			rep.PrintSection += delegate (object sender, ReportEventArgs e) { WriteSection("P", (C1FlexReport)sender, e); };
		}

		static void WriteSection(string ev, C1FlexReport rep, ReportEventArgs e)
		{
			StringBuilder sb = new StringBuilder();
			sb.Append("SEC\t").Append(ev).Append('\t').Append(e.Section).Append('\t').Append(e.Page)
				.Append('\t').Append(rep.Sections[e.Section].Visible ? 1 : 0);

			foreach (FieldBase field in rep.Fields)
			{
				if (field.Section != e.Section)
				{
					continue;
				}

				TextFieldBase text = field as TextFieldBase;
				sb.Append('\n').Append(text != null ? "T" : "H")
					.Append('\t').Append(Escape(field.Name))
					.Append('\t').Append(field.Visible ? 1 : 0)
					.Append('\t').Append(Number(field.Left))
					.Append('\t').Append(Number(field.Top))
					.Append('\t').Append(Number(field.Width))
					.Append('\t').Append(Number(field.Height));
				if (text == null)
				{
					continue;
				}

				sb.Append('\t').Append(Number(field.MarginLeft))
					.Append('\t').Append(Number(field.MarginTop))
					.Append('\t').Append(Number(field.MarginRight))
					.Append('\t').Append(Number(field.MarginBottom))
					.Append('\t').Append(Escape(text.Font.Name))
					.Append('\t').Append(Number(text.Font.Size))
					.Append('\t').Append(text.Font.Bold ? 1 : 0)
					.Append('\t').Append(text.Font.Italic ? 1 : 0)
					.Append('\t').Append(text.Font.Underline ? 1 : 0)
					.Append('\t').Append(text.Align)
					.Append('\t').Append(text.TextFitMode)
					.Append('\t').Append(text.WordWrap ? 1 : 0)
					.Append('\t').Append(text.ForeColor.ToArgb().ToString("X8"))
					.Append('\t').Append(Escape(TextOf(field)));
			}
			Write(sb.ToString());
		}

		/// <summary>項目の文字。Text は「文字か式」を表す型なので、その中の文字を取り出す</summary>
		static string TextOf(FieldBase field)
		{
			PropertyInfo prop = field.GetType().GetProperty("Text");
			object value = (prop != null) ? prop.GetValue(field, null) : null;
			if (value == null)
			{
				return "";
			}
			// 式のとき（IsExpression）は Expression、文字のときは Value に入っている
			Type type = value.GetType();
			PropertyInfo isExpression = type.GetProperty("IsExpression");
			bool expression = (isExpression != null) && (bool)isExpression.GetValue(value, null);
			PropertyInfo inner = type.GetProperty(expression ? "Expression" : "Value");
			return Convert.ToString((inner != null) ? inner.GetValue(value, null) : value);
		}

		static string Number(double value)
		{
			return value.ToString("R", CultureInfo.InvariantCulture);
		}

		static string Escape(string value)
		{
			if (value == null)
			{
				return "";
			}
			return value.Replace("\\", "\\\\").Replace("\t", "\\t").Replace("\r", "\\r").Replace("\n", "\\n");
		}

		static void Write(string text)
		{
			lock (gate)
			{
				if (writer == null)
				{
					writer = new StreamWriter(path, true, new UTF8Encoding(false));
					writer.AutoFlush = true;
				}
				writer.Write(text + "\n");
			}
		}
	}
}
