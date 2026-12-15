using ComponentFile;
using ComponentIO;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// 宛名ラベルの宛先の CSV ファイル作成クラス
	/// 宛名ラベルの対象一覧で出力チェックのある宛先を、1行＝ラベル1枚で出力します。
	/// 出力内容の確認と、Excel・Word の差し込み印刷などに使います。
	/// 1行目を見出しとして UTF-8（BOM 付き）・カンマ区切りで出力します（会員データの CSV と同じ形式）。
	/// </summary>
	class AppAtenaLabelCsvFile
	{
		/// <summary>
		/// 処理結果
		/// </summary>
		public enum eResut
		{
			/// <summary></summary>
			None,
			/// <summary>成功</summary>
			Success,
			/// <summary>ファイルに保存出来ない</summary>
			CannotFileSave,
			/// <summary>該当データがない</summary>
			DataNotFound,
		}

		/// <summary>出力ファイル名の先頭（後ろに _yyMMdd.csv を付加）</summary>
		const string FileNamePrefix	= "宛名ラベル";

		/// <summary>出力文字コード</summary>
		//¶ 2026/12/11 CC 氏名に Shift_JIS で表せない文字（異体字）があるため、会員データの CSV と同じ UTF-8（BOM 付き）で出力する
		static readonly Encoding Utf8Bom = new UTF8Encoding(true);

		/// <summary>見出し。前半は確認用の項目、「宛先区分」から後ろはラベルの印字内容</summary>
		static readonly string[] Headers =
		{
			"参加医会",
			"重複番号",
			"重複数",
			"会員コード",
			"会員名",
			"会員区分",
			"文書送付先",
			"所属医療機関コード",
			"所属医療機関名",
			"宛先区分",
			"郵便番号",
			"住所1",
			"住所2",
			"医療機関名",
			"宛名",
			"敬称",
		};

		/// <summary>保存先。指定されていないときは null</summary>
		string file;

		/// <summary>
		/// ログ情報を取得します。
		/// </summary>
		public LogTable Logs { get; private set; }

		/// <summary>
		/// CSV ファイルを作成します。保存先が指定されていない場合は何もしません。
		/// </summary>
		/// <param name="rows">出力する宛先。この並びで出力します</param>
		public eResut Create(List<ReportFlexAtenaLabel2.Row> rows)
		{
			eResut result = eResut.None;

			if (file == null)
			{
				return result;
			}

			Logs = new LogTable();

			Logs.Apend(LogTable.eStatus.None, "宛名ラベルCSVの作成処理を開始します。");

			if (rows.Count == 0)
			{
				Logs.Apend(LogTable.eStatus.Error, "出力対象のデータがありません。一覧に出力チェックのある行がありません。");

				result = eResut.DataNotFound;
			}
			else
			{
				StringBuilder sb = new StringBuilder();

				sb.AppendLine(string.Join(",", Headers));

				foreach (ReportFlexAtenaLabel2.Row row in rows)
				{
					//¶ 2026/12/11 CC 並びは Headers と同じにすること
					string[] vals =
					{
						row.IkaiName,
						//¶ 2026/12/14 CC 重複は、一覧の「1/3」を番号と数に分けて出す（「1/3」のままだと、Excel で日付に変わる）。重複がない行は空
						(row.DupCount > 1) ? row.DupNo.ToString() : "",
						(row.DupCount > 1) ? row.DupCount.ToString() : "",
						row.KaiinCode,
						row.KaiinName,
						row.KaiinKbn,
						row.Sofusaki,
						row.IryoCode,
						row.IryoName,
						row.Dest,
						row.Post,
						row.AddA,
						row.AddB,
						row.Shisetsu,
						row.Atena,
						row.Keisho,
					};

					sb.AppendLine(string.Join(",", vals.Select(v => escape(getText(v)))));
				}

				Logs.Apend(LogTable.eStatus.None, $"出力チェックのある{rows.Count}件の宛先を作成しました。");

				Logs.Apend(LogTable.eStatus.None, $"CSVファイルを作成します。");
				Logs.Apend(LogTable.eStatus.None, $"ファイルパス：{file}");

				//¶ 2026/12/11 CC ※ FileText の既定の文字コードは実行中に変わり得るため、明示的に指定する
				if (FileText.Write(file, sb.ToString(), Utf8Bom) == false)
				{
					Logs.Apend(LogTable.eStatus.Error, $"ファイルの書き込みに失敗しました。{Path.GetFileName(file)}は、他で使用されている可能性があります。");

					result = eResut.CannotFileSave;
				}
				else
				{
					result = eResut.Success;
				}
			}

			if (result != eResut.Success)
			{
				Logs.Apend(LogTable.eStatus.Error, $"宛名ラベルCSVの作成に失敗したため、処理を中断しました。");
			}
			else
			{
				Logs.Apend(LogTable.eStatus.Success, $"宛名ラベルCSVの作成が完了しました。");
			}

			return result;
		}

		/// <summary>
		/// 保存先を指定するダイアログを表示します。
		/// ファイル名の初期値は、システム日付から作成した「宛名ラベル_yyMMdd.csv」です。
		/// </summary>
		public void ShowSaveFilePath()
		{
			file = null;

			SaveFileDialog	fd		= new SaveFileDialog();

			fd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
			fd.FileName			= $"{FileNamePrefix}_{DateTime.Now.ToString("yyMMdd")}.csv";
			fd.Filter			= "CSVファイル|*.csv";
			fd.FilterIndex		= 0;
			fd.Title			= "保存先を指定してください。";
			fd.RestoreDirectory = true;

			if (fd.ShowDialog() == DialogResult.OK)
			{
				file = fd.FileName;
			}
			fd.Dispose();
		}

		/// <summary>
		/// 文字列の項目を取得します。未登録は空文字にし、前後の空白と改行を取り除きます。
		/// </summary>
		string getText(string val)
		{
			return (val ?? "").Replace("\r", "").Replace("\n", "").Trim();
		}

		/// <summary>
		/// CSV の1項目として出力できる形にします。カンマ・ダブルクォートを含む場合は、ダブルクォートで囲みます。
		/// </summary>
		string escape(string val)
		{
			if (val.IndexOf(',') >= 0 || val.IndexOf('"') >= 0)
			{
				return "\"" + val.Replace("\"", "\"\"") + "\"";
			}

			return val;
		}
	}
}
