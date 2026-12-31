using ComponentExcel;
using ComponentDebug;
using ComponentIO;
using System;
using System.IO;
using System.Windows.Forms;

namespace App
{
	/// <summary>
	/// [作成者 CC]
	/// Excel出力の基底クラス
	/// テンプレートの読込・保存先の選択・保存を受け持つ。
	/// 帳票ごとの抽出と書き込みは派生クラスで実装する。
	/// C1Excel の代わりに comset の ComponentExcel(XlsBook など)を使う版。C1Excel を使う版は bk\AppExcel.cs。
	/// </summary>
	public abstract class AppExcel2
	{
		/// <summary>
		/// 出力結果
		/// </summary>
		public enum eResult
		{
			/// <summary>成功</summary>
			Success,
			/// <summary>保存先の選択でキャンセル</summary>
			Cancel,
			/// <summary>テンプレートファイルなし</summary>
			NotExistTemplate,
			/// <summary>対象データなし</summary>
			NotFoundData,
			/// <summary>ファイルの保存に失敗</summary>
			CannotFileSave,
			/// <summary>その他のエラー</summary>
			Error,
		}

		/// <summary>保存用拡張子</summary>
		const string XLS_EXT = "Excelファイル|*.xlsx";

		/// <summary>
		/// Excelブック
		/// </summary>
		protected XlsBook book;

		/// <summary>
		/// 保存先のファイルパス。保存に失敗したとき（CannotFileSave）も、選んだ保存先が入る
		/// </summary>
		public string FilePath { get; private set; }

		/// <summary>
		/// 出力したファイルを、拡張子に関連付けられたアプリ（Excel）で開きます。
		/// </summary>
		/// <param name="path">ファイルパス</param>
		/// <returns>開けなかった場合はfalse</returns>
		public static bool OpenFile(string path)
		{
			try
			{
				if (Cast.String(path) == "" || File.Exists(path) == false)
				{
					return false;
				}

				System.Diagnostics.Process.Start(path);

				return true;
			}
			catch (Exception ex)
			{
				//¶ 2026/12/25 CC Excelが入っていない、拡張子に関連付けがない場合など。出力は済んでいるので、呼び出し側で完了メッセージを出す
				ErrLog.WriteException(ex);
				return false;
			}
		}

		/// <summary>
		/// テンプレートファイル名（Excelフォルダ内のファイル名）
		/// </summary>
		protected abstract string TemplateFile { get; }

		/// <summary>
		/// 保存ダイアログに初期表示するファイル名
		/// </summary>
		protected abstract string DefaultFileName { get; }

		/// <summary>
		/// 前回保存したファイルパス。
		/// 帳票ごとのユーザー設定に結び付ける場合に、派生クラスで上書きします。
		/// 上書きしない場合は保持しません。
		/// </summary>
		protected virtual string SavePath
		{
			get { return ""; }
			set { }
		}

		/// <summary>
		/// データを抽出し、読み込み済みのブックへ書き込みます。
		/// </summary>
		/// <returns>Success以外を返すと保存せずに終了します。</returns>
		protected abstract eResult writeBook();

		/// <summary>
		/// Excelファイルを出力します。
		/// </summary>
		public eResult Execute()
		{
			string template = $"{AppConst.ExcelFolder}{TemplateFile}";

			if (File.Exists(template) == false)
			{
				return eResult.NotExistTemplate;
			}

			try
			{
				book = new XlsBook();
				book.Load(template);

				eResult ret = writeBook();
				if (ret != eResult.Success)
				{
					return ret;
				}

				//¶ 2026/11/14 CC 対象データがあると分かってから保存先を尋ねる
				string path = ShowSaveFilePath(SavePath, DefaultFileName);
				if (path == null)
				{
					return eResult.Cancel;
				}

				FilePath = path;

				try
				{
					//¶ 2026/12/16 CC .xls では保存できないので、.xlsx で保存する
					book.Save(path, XlsFileFormat.OpenXml);
				}
				catch (IOException ex)
				{
					//¶ 2026/11/14 CC 保存先のファイルがExcelで開かれている場合など
					ErrLog.WriteException(ex);
					return eResult.CannotFileSave;
				}
				catch (UnauthorizedAccessException ex)
				{
					ErrLog.WriteException(ex);
					return eResult.CannotFileSave;
				}

				//¶ 2026/11/14 CC 次回の初期フォルダ用に保存先を保持する
				SavePath = path;
				Properties.Settings.Default.Save();

				return eResult.Success;
			}
			catch (Exception ex)
			{
				ErrLog.WriteException(ex);
				return eResult.Error;
			}
			finally
			{
				if (book != null)
				{
					book.Dispose();
					book = null;
				}
			}
		}

