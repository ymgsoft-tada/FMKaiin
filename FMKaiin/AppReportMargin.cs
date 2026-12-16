using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ComponentIO;
using ComponentPrint;
using ComponentRegistry;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 帳票の印字の位置の調整（余白設定）の値を、保存先から読み書きする。
	/// </summary>
	/// <remarks>
	/// 値は、帳票ごとに覚える。帳票は「定義ファイルの名前/定義の中の帳票の名前」で見分ける（<see cref="keyOf"/>）。
	/// 用紙ごとに定義ファイルが分かれている帳票（宛名ラベル）は、用紙ごとに別の値になる。
	/// 保存先は、Windows のユーザーごとの設定ファイル（user.config。Properties.Settings の ReportOffsets）。
	/// 読むのは、帳票エンジンが定義を読んだとき（起動時に ComponentPrint.RepReportInfo.MarginProvider へ <see cref="Load"/> を設定する。Program.Main）。
	/// プレビューを開いたときにも、帳票クラスからの直接の印刷のときにも、保存した値で印字の位置が動く。
	///
	/// まだ保存していない帳票は、以前の保存先（レジストリの blank_H・blank_V。0 ～ 100 で、50 が「動かさない」。全部の帳票で 1 組）を読む。
	/// 以前の値は、古い形のまま帳票エンジンに渡す。動く量は「帳票の余白 ×（値 − 50）%」（C1FlexReport のときと同じ量）。
	/// 余白設定の画面で保存した帳票は、それからは、保存したミリの値だけ動く。レジストリには、もう書かない。
	/// </remarks>
	public static class AppReportMargin
	{
		/// <summary>以前の保存先（レジストリ）の名前。横は「_H」、縦は「_V」を後ろに付ける</summary>
		const string LegacyRegName = "blank";
		/// <summary>以前の値の下限</summary>
		const int LegacyMin = 0;
		/// <summary>以前の値の上限</summary>
		const int LegacyMax = 100;

		/// <summary>
		/// 帳票の、保存してある値を読みます。
		/// </summary>
		/// <param name="info">値を当てる帳票</param>
		/// <returns>設定ファイルに保存した値（ミリ）。この帳票の値をまだ保存していないときは、以前の保存先の値（古い形）</returns>
		public static RepMarginSetting Load(RepReportInfo info)
		{
			Tuple<double, double> saved;
			if (readAll().TryGetValue(keyOf(info), out saved) == true)
			{
				return RepMarginSetting.FromMillimeters(saved.Item1, saved.Item2);
			}

			return RepMarginSetting.FromLegacy(readLegacy(LegacyRegName + "_H"), readLegacy(LegacyRegName + "_V"));
		}

		/// <summary>
		/// 帳票の、印字の位置を動かす量を、設定ファイルに保存します。ほかの帳票の値は変えません。
		/// </summary>
		/// <param name="info">値を保存する帳票</param>
		/// <param name="xMm">右へ動かす量（ミリ）。左へは負の値</param>
		/// <param name="yMm">下へ動かす量（ミリ）。上へは負の値</param>
		/// <returns>保存できたら true。できなかったときは、エラーログに理由を残して false</returns>
		public static bool Save(RepReportInfo info, double xMm, double yMm)
		{
			try
			{
				Dictionary<string, Tuple<double, double>> all = readAll();
				all[keyOf(info)] = Tuple.Create(xMm, yMm);

				StringBuilder sb = new StringBuilder();
				foreach (KeyValuePair<string, Tuple<double, double>> kvp in all)
				{
					sb.Append(kvp.Key).Append('=')
						.Append(kvp.Value.Item1.ToString("R", CultureInfo.InvariantCulture)).Append(',')
						.Append(kvp.Value.Item2.ToString("R", CultureInfo.InvariantCulture)).Append('\n');
				}

				Properties.Settings.Default.ReportOffsets = sb.ToString();
				Properties.Settings.Default.Save();
				return true;
			}
			catch (Exception ex)
			{
				ComponentDebug.ErrLog.WriteException(ex);
				return false;
			}
		}

		/// <summary>
		/// 帳票を見分ける名前を作ります。「定義ファイルの名前（フォルダーなし）/定義の中の帳票の名前」。
		/// </summary>
		/// <remarks>
		/// 保存の形（1 行に「名前=横,縦」）で区切りに使う文字（改行）は、名前から取り除く。
		/// </remarks>
		static string keyOf(RepReportInfo info)
		{
			string key = Path.GetFileName(Cast.String(info.Filename)) + "/" + Cast.String(info.Reportname);
			return key.Replace("\r", "").Replace("\n", "").Trim();
		}

		/// <summary>
		/// 設定ファイルに保存してある、全部の帳票の値を読みます。読めない行は、無かったものとして扱います。
		/// </summary>
		/// <returns>帳票を見分ける名前（大文字と小文字は区別しない）から、横と縦の量（ミリ）への対応</returns>
		static Dictionary<string, Tuple<double, double>> readAll()
		{
			Dictionary<string, Tuple<double, double>> all = new Dictionary<string, Tuple<double, double>>(StringComparer.OrdinalIgnoreCase);
			string src = Cast.String(Properties.Settings.Default.ReportOffsets);

			foreach (string line in src.Split('\n'))
			{
				// 名前に「=」が入っていてもよいように、最後の「=」で分ける
				int pos = line.LastIndexOf('=');
				if (pos <= 0)
				{
					continue;
				}

				string[] values = line.Substring(pos + 1).Trim().Split(',');
				double xMm;
				double yMm;
				if (values.Length != 2
					|| double.TryParse(values[0], NumberStyles.Float, CultureInfo.InvariantCulture, out xMm) == false
					|| double.TryParse(values[1], NumberStyles.Float, CultureInfo.InvariantCulture, out yMm) == false
					|| double.IsNaN(xMm) == true || double.IsInfinity(xMm) == true
					|| double.IsNaN(yMm) == true || double.IsInfinity(yMm) == true)
				{
					continue;
				}

				all[line.Substring(0, pos).Trim()] = Tuple.Create(xMm, yMm);
			}
			return all;
		}

		/// <summary>
		/// 以前の保存先（レジストリ）の値を読みます。値が無いときは「動かさない」を返します。
		/// </summary>
		/// <param name="name">レジストリの名前</param>
		/// <returns>0 ～ 100 の値</returns>
		static int readLegacy(string name)
		{
			int value = Cast.Int(RegCommon.Read(name), RepMarginSetting.LegacyCenter);
			return Math.Max(LegacyMin, Math.Min(LegacyMax, value));
		}
	}
}
