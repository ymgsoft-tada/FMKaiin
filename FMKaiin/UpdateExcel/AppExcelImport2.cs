using ComponentExcel;
using ComponentDebug;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// Excelファイル取込の基底クラス
	/// ファイルの読込・見出し行の特定・進捗表示・ログを受け持つ。
	/// 取込先ごとの検証と反映は派生クラスで実装する。
	/// C1Excel の代わりに comset の ComponentExcel(XlsBook など)を使う版。C1Excel を使う版は bk\AppExcelImport.cs。
	/// </summary>
	public abstract class AppExcelImport2
	{
		/// <summary>
		/// 取込結果
		/// </summary>
		public enum eResult
		{
			/// <summary>成功</summary>
			Success,
			/// <summary>ファイルを開けない</summary>
			OpenFileFailed,
			/// <summary>必須の見出しがない（対象外のファイル）</summary>
			NothingRequired,
			/// <summary>取込対象のデータがない</summary>
			NoData,
			/// <summary>検証エラーあり（DBは更新していない）</summary>
			ValidateError,
			/// <summary>DBの更新に失敗</summary>
			UpdateFailed,
			/// <summary>その他のエラー</summary>
			Error,
		}

		/// <summary>Excelの行番号（1始まり）を保持する列名</summary>
		protected const string F_RowNo = "_RowNo";

		/// <summary>見出し行を探す範囲（先頭からの行数）</summary>
		const int HEADER_SEARCH_ROWS = 20;

		/// <summary>
		/// Excelから読み込んだデータ。列名は見出しの文字列、値はすべて文字列。
		/// </summary>
		protected DataTable dtSrc;

		/// <summary>
		/// 見出し行より上にある行のセル値（行・列とも0始まり）。
		/// 表の上に書かれた区分などを派生クラスで読むために保持する。
		/// </summary>
		List<string[]> topRows = new List<string[]>();

		/// <summary>取込結果</summary>
		protected eResult execResult;

		/// <summary>ログ内容</summary>
		public LogTable Log { get; private set; }

		//¶ 2026/12/01 CC 旧データ移行の「突合」用。検証と差分の洗い出しだけ行い、DBは更新しない
		/// <summary>
		/// 突合のみ行うか。trueの場合、DBを更新せずに追加・更新の件数と変更内容をログへ出します。
		/// 派生クラスの updateData() は、DBへ書き込む前に commitOrReject() を通すこと。
		/// </summary>
		public bool CheckOnly { get; set; }

		/// <summary>変更内容（項目ごとの変更前後）をログへ出す件数の上限</summary>
		const int DIFF_LOG_MAX = 500;

		/// <summary>正しくない値をログへそのまま出す字数の上限。超える値は、先頭だけを出す</summary>
		const int LOG_VALUE_MAX = 100;

		/// <summary>上限を超える値の、ログへ出す先頭の字数</summary>
		const int LOG_VALUE_HEAD = 30;

		/// <summary>変更内容をログへ出した件数</summary>
		int cntDiffLog = 0;

		/// <summary>
		/// 必須の見出し名。すべて揃っている行を見出し行とみなします。
		/// </summary>
		protected abstract string[] RequiredColumns { get; }

		/// <summary>
		/// 読み込んだデータを検証します。エラーはログへ追加します。
		/// </summary>
		/// <returns>エラーなし：true</returns>
		protected abstract bool validateData();

		/// <summary>
		/// 検証済みのデータをDBへ反映します。
		/// </summary>
		/// <returns>成功：true</returns>
		protected abstract bool updateData();

		/// <summary>
		/// 反映後の処理（共通情報の再取得など）。画面側のスレッドで呼ばれます。
		/// </summary>
		protected virtual void afterUpdate()
		{
		}

		/// <summary>
		/// 取込を実行します。
		/// </summary>
		/// <param name="path">Excelファイルのパス</param>
		public eResult Execute(string path)
		{
			this.Log = new LogTable();
			execResult = eResult.Error;
			cntDiffLog = 0;

			FormBg_Progress prog = new FormBg_Progress();
			prog.TitleText = "しばらくお待ちください。";
			prog.LabelText = "取込を実行しています。";
			prog.Arg = path;
			prog.DoWorkEvent += doImportEvent;
			prog.ShowDialog();
			prog.Dispose();
			prog = null;

			//¶ 2026/12/01 CC 突合のみの場合はDBが変わっていないので、共通情報の再取得は不要
			if (execResult == eResult.Success && CheckOnly == false)
			{
				afterUpdate();
			}

			return execResult;
		}

		/// <summary>
		/// 実際の取込処理
		/// </summary>
		void doImportEvent(object sender, DoWorkEventArgs e)
		{
			FormBg_Progress prog = (FormBg_Progress)sender;
			string path = (string)prog.Arg;

			try
			{
				execResult = loadFileToTable(path);
				if (execResult != eResult.Success)
				{
					return;
				}
				Log.Apend(LogTable.eStatus.None, $"{path}を読み込みました。データ行：{dtSrc.Rows.Count}件");
				prog.AdvanceProgress(30);

				if (dtSrc.Rows.Count == 0)
				{
					Log.Apend(LogTable.eStatus.Error, "取込対象のデータがありません。");
					execResult = eResult.NoData;
					return;
				}

				//¶ 2026/11/14 CC 全行を先に検証し、エラーが1件でもあればDBを更新しない
				if (validateData() == false)
				{
					Log.Apend(LogTable.eStatus.Error, "エラーがあるため、取込を中止しました。データベースは更新していません。");
					execResult = eResult.ValidateError;
					return;
				}
				prog.AdvanceProgress(30);

				if (CheckOnly == true)
				{
					Log.Apend(LogTable.eStatus.None, "突合のみ実行します。データベースは更新しません。");
				}

				if (updateData() == false)
				{
					Log.Apend(LogTable.eStatus.Error, "データベースの更新に失敗しました。");
					execResult = eResult.UpdateFailed;
					return;
				}
				prog.AdvanceProgress(40);

				execResult = eResult.Success;
			}
			catch (Exception ex)
			{
				ErrLog.WriteException(ex);
				Log.Apend(LogTable.eStatus.Error, $"予期せぬエラーが発生しました。{ex.Message}");
				execResult = eResult.Error;
			}
		}

		/// <summary>
		/// Excelファイルの読み込み処理。先頭シートを対象にします。
		/// </summary>
		/// <param name="path">ファイルパス</param>
		eResult loadFileToTable(string path)
		{
			//¶ 2026/12/02 CC 旧システムのテキスト出力（医療機関M.txt など）は、CSVとして読む
			string ext = Path.GetExtension(path).ToLower();
			if (ext == ".txt" || ext == ".csv")
			{
				return loadCsv(path, RequiredColumns, out dtSrc);
			}

			return loadExcel(path, RequiredColumns, out dtSrc, topRows);
		}

		//¶ 2026/12/01 CC 取込対象のほかに参照用のExcel（引落の実績ファイルなど）も読めるよう、読み込み処理を分けた
		/// <summary>
		/// Excelファイルを読み込み、見出し名を列名にした文字列のテーブルにします。先頭シートを対象にします。
		/// </summary>
		/// <param name="path">ファイルパス</param>
		/// <param name="required">必須の見出し名。すべて揃っている行を見出し行とみなす</param>
		/// <param name="dt">読み込んだデータ</param>
		/// <param name="tops">見出し行より上の行の格納先。不要な場合はnull</param>
		protected eResult loadExcel(string path, string[] required, out DataTable dt, List<string[]> tops)
		{
			dt = new DataTable();

			XlsBook book = new XlsBook();

			try
			{
				try
				{
					//¶ 2026/12/16 CC .xls か .xlsx かは、ファイルの中身から決まる
					book.Load(path);
				}
				catch (Exception ex)
				{
					//¶ 2026/11/14 CC Excelで開いたままの場合や、Excel以外のファイルの場合
					ErrLog.WriteException(ex);
					Log.Apend(LogTable.eStatus.Error, "対象外のファイルか、他で使用中の為ファイルをオープンできません。");
					return eResult.OpenFileFailed;
				}

				XlsSheet sheet = book.Sheets[0];

				int headrow = findHeaderRow(sheet, required);
				if (headrow < 0)
				{
					Log.Apend(LogTable.eStatus.Error, "指定されたファイルは、取込対象のファイルではありません。（見出し行が見つかりません）");
					return eResult.NothingRequired;
				}

				// 見出し行より上の行を保持
				if (tops != null)
				{
					tops.Clear();
				}
				for (int r = 0; r < headrow && tops != null; r++)
				{
					string[] vals = new string[sheet.Columns.Count];

					for (int c = 0; c < vals.Length; c++)
					{
						vals[c] = getCellString(sheet, r, c);
					}

					tops.Add(vals);
				}

				// 見出し行から列を作成（Excelの列位置と対応させる）
				List<int> cols = new List<int>();

				dt.Columns.Add(F_RowNo, typeof(int));

				for (int c = 0; c < sheet.Columns.Count; c++)
				{
					string name = getCellString(sheet, headrow, c);

					if (name == "")
					{
						continue;
					}

					//¶ 2026/11/14 CC 同じ見出しが複数ある場合、2つ目以降は「見出し#2」「見出し#3」の列名にして区別する
					if (dt.Columns.Contains(name) == true)
					{
						int no = 2;
						while (dt.Columns.Contains($"{name}#{no}") == true)
						{
							no++;
						}
						name = $"{name}#{no}";
					}

					dt.Columns.Add(name, typeof(string));
					cols.Add(c);
				}

				// 見出し行の次からがデータ行
				for (int r = headrow + 1; r < sheet.Rows.Count; r++)
				{
					DataRow nrow = dt.NewRow();
					bool empty = true;

					nrow[F_RowNo] = r + 1;

					for (int i = 0; i < cols.Count; i++)
					{
						string val = getCellString(sheet, r, cols[i]);

						nrow[i + 1] = val;

						if (val != "")
						{
							empty = false;
						}
					}

					//¶ 2026/11/14 CC 何も入っていない行は読み飛ばす
					if (empty == false)
					{
						dt.Rows.Add(nrow);
					}
				}

				return eResult.Success;
			}
			finally
			{
				book.Dispose();
				book = null;
			}
		}

		/// <summary>
		/// 必須の見出しがすべて揃っている行を探します。
		/// </summary>
		/// <returns>行（0始まり）。見つからない場合は-1</returns>
		int findHeaderRow(XlsSheet sheet, string[] required)
		{
			for (int r = 0; r < sheet.Rows.Count && r < HEADER_SEARCH_ROWS; r++)
			{
				List<string> names = new List<string>();

				for (int c = 0; c < sheet.Columns.Count; c++)
				{
					names.Add(getCellString(sheet, r, c));
				}

				bool found = true;

				foreach (string req in required)
				{
					if (names.Contains(req) == false)
					{
						found = false;
						break;
					}
				}

				if (found == true)
				{
					return r;
				}
			}

			return -1;
		}

		/// <summary>
		/// セルの値を文字列で取得します。
		/// </summary>
		/// <param name="sheet">シートオブジェクト</param>
		/// <param name="row">行（0始まり）</param>
		/// <param name="col">列（0始まり）</param>
		string getCellString(XlsSheet sheet, int row, int col)
		{
			XlsCell cell = sheet.GetCell(row, col);

			if (cell == null || cell.Value == null)
			{
				return "";
			}

			object val = cell.Value;

			//¶ 2026/11/14 CC 日付セルは DateTime で返る場合があるので、書式を固定した文字列にする
			if (val is DateTime)
			{
				return ((DateTime)val).ToString("yyyy/MM/dd");
			}

			//¶ 2026/11/14 CC 数値セルは double で返るので、整数なら小数点なしの文字列にする
			if (val is double)
			{
				double d = (double)val;

				if (d == Math.Floor(d) && Math.Abs(d) < 1e15)
				{
					return ((long)d).ToString();
				}

				return d.ToString();
			}

			return val.ToString().Trim();
		}

		/// <summary>
		/// 行の値を取得します。見出しがない場合は空文字を返します。
		/// </summary>
		/// <param name="row">dtSrcの行</param>
		/// <param name="name">見出し名</param>
		protected string getValue(DataRow row, string name)
		{
			//¶ 2026/12/01 CC 参照用に読み込んだテーブルの行でも使えるよう、行が属するテーブルの列で判定する
			if (row.Table.Columns.Contains(name) == false)
			{
				return "";
			}

			return row[name].ToString();
		}

		/// <summary>
		/// 見出し行より上にあるセルの値を取得します。範囲外は空文字を返します。
		/// </summary>
		/// <param name="row">行（0始まり）</param>
		/// <param name="col">列（0始まり）</param>
		protected string getTopValue(int row, int col)
		{
			if (row < 0 || row >= topRows.Count || col < 0 || col >= topRows[row].Length)
			{
				return "";
			}

			return topRows[row][col];
		}

		/// <summary>
		/// 見出し行より上にある行数を取得します。
		/// </summary>
		protected int getTopRowCount()
		{
			return topRows.Count;
		}

		//¶ 2026/12/02 CC 子テーブルの行を登録順に並べるための項目名（各テーブル共通のオートナンバー）
		/// <summary>オートナンバーの項目名</summary>
		protected const string F_IdAuto = "ID_Auto";

		/// <summary>
		/// 行を登録順（オートナンバーの昇順）に並べ直します。
		/// オートナンバーが未採番の行（追加したばかりの行）は、元の並びのまま後ろに置きます。
		/// </summary>
		protected List<DataRow> sortByIdAuto(List<DataRow> list)
		{
			List<KeyValuePair<long, DataRow>> work = new List<KeyValuePair<long, DataRow>>();

			for (int i = 0; i < list.Count; i++)
			{
				object val = list[i][F_IdAuto];
				long auto = (val == null || val == DBNull.Value) ? int.MaxValue : Convert.ToInt64(val);

				// 並べ替えの結果が元の並びに左右されないよう、元の位置を下位の桁に入れる
				work.Add(new KeyValuePair<long, DataRow>(auto * 100000L + i, list[i]));
			}

			work.Sort((a, b) => a.Key.CompareTo(b.Key));

			List<DataRow> result = new List<DataRow>();
			foreach (KeyValuePair<long, DataRow> kvp in work)
			{
				result.Add(kvp.Value);
			}

			return result;
		}

		/// <summary>
		/// 値が未入力（DBNull・空文字・空白のみ）かを調べます。
		/// </summary>
		protected bool isEmpty(object value)
		{
			return value == null || value == DBNull.Value || value.ToString().Trim() == "";
		}

		/// <summary>
		/// 値が変わる場合だけ行へセットします。空文字とnullはDBNullとして扱います。
		/// </summary>
		/// <returns>変更あり：true</returns>
		protected bool setValue(DataRow row, string fld, object value)
		{
			if (value == null || (value is string && (string)value == ""))
			{
				value = DBNull.Value;
			}

			object cur = row[fld];

			//¶ 2026/11/14 CC 既存データの空文字とDBNullは同じとみなす（変更なしの行を更新扱いにしない）
			if (cur is string && (string)cur == "")
			{
				cur = DBNull.Value;
			}

			if (cur.Equals(value) == true)
			{
				return false;
			}

			row[fld] = value;

			return true;
		}

		//¶ 2026/12/01 CC 以下、旧データ移行（突合・参照ファイル）用に追加
		/// <summary>
		/// 値が変わる場合だけ行へセットし、登録済みの行であれば変更前後の値をログへ出します。
		/// </summary>
		/// <param name="row">対象の行</param>
		/// <param name="fld">フィールド名</param>
		/// <param name="value">セットする値</param>
		/// <param name="who">ログの先頭に付ける対象（例：会費 12000）</param>
		/// <param name="label">項目の表示名</param>
		/// <returns>変更あり：true</returns>
		protected bool setValueLog(DataRow row, string fld, object value, string who, string label)
		{
			// 追加する行（テーブルに未登録）は、項目ごとのログを出さない
			bool isnew = (row.RowState == DataRowState.Detached);
			object before = row[fld];

			if (setValue(row, fld, value) == false)
			{
				return false;
			}

			if (isnew == false)
			{
				appendDiffLog($"{who}：{label}「{toLogString(before)}」→「{toLogString(value)}」");
			}

			return true;
		}

		/// <summary>
		/// 変更内容をログへ追加します。件数が上限を超えた分は出しません。
		/// </summary>
		protected void appendDiffLog(string msg)
		{
			cntDiffLog++;

			if (cntDiffLog <= DIFF_LOG_MAX)
			{
				Log.Apend(LogTable.eStatus.None, msg);
			}
			else
			if (cntDiffLog == DIFF_LOG_MAX + 1)
			{
				Log.Apend(LogTable.eStatus.Warning, $"変更内容の表示は{DIFF_LOG_MAX}件までです。以降は件数のみ集計します。");
			}
		}

		//¶ 2026/12/31 CC 旧データ移行で、画面では入力できない文字が入った値を知らせる（QA-105）
		/// <summary>
		/// 登録する文字列の列に、改行・タブなどの制御文字が無いことを確かめます。あれば、列ごとにエラーをログへ出します。
		/// 画面の1行の入力欄では、制御文字は入力できません（複数行の備考の欄だけは、改行とタブを入力できます）。
		/// 文字を落として登録すると元のファイルと食い違うため、直してもらいます。
		/// </summary>
		/// <param name="row">dtSrcの行</param>
		/// <param name="who">ログの先頭に付ける、行を表す文字（「3行目（12345）」など）</param>
		/// <param name="cols">見出し名</param>
		/// <returns>エラーなし：true</returns>
		protected bool checkControlChar(DataRow row, string who, params string[] cols)
		{
			bool ok = true;

			foreach (string col in cols)
			{
				string val = getValue(row, col);

				if (Regex.IsMatch(val, @"\p{Cc}") == true)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：{col}「{toShortLogString(val)}」が正しくありません。（改行・タブなどの制御文字は登録できません）");
					ok = false;
				}
			}

			return ok;
		}

		//¶ 2027/01/01 CC 旧データ移行で、長すぎて登録できない値を知らせる（QA-184）
		/// <summary>
		/// 登録する値が、登録先の列に入る長さかを確かめます。超えていれば、エラーをログへ出します。
		/// 超えたまま登録すると、知らせなしに後ろが切れます。
		/// 見出しをつないだ値や、整形した値もあるので、dtSrcの値ではなく、登録する値で調べます。
		/// 値が空の列へ写す値（通称・略称・口座名義）は、写す先も同じ長さの列なので、写す元だけを調べます。
		/// </summary>
		/// <param name="def">登録先のテーブルの定義（t_kaiin.GetTable() など）。DBから読んだテーブルには、列の長さが入っていない</param>
		/// <param name="fld">登録先のフィールド名</param>
		/// <param name="value">登録する値</param>
		/// <param name="who">ログの先頭に付ける、行を表す文字（「3行目（12345）」など）</param>
		/// <param name="label">項目の表示名（見出し名）</param>
		/// <returns>エラーなし：true</returns>
		protected bool checkLength(DataTable def, string fld, string value, string who, string label)
		{
			int max = def.Columns[fld].MaxLength; // 長さの決まりがない列は-1

			if (max <= 0 || value.Length <= max)
			{
				return true;
			}

			// 長い値でログが埋まらないよう、値は出さない
			Log.Apend(LogTable.eStatus.Error, $"{who}：{label}が{value.Length}字で、登録できる{max}字を超えています。");

			return false;
		}

		/// <summary>
		/// 正しくない値を、ログ表示用の文字列にします。長い値は、先頭だけにします。
		/// </summary>
		protected string toShortLogString(string value)
		{
			if (value.Length <= LOG_VALUE_MAX)
			{
				return toLogString(value);
			}

			return toLogString(value.Substring(0, LOG_VALUE_HEAD)) + "…";
		}

		/// <summary>
		/// ログ表示用の文字列にします。
		/// </summary>
		string toLogString(object value)
		{
			if (value == null || value == DBNull.Value)
			{
				return "";
			}

			if (value is decimal)
			{
				return ((decimal)value).ToString("0.##");
			}

			//¶ 2026/12/31 CC ログの1件が複数の行に分かれないよう、改行などの制御文字は、位置の分かる印に替える（QA-105）
			string str = Regex.Replace(value.ToString(), @"\r\n|\r|\n", "[改行]");
			str = str.Replace("\t", "[タブ]");

			return Regex.Replace(str, @"\p{Cc}", "[制御文字]");
		}

		/// <summary>
		/// バッファ上の変更をDBへ反映します。突合のみの場合は反映せずに取り消します。
		/// </summary>
		/// <param name="tbl">変更したテーブル</param>
		/// <param name="tablename">テーブル名（TableProp）</param>
		/// <returns>成功：true</returns>
		protected bool commitOrReject(DataTable tbl, string tablename)
		{
			if (CheckOnly == true)
			{
				tbl.RejectChanges();
				return true;
			}

			if (AppGlobal.DB.UpdateTable(tablename) == false)
			{
				tbl.RejectChanges();
				return false;
			}

			return true;
		}

		/// <summary>
		/// CSV（テキスト）ファイルを読み込み、見出し名を列名にした文字列のテーブルにします。
		/// 1行目を見出しとします。文字コードはBOMで判定し、BOMがなければShift_JISとして読みます。
		/// </summary>
		/// <param name="path">ファイルパス</param>
		/// <param name="required">必須の見出し名</param>
		/// <param name="dt">読み込んだデータ</param>
		protected eResult loadCsv(string path, string[] required, out DataTable dt)
		{
			dt = new DataTable();

			string text;

			try
			{
				byte[] bytes = File.ReadAllBytes(path);
				Encoding enc = Encoding.GetEncoding(932);
				int skip = 0;

				if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
				{
					enc = Encoding.UTF8;
					skip = 3;
				}
				else
				if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
				{
					enc = Encoding.Unicode;
					skip = 2;
				}

				text = enc.GetString(bytes, skip, bytes.Length - skip);
			}
			catch (Exception ex)
			{
				ErrLog.WriteException(ex);
				Log.Apend(LogTable.eStatus.Error, "他で使用中の為ファイルをオープンできません。");
				return eResult.OpenFileFailed;
			}

			List<List<string>> lines = parseCsv(text);

			if (lines.Count == 0)
			{
				Log.Apend(LogTable.eStatus.Error, "指定されたファイルは、取込対象のファイルではありません。（見出し行が見つかりません）");
				return eResult.NothingRequired;
			}

			// 見出し行
			List<string> heads = lines[0];

			foreach (string req in required)
			{
				if (heads.Contains(req) == false)
				{
					Log.Apend(LogTable.eStatus.Error, $"指定されたファイルは、取込対象のファイルではありません。（見出し「{req}」がありません）");
					return eResult.NothingRequired;
				}
			}

			List<int> cols = new List<int>();

			dt.Columns.Add(F_RowNo, typeof(int));

			for (int c = 0; c < heads.Count; c++)
			{
				string name = heads[c];

				if (name == "")
				{
					continue;
				}

				// 同じ見出しが複数ある場合は、Excelの読み込みと同じく「見出し#2」の列名にする
				if (dt.Columns.Contains(name) == true)
				{
					int no = 2;
					while (dt.Columns.Contains($"{name}#{no}") == true)
					{
						no++;
					}
					name = $"{name}#{no}";
				}

				dt.Columns.Add(name, typeof(string));
				cols.Add(c);
			}

			for (int r = 1; r < lines.Count; r++)
			{
				DataRow nrow = dt.NewRow();
				bool empty = true;

				nrow[F_RowNo] = r + 1;

				for (int i = 0; i < cols.Count; i++)
				{
					string val = (cols[i] < lines[r].Count) ? lines[r][cols[i]] : "";

					nrow[i + 1] = val;

					if (val != "")
					{
						empty = false;
					}
				}

				if (empty == false)
				{
					dt.Rows.Add(nrow);
				}
			}

			return eResult.Success;
		}

		// 診療科目読み替え表（CSV）の見出し名
		const string YMK_Type = "種類";
		const string YMK_Old = "旧システムの値";
		const string YMK_Code = "診療科コード";
		const string YMK_TypeCode = "コード";
		const string YMK_TypeName = "名称";

		//¶ 2026/12/02 CC 医療機関と会員の両方の取込で使うため、基底クラスへ移した
		/// <summary>
		/// 診療科目読み替え表（CSV）を読み込みます。
		/// 旧システムの診療科コード・標榜科目の名称を、診療科マスターの科へ読み替えるための表です。
		/// </summary>
		/// <param name="path">読み替え表のパス。空の場合は読み替えなし（警告を出す）</param>
		/// <param name="dicYomiCode">旧システムのコード → 診療科</param>
		/// <param name="dicYomiName">旧システムの名称 → 診療科</param>
		/// <returns>エラーなし：true</returns>
		protected bool loadYomikae(string path, out Dictionary<int, Shinryoka> dicYomiCode, out Dictionary<string, Shinryoka> dicYomiName)
		{
			dicYomiCode = new Dictionary<int, Shinryoka>();
			dicYomiName = new Dictionary<string, Shinryoka>();

			if (path == null)
			{
				path = "";
			}

			if (path == "")
			{
				//¶ 2026/12/02 CC 読み替えなしだと、旧システムの 80（その他）・99（無）が同じコードの別の科で登録される
				Log.Apend(LogTable.eStatus.Warning, "診療科目読み替え表が指定されていません。診療科目は旧システムのコードのまま、標榜科目は名称のまま診療科マスターに当てます。");
				return true;
			}

			DataTable dt;
			if (loadCsv(path, new string[] { YMK_Type, YMK_Old, YMK_Code }, out dt) != eResult.Success)
			{
				Log.Apend(LogTable.eStatus.Error, $"診療科目読み替え表を読み込めません。{path}");
				return false;
			}

			int cnt_error = 0;

			foreach (DataRow src in dt.Rows)
			{
				int rowno = getRowNo(src);
				string type = getValue(src, YMK_Type);
				string old = getValue(src, YMK_Old);
				string code = getValue(src, YMK_Code);
				string who = $"診療科目読み替え表 {rowno}行目";

				int cd;
				Shinryoka sk = null;

				if (int.TryParse(code, out cd) == true)
				{
					sk = AppGlobal.Shinryokas.GetCode(cd);
				}

				if (sk == null)
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：診療科コード「{code}」が診療科マスターに登録されていません。");
					cnt_error++;
					continue;
				}

				if (type == YMK_TypeCode)
				{
					int oldcd;

					if (int.TryParse(old, out oldcd) == false || oldcd <= 0)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：旧システムの値「{old}」が正しくありません。（コードは数字）");
						cnt_error++;
					}
					else
					if (dicYomiCode.ContainsKey(oldcd) == true)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：旧システムのコード「{old}」が重複しています。");
						cnt_error++;
					}
					else
					{
						dicYomiCode.Add(oldcd, sk);
					}
				}
				else
				if (type == YMK_TypeName)
				{
					if (old == "")
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：旧システムの値が空です。");
						cnt_error++;
					}
					else
					if (dicYomiName.ContainsKey(old) == true)
					{
						Log.Apend(LogTable.eStatus.Error, $"{who}：旧システムの名称「{old}」が重複しています。");
						cnt_error++;
					}
					else
					{
						dicYomiName.Add(old, sk);
					}
				}
				else
				{
					Log.Apend(LogTable.eStatus.Error, $"{who}：種類「{type}」が正しくありません。（{YMK_TypeCode}／{YMK_TypeName}）");
					cnt_error++;
				}
			}

			if (cnt_error > 0)
			{
				return false;
			}

			Log.Apend(LogTable.eStatus.None, $"診療科目読み替え表を読み込みました。コード：{dicYomiCode.Count}件／名称：{dicYomiName.Count}件");

			return true;
		}

		/// <summary>
		/// CSVの文字列を行・項目に分けます。「"」で囲んだ項目内のカンマ・改行・「""」に対応します。
		/// 項目の前後の空白は取り除きます。
		/// </summary>
		List<List<string>> parseCsv(string text)
		{
			List<List<string>> lines = new List<List<string>>();
			List<string> line = new List<string>();
			StringBuilder sb = new StringBuilder();
			bool quoted = false;
			bool any = false; // 行に何か文字があったか

			for (int i = 0; i < text.Length; i++)
			{
				char ch = text[i];

				if (quoted == true)
				{
					if (ch == '"')
					{
						if (i + 1 < text.Length && text[i + 1] == '"')
						{
							sb.Append('"');
							i++;
						}
						else
						{
							quoted = false;
						}
					}
					else
					{
						sb.Append(ch);
					}

					continue;
				}

				if (ch == '"')
				{
					quoted = true;
					any = true;
				}
				else
				if (ch == ',')
				{
					line.Add(sb.ToString().Trim());
					sb.Length = 0;
					any = true;
				}
				else
				if (ch == '\r')
				{
					// 改行は LF で処理するので、CR は読み飛ばす
				}
				else
				if (ch == '\n')
				{
					if (any == true || sb.Length > 0)
					{
						line.Add(sb.ToString().Trim());
						lines.Add(line);
					}

					line = new List<string>();
					sb.Length = 0;
					any = false;
				}
				else
				{
					sb.Append(ch);
				}
			}

			if (any == true || sb.Length > 0)
			{
				line.Add(sb.ToString().Trim());
				lines.Add(line);
			}

			return lines;
		}

		/// <summary>
		/// 日付の文字列を読み取ります。年月だけの場合は1日とします。
		/// 対応する形式：和暦（平成16年 6月 1日／平成 2年 3月）、西暦（1963年 7月 9日）、yyyy/MM/dd、Excelの日付値（シリアル値）。
		/// </summary>
		/// <param name="src">Excelの値</param>
		/// <param name="date">読み取った日付。空欄と0は未入力としてnull</param>
		/// <returns>読み取れない場合：false</returns>
		protected bool tryParseDate(string src, out DateTime? date)
		{
			date = null;

			src = src.Trim();
			if (src == "" || src == "0")
			{
				return true;
			}

			try
			{
				int year = 0;
				int month = 0;
				int day = 1;

				Match m = Regex.Match(src, @"^(明治|大正|昭和|平成|令和)\s*(\d+|元)年\s*(\d+)月(?:\s*(\d+)日)?$");
				if (m.Success == true)
				{
					switch (m.Groups[1].Value)
					{
						case "明治": year = 1867; break;
						case "大正": year = 1911; break;
						case "昭和": year = 1925; break;
						case "平成": year = 1988; break;
						case "令和": year = 2018; break;
					}

					year += (m.Groups[2].Value == "元") ? 1 : int.Parse(m.Groups[2].Value);
					month = int.Parse(m.Groups[3].Value);
					if (m.Groups[4].Success == true)
					{
						day = int.Parse(m.Groups[4].Value);
					}

					date = new DateTime(year, month, day);
					return true;
				}

				m = Regex.Match(src, @"^(\d{4})年\s*(\d+)月(?:\s*(\d+)日)?$");
				if (m.Success == false)
				{
					m = Regex.Match(src, @"^(\d{4})/(\d{1,2})(?:/(\d{1,2}))?$");
				}
				if (m.Success == true)
				{
					year = int.Parse(m.Groups[1].Value);
					month = int.Parse(m.Groups[2].Value);
					if (m.Groups[3].Success == true)
					{
						day = int.Parse(m.Groups[3].Value);
					}

					date = new DateTime(year, month, day);
					return true;
				}

				//¶ 2026/11/14 CC 表示形式が日付になっていないセルは、日付値（1900年からの日数）のまま入っている
				double serial;
				if (double.TryParse(src, out serial) == true && serial > 1000 && serial < 100000)
				{
					date = DateTime.FromOADate(serial).Date;
					return true;
				}
			}
			catch (ArgumentException)
			{
				//¶ 2026/11/14 CC 13月や32日など、存在しない日付
			}
			catch (FormatException)
			{
			}

			return false;
		}

		/// <summary>4桁の市外局番（0466-XX-XXXX の形で区切る）</summary>
		static readonly string[] TEL_Area4 =
		{
			"0422", "0428", "0436", "0438", "0439", "0460", "0463", "0465", "0466", "0467",
			"0470", "0475", "0476", "0478", "0479", "0480", "0493", "0494", "0495",
		};
		/// <summary>2桁の市外局番（03-XXXX-XXXX の形で区切る）</summary>
		static readonly string[] TEL_Area2 = { "03", "06" };
		/// <summary>3桁の市外局番（045-XXX-XXXX の形で区切る）</summary>
		static readonly string[] TEL_Area3 =
		{
			"011", "022", "042", "043", "044", "045", "046", "047", "048", "049", "052", "075", "078", "092",
		};
		/// <summary>携帯・IP電話（090-XXXX-XXXX の形で区切る）</summary>
		static readonly string[] TEL_Mobile = { "050", "070", "080", "090" };

		/// <summary>
		/// 電話番号をハイフン付きに整形します。
		/// Excelでは数値セルのため先頭の0が落ち、ハイフンもない（例：466267225）。
		/// </summary>
		/// <param name="src">Excelの値</param>
		/// <param name="warn">区切り位置を判定できなかった場合にtrue</param>
		protected string formatTel(string src, out bool warn)
		{
			warn = false;

			if (src == "")
			{
				return "";
			}

			// 数字以外を含む場合（既にハイフン付きなど）は、そのまま登録する
			foreach (char c in src)
			{
				if (c < '0' || c > '9')
				{
					return src;
				}
			}

			//¶ 2026/11/14 CC 9999999999 は番号なしを表すダミー値なので空にする
			if (src.Trim('9') == "")
			{
				return "";
			}

			string tel = src;
			if (tel.StartsWith("0") == false)
			{
				tel = "0" + tel;
			}

			if (tel.Length == 11)
			{
				foreach (string code in TEL_Mobile)
				{
					if (tel.StartsWith(code) == true)
					{
						return $"{tel.Substring(0, 3)}-{tel.Substring(3, 4)}-{tel.Substring(7)}";
					}
				}
			}

			if (tel.Length == 10)
			{
				//¶ 2026/11/14 CC 桁数の多い市外局番から先に判定する（0466 を 046 より先に）
				foreach (string code in TEL_Area4)
				{
					if (tel.StartsWith(code) == true)
					{
						return $"{tel.Substring(0, 4)}-{tel.Substring(4, 2)}-{tel.Substring(6)}";
					}
				}
				foreach (string code in TEL_Area2)
				{
					if (tel.StartsWith(code) == true)
					{
						return $"{tel.Substring(0, 2)}-{tel.Substring(2, 4)}-{tel.Substring(6)}";
					}
				}
				foreach (string code in TEL_Area3)
				{
					if (tel.StartsWith(code) == true)
					{
						return $"{tel.Substring(0, 3)}-{tel.Substring(3, 3)}-{tel.Substring(6)}";
					}
				}
			}

			warn = true;

			return tel;
		}

		/// <summary>
		/// 携帯電話の番号（070／080／090）かを調べます。
		/// </summary>
		/// <param name="tel">整形済みの電話番号</param>
		protected bool isMobileTel(string tel)
		{
			return tel.StartsWith("070") == true || tel.StartsWith("080") == true || tel.StartsWith("090") == true;
		}

		/// <summary>
		/// 郵便番号を 999-9999 の形に整形します。数値セルで先頭の0が落ちている場合は補います。
		/// </summary>
		protected string formatPost(string src)
		{
			if (src == "" || src.Length > 7)
			{
				return src;
			}

			foreach (char c in src)
			{
				if (c < '0' || c > '9')
				{
					return src;
				}
			}

			string post = src.PadLeft(7, '0');

			return $"{post.Substring(0, 3)}-{post.Substring(3)}";
		}

		/// <summary>
		/// Excelの行番号を取得します。
		/// </summary>
		/// <param name="row">dtSrcの行</param>
		protected int getRowNo(DataRow row)
		{
			return (int)row[F_RowNo];
		}
	}
}