		/// <summary>
		/// 保存先を尋ねて、保存先のファイルパスを取得します。拡張子は .xlsx にそろえます。
		/// このクラスを継承しない Excel 出力（<see cref="AppExcelFurikomiIrai"/>）も使います。
		/// </summary>
		/// <param name="lastPath">前回の保存先。はじめに表示するフォルダに使う。無ければ空</param>
		/// <param name="defaultFileName">はじめに表示するファイル名</param>
		/// <returns>キャンセル時はnull</returns>
		public static string ShowSaveFilePath(string lastPath, string defaultFileName)
		{
			// はじめに表示されるフォルダ
			string inipath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

			//¶ 2026/11/14 CC ファイル名は条件で毎回変わるため、前回の保存先からはフォルダだけを使う
			string savepath = Cast.String(lastPath).Trim();
			if (savepath != "")
			{
				try
				{
					string dir = Path.GetDirectoryName(savepath);
					if (Cast.String(dir) != "" && Directory.Exists(dir) == true)
					{
						inipath = dir;
					}
				}
				catch (ArgumentException)
				{
					//¶ 2026/11/14 CC 保持していたパスが不正な場合はデスクトップを使う
				}
			}

			using (SaveFileDialog fd = new SaveFileDialog())
			{
				fd.InitialDirectory = inipath;
				fd.FileName = defaultFileName;
				fd.Filter = XLS_EXT;
				fd.FilterIndex = 0;
				fd.Title = "保存先を指定してください。";
				fd.RestoreDirectory = true;

				//¶ 2026/12/16 CC 保存できるのは .xlsx だけなので、ほかの拡張子（.xls など）を打たれたときは .xlsx に直す。
				//¶ 直した先に同じ名前のファイルがあるときは、上書きの確認を出すため、直した名前でもう一度尋ねる
				while (fd.ShowDialog() == DialogResult.OK)
				{
					string path = toXlsxPath(fd.FileName);
					if (path == fd.FileName || File.Exists(path) == false)
					{
						return path;
					}

					fd.InitialDirectory = Path.GetDirectoryName(path);
					fd.FileName = Path.GetFileName(path);
				}
			}

			return null;
		}

		/// <summary>
		/// 保存先のパスの拡張子を .xlsx にそろえます。
		/// </summary>
		/// <remarks>
		/// .xlsx ならそのまま返し、.xls なら .xlsx に置き換えます。
		/// それ以外は、末尾に .xlsx を足します（ファイル名の途中の「.」から後ろを、拡張子と取り違えて削らないため）。
		/// </remarks>
		/// <param name="path">保存の画面で指定されたパス</param>
		/// <returns>拡張子が .xlsx のパス</returns>
		static string toXlsxPath(string path)
		{
			const string XlsxExt = ".xlsx";
			const string XlsExt = ".xls";

			string ext = Path.GetExtension(path);
			if (string.Equals(ext, XlsxExt, StringComparison.OrdinalIgnoreCase) == true)
			{
				return path;
			}

			if (string.Equals(ext, XlsExt, StringComparison.OrdinalIgnoreCase) == true)
			{
				return Path.ChangeExtension(path, XlsxExt);
			}

			return path + XlsxExt;
		}

		/// <summary>
		/// セルへの値セット
		/// </summary>
		/// <param name="sheet">シートオブジェクト</param>
		/// <param name="row">行（0始まり）</param>
		/// <param name="col">列（0始まり）</param>
		/// <param name="value">値</param>
		protected void setCellValue(XlsSheet sheet, int row, int col, object value)
		{
			XlsCell cell = sheet[row, col];
			cell.Value = value;
		}

		/// <summary>
		/// セルへの数式セット
		/// </summary>
		/// <param name="sheet">シートオブジェクト</param>
		/// <param name="row">行（0始まり）</param>
		/// <param name="col">列（0始まり）</param>
		/// <param name="formula">数式（先頭の=は不要）</param>
		protected void setCellFormula(XlsSheet sheet, int row, int col, string formula)
		{
			XlsCell cell = sheet[row, col];
			cell.Formula = formula;
		}

		/// <summary>
		/// 指定行を書式ごと複製して、直下に挿入します。以降の行は下へずれます。
		/// </summary>
		/// <param name="sheet">シートオブジェクト</param>
		/// <param name="row">複製元の行（0始まり）</param>
		/// <param name="count">挿入する行数</param>
		protected void insertCopyRows(XlsSheet sheet, int row, int count)
		{
			//¶ 2026/12/16 CC 下の行は一度にずらす。印刷範囲・数式・下にある図も、ずらした先を指すように直る
			sheet.InsertCopyRows(row, count);
		}

		/// <summary>
		/// セル番地（A1形式）を取得します。列はA～Zまで対応。
		/// </summary>
		/// <param name="row">行（0始まり）</param>
		/// <param name="col">列（0始まり）</param>
		protected string getCellName(int row, int col)
		{
			return $"{(char)('A' + col)}{row + 1}";
		}

		/// <summary>
		/// セル範囲（A1:B2形式）を取得します。開始と終了が同じセルのときは、セル1つ（A1形式）を返します。
		/// </summary>
		/// <remarks>
		/// 1セルの範囲（C6:C6）を C1Excel で書くと、Excel では「=SUM(@C6:C6)」と表示されるため。
		/// </remarks>
		/// <param name="row1">開始の行（0始まり）</param>
		/// <param name="col1">開始の列（0始まり）</param>
		/// <param name="row2">終了の行（0始まり）</param>
		/// <param name="col2">終了の列（0始まり）</param>
		protected string getRangeName(int row1, int col1, int row2, int col2)
		{
			if (row1 == row2 && col1 == col2)
			{
				return getCellName(row1, col1);
			}
			return $"{getCellName(row1, col1)}:{getCellName(row2, col2)}";
		}
	}
}
