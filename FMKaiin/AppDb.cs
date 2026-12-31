using ComponentDB;
using ComponentDebug;
using ComponentFile;
using ComponentIO;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace App
{
	/// <summary>
	/// [作成者 kj]
	/// データベース管理クラス
	/// </summary>
	public class AppDb
	{
		/// <summary>
		/// データ復元の結果
		/// </summary>
		public enum eRestoreResult
		{
			/// <summary>復元した</summary>
			Success,
			/// <summary>復元に失敗した</summary>
			Failed,
			/// <summary>会員管理システムのデータではないので、復元しなかった</summary>
			NotKaiinData,
			/// <summary>システムより新しいバージョンのデータなので、復元しなかった</summary>
			UpperVersion,
		}

		/// <summary>db</summary>
		DB db;

		/// <summary>アダプタのリスト</summary>
		Dictionary<string, DBAdapter> dicAdp;
		/// <summary>テーブルリスト</summary>
		Dictionary<string, DataTable> dicTbl;

		/// <summary>郵便番号DB</summary>
		public DBZipCode DBZipCode { get; private set; }

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public AppDb()
		{
			dicTbl	= new Dictionary<string, DataTable>();
			dicAdp	= new Dictionary<string, DBAdapter>();

			DBZipCode = new DBZipCode(AppConst.ZipDBPath);
		}

		/// <summary>
		/// DBの最適化処理
		/// </summary>
		void compactDB()
		{
			if (DirectoryIO.Exists(AppConst.WorkDBFolder) == false)
			{
				DirectoryIO.Make(AppConst.WorkDBFolder);
			}

			// ファイルを作業エリアにコピー
			FileIO.Copy(AppConst.DBPath, AppConst.DBWorkPath);

			//■ ファイルの最適化。
			JRO.JetEngine jro = new JRO.JetEngine();
				
			string dbcon =	@"Provider=Microsoft.Jet.OLEDB.4.0;" +
							@"Data Source=" + AppConst.DBWorkPath + ";" + 
							@"Jet OLEDB:Database Password=""" + AppConst.AppDBPassword + @""";";
			string workcon =
							@"Provider=Microsoft.Jet.OLEDB.4.0;" +
							@"Data Source=" + AppConst.DBWorkPath2 + ";" + 
							@"Jet OLEDB:Database Password=""" + AppConst.AppDBPassword + @""";";
				
			// DB を最適化。
			try
			{
				jro.CompactDatabase(dbcon, workcon);

				// 最適化したファイルをData.dbとして扱う
				FileIO.Copy(AppConst.DBWorkPath2, AppConst.DBPath);
			}
			catch (Exception ex)
			{
				ErrLog.WriteException(ex);
			}
			
			// 作業エリアの削除
			DirectoryIO.Delete(AppConst.WorkDBFolder);
		}

		/// <summary>
		/// 初期化処理
		/// </summary>
		public bool Init()
		{
			bool ret = true;

			dicTbl.Clear();
			dicAdp.Clear();

			// DBの最適化
			compactDB();

			AppDbUpdateHistory.eVersion ver = AppDbUpdateManager.CheckUpperVersion(AppConst.DBPath);

			if (ver == AppDbUpdateHistory.eVersion.Lower)
			{
				FormBg_Progress form = new FormBg_Progress();
				form.StartPosition = FormStartPosition.CenterScreen;
				form.LabelText = "データベースを更新しています...";
				form.Args = new object[] { AppConst.DBFile, AppConst.SystemFolder + AppConst.DBSrcFile };
				form.DoWorkEventEx += new DoWorkEventHandlerEx(AppDbUpdate.UpdateDataDB);
				//form.NoBgWorker	= true;
				form.ShowDialog();

				if (AppDbUpdateManager.Result == false)
				{
					AppMsgBox.Show(AppMsgBoxIndex.FailedDataVersionUp);
					return false;
				}
			}
			else
			if (ver == AppDbUpdateHistory.eVersion.Upper)
			{
				string v = AppDbUpdateManager.GetVersion(AppConst.DBFile);

				// 上位バージョンは起動できない
				AppMsgBox.Show(AppMsgBoxIndex.CannotOpenUpperVersion, v);
				return false;
			}

			//DBへの接続
			db = new DB(AppConst.DBPath, AppConst.AppDBPassword);

			if (db.Error == DBError.None)
			{
				// オープン前の状態を自動バックアップ
				Backup();

				//¶ 2026/12/04 CC 全テーブルの読み込みは、ここでは行わない（LoadTables に分けた）。
				//¶ 2026/12/04 CC 読み込みに約 3 秒かかるので、ログインに成功した後で、進行状況を表示しながら行う
			}
			else
			{
				ErrLog.WriteLine("DBへの接続に失敗しました。");
				//¶ 2026/12/07 CC 接続できない（読み取り専用、ほかのプロセスが開いている、壊れている）ときは、メッセージを出す。以前はログに書くだけで、画面には何も出なかった
				AppMsgBox.Show(AppMsgBoxIndex.IllegalAccessDatabase);
				ret = false;
			}

			//DBView dv = new DBView(dicTbl[TableProp.sys_lastupdate]);

			//if (dv.Count > 0)
			//{
			//	sys_lastupdate xrow = new sys_lastupdate(dv[0]);
			//	lastupdate = xrow.SystemLastUpdate;
			//}

			return ret;
		}

		/// <summary>
		/// 全テーブルを読み込みます。Init で接続した後に呼びます。
		/// </summary>
		/// <remarks>
		/// 以前は Init の中で行っていた。ログインの前に読み込み済みのテーブル（担当者）があっても、読み込み直す。
		/// </remarks>
		/// <param name="progress">1 テーブル読み込むたびに呼ぶ処理。引数は、読み込みが終わったテーブルの数と、テーブルの総数。知らせなくてよいときは null</param>
		public void LoadTables(Action<int, int> progress = null)
		{
			//¶ 2026/12/04 CC Init から分けた（中身は、Init にあったものと同じ）
			List<string> names = db.GetTableNameList();
			int done = 0;

			foreach(string name in names)
			{
				if (dicAdp.ContainsKey(name) == false)
				{
					DBAdapter adp = db.AddAdapter(name);
					dicAdp.Add(name, adp);
				}

				if (dicTbl.ContainsKey(name) == false)
				{
					DataTable tbl = new DataTable();
					dicTbl.Add(name, tbl);
				}

				dicAdp[name].Fill(dicTbl[name]);

				//¶ 2026/12/04 CC 進み具合を知らせる（進行状況の画面のバーを進めるため）
				done++;
				if (progress != null)
				{
					progress(done, names.Count);
				}
			}
		}

		/// <summary>
		/// SQLの実行処理
		/// </summary>
		/// <param name="sql">SQL</param>
		/// <param name="param">パラメータ</param>
		/// <returns></returns>
		public int ExecuteQuery(string sql, params object[] param)
		{
			return db.ExecuteQuery(sql, param);
		}

		/// <summary>
		/// バッファ上のテーブルを取得します。
		/// </summary>
		/// <param name="name"></param>
		/// <returns></returns>
		public DataTable GetFillTable(string name)
		{
			DataTable dt = null;

			if (dicTbl.ContainsKey(name) == true)
			{
				dt = dicTbl[name];

				// 前回取得された時にUpdateが走ってない状態なら変更を取り消す。
				if (dt.GetChanges() != null)
				{
					dt.RejectChanges();
				}
			}

			return dt;
		}

		/// <summary>
		/// DBからテーブル情報を再取得します。
		/// </summary>
		/// <param name="name"></param>
		/// <param name="wheresql"></param>
		/// <returns></returns>
		public DataTable GetReFillTable(string name, string wheresql = "")
		{
			DataTable dt = null;

			if (dicTbl.ContainsKey(name) == true &&
				dicAdp.ContainsKey(name) == true)
			{
				dicAdp[name].AddSelectCommand(wheresql);
				dicAdp[name].Fill(dicTbl[name]);
				dt = dicTbl[name];
			}
			else
			{
				DBAdapter adp = db.AddAdapter(name);
				dicAdp.Add(name, adp);
				DataTable tbl = new DataTable();
				dicTbl.Add(name, tbl);
				dicAdp[name].AddSelectCommand(wheresql);
				dicAdp[name].Fill(dicTbl[name]);
				dt =  dicTbl[name];
			}

			return dt;
		}

		/// <summary>
		/// テーブルの更新処理。全部の行を、1 つのトランザクションにまとめて保存します。
		/// 行数が多いときに UpdateTable より速く（実測で約半分の時間）、途中で失敗したら、全部を取り消します。
		/// </summary>
		/// <param name="name">テーブル名</param>
		/// <param name="progress">1 行保存するたびに呼ぶ処理。引数は、保存が終わった行数と、保存する行の総数。知らせなくてよいときは null</param>
		/// <returns>保存できたら true。失敗したら false（データベースは保存の前の状態に戻り、メモリー上のテーブルは読み込み直す）</returns>
		public bool UpdateTableInTransaction(string name, Action<int, int> progress = null)
		{
			//¶ 2026/12/04 CC 追加（引落データの作成で使う）
			if (dicTbl.ContainsKey(name) == false)
			{
				return false;
			}

			DBAdapter adp = dicAdp[name];

			if (db.BeginTransaction() == false)
			{
				ErrLog.WriteLine(name + "の保存で、トランザクションを開始できませんでした。");
				return false;
			}

			bool ret = false;

			if (progress != null)
			{
				adp.UpdateProgress += progress;
			}

			try
			{
				if (adp.Update(dicTbl[name]) >= 0)
				{
					ret = true;
				}
			}
			finally
			{
				if (progress != null)
				{
					adp.UpdateProgress -= progress;
				}

				if (ret == true)
				{
					ret = db.CommitTransaction();
				}
				else
				{
					db.RollbackTransaction();
				}
			}

			if (ret == false)
			{
				//¶ 2026/12/04 CC 取り消したので、メモリー上のテーブルを、データベースの内容に合わせ直す
				dicTbl[name].RejectChanges();
				adp.Fill(dicTbl[name]);
			}

			return ret;
		}

		/// <summary>
		/// テーブルの更新処理
		/// </summary>
		/// <param name="name">テーブル名</param>
		/// <returns></returns>
		public bool UpdateTable(string name)
		{
			bool ret = false;

			if (dicTbl.ContainsKey(name) == true)
			{
				if (dicAdp[name].Update(dicTbl[name]) >= 0)
				{
					ret = true;
				}
			}

			return ret;
		}

		/// <summary>
		/// 最終処理
		/// </summary>
		public void Finish()
		{
			if (db != null)
			{
				foreach(string name in dicAdp.Keys)
				{
					db.DelAdapter(dicAdp[name]);
					dicTbl[name].Dispose();
					dicTbl[name] = null;
				}

				db.Close();
				db = null;
			}
		}

		/// <summary>
		/// オープンファイル用ダイアログを表示します。
		/// </summary>
		/// <param name="defdir"></param>
		/// <returns></returns>
		public static string ShowOpenFilePath(string defdir)
		{
			string filepath = null;

			OpenFileDialog	fd		= new OpenFileDialog();

			// はじめに表示されるフォルダ
			string	inipath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
			
			if (defdir != null)
			{
				if (DirectoryIO.Exists(defdir) == true)
				{
					inipath = defdir;
				}
			}
			
			fd.InitialDirectory = inipath;
			fd.FileName			= "";
			// [ファイルの種類]に表示される選択肢を指定する
			fd.Filter = string.Format("{0}ファイル|*.{0}", AppConst.BackUpFileExt);
			fd.FilterIndex = 0;
			fd.Title = "復元するファイルを指定してください。";
			fd.RestoreDirectory = true;
			
			// ダイアログを表示
			if (fd.ShowDialog() == DialogResult.OK)
			{
				filepath = fd.FileName;
			}

			return filepath;
		}

		/// <summary>
		/// ファイルパスを取得します。
		/// </summary>
		/// <param name="title">ファイル名に表示する名前</param>
		public static string ShowSaveFilePath(string title)
		{
			string filepath = null;

			SaveFileDialog	fd		= new SaveFileDialog();

			// はじめに表示されるフォルダ
			string	inipath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
			
			if (title != null)
			{
				string path = Path.GetDirectoryName(title);

				if (path.Length > 0)
				{
					inipath = path;
				}
			}
			
			fd.InitialDirectory = inipath;
			fd.FileName			= Path.GetFileName(title);
			// [ファイルの種類]に表示される選択肢を指定する
			fd.Filter = string.Format("{0}ファイル|*.{0}", AppConst.BackUpFileExt);
			fd.FilterIndex = 0;
			fd.Title = "保存先を指定してください。";
			fd.RestoreDirectory = true;
			
			//¶ 2026/12/31 CC データ復旧で選べるのは .dbz だけなので、ほかの拡張子（.zip など）を打たれたときは .dbz に直す（QA-047）。
			//¶ 直した先に同じ名前のファイルがあるときは、上書きの確認を出すため、直した名前でもう一度尋ねる（AppExcel2.showSaveFilePath と同じ）
			while (fd.ShowDialog() == DialogResult.OK)
			{
				string path = toBackupFilePath(fd.FileName);
				if (path == fd.FileName || File.Exists(path) == false)
				{
					filepath = path;
					break;
				}

				fd.InitialDirectory = Path.GetDirectoryName(path);
				fd.FileName = Path.GetFileName(path);
			}

			return filepath;
		}

		/// <summary>
		/// 保存先のパスの拡張子を、バックアップファイルの拡張子（.dbz）にそろえます。
		/// </summary>
		/// <remarks>
		/// .dbz ならそのまま返し、.zip なら .dbz に置き換えます。
		/// それ以外は、末尾に .dbz を足します（ファイル名の途中の「.」から後ろを、拡張子と取り違えて削らないため）。
		/// </remarks>
		/// <param name="path">保存の画面で指定されたパス</param>
		/// <returns>拡張子が .dbz のパス</returns>
		static string toBackupFilePath(string path)
		{
			const string BackupExt = "." + AppConst.BackUpFileExt;
			const string ZipExt = ".zip";

			string ext = Path.GetExtension(path);
			if (string.Equals(ext, BackupExt, StringComparison.OrdinalIgnoreCase) == true)
			{
				return path;
			}

			if (string.Equals(ext, ZipExt, StringComparison.OrdinalIgnoreCase) == true)
			{
				return Path.ChangeExtension(path, BackupExt);
			}

			return path + BackupExt;
		}

		/// <summary>
		/// 圧縮されたDBファイルを復元します。
		/// </summary>
		/// <param name="path"></param>
		/// <param name="dbversion">結果が UpperVersion のとき、復元しようとしたデータの DB バージョン。それ以外は空文字。</param>
		/// <returns></returns>
		public eRestoreResult RestoreFromZip(string path, out string dbversion)
		{
			eRestoreResult ret = eRestoreResult.Failed;

			dbversion = "";

			//¶ 2026/12/31 CC 前の復旧が途中で止まったときの Data.db が残っていると、それで復元してしまうので、先に空にする。空にできなければ復元しない（QA-046）
			if (deleteTempRestoreFolder() == false)
			{
				ErrLog.WriteLine("復元用のテンポラリフォルダを空にできないため、復元できません。");
				return eRestoreResult.Failed;
			}

			try
			{
				DirectoryIO.Make(AppConst.TempRestoreFolder);

				if(DirectoryIO.Exists(AppConst.TempRestoreFolder) == true)
				{
					if (SharpZip.Uncompress(path, AppConst.TempRestoreFolder) == true)
					{
						string tmpfile = string.Format(@"{0}\{1}", AppConst.TempRestoreFolder, AppConst.DBFile);

						if (FileIO.Exists(tmpfile) == true)
						{
							//¶ 2026/12/07 CC 給与管理も同じ拡張子（dbz）・同じ Data.db なので、戻す前に中身を確かめる
							ret = checkRestoreFile(tmpfile, out dbversion);

							if (ret == eRestoreResult.Success)
							{
								// 念の為、現在のデータを自動保存しておく。
								AppGlobal.DB.Backup();

								//¶ 2026/12/31 CC 書き換えられなかったとき（読み取り専用、ほかのプログラムが開いているなど）は、失敗として扱う（QA-045）
								if (FileIO.Copy(tmpfile, AppConst.DBPath) == false)
								{
									ret = eRestoreResult.Failed;
								}
							}
						}
						else
						{
							ErrLog.WriteLine("復元するData.dbが見つかりません。");
							// 解凍先にdbファイルがない。
						}
					}
				}

			}
			catch(Exception ex)
			{
				ErrLog.WriteException(ex);
				ret = eRestoreResult.Failed;
			}
			finally
			{
				//¶ 2026/12/31 CC 例外が出たときも消す（消せなくても、復元の結果は変えない）（QA-046）
				deleteTempRestoreFolder();
			}

			return ret;
		}

		/// <summary>
		/// リストア用テンポラリフォルダを、中身ごと消します。フォルダが無いときは何もしません。
		/// </summary>
		/// <returns>true..消した（または、無かった）、false..消せなかった（ほかのプログラムが使っているなど）</returns>
		bool deleteTempRestoreFolder()
		{
			//¶ 2026/12/31 CC 解凍では、読み取り専用の属性も元に戻る。付いたままだとフォルダを消せず、次の復旧からずっと失敗するので、先に外す（QA-046）
			if (DirectoryIO.Exists(AppConst.TempRestoreFolder) == true)
			{
				string[] files = DirectoryIO.GetFiles(AppConst.TempRestoreFolder);

				if (files != null)
				{
					foreach (string file in files)
					{
						FileIO.ResetFileAttributes(file, FileAttributes.ReadOnly);
					}
				}
			}

			return DirectoryIO.Delete(AppConst.TempRestoreFolder);
		}

		/// <summary>
		/// 復元しようとしている DB ファイルが、このシステムで扱えるデータかどうかを調べます。
		/// </summary>
		/// <param name="dbfile">解凍した DB ファイル</param>
		/// <param name="dbversion">結果が UpperVersion のとき、その DB バージョン。それ以外は空文字。</param>
		eRestoreResult checkRestoreFile(string dbfile, out string dbversion)
		{
			dbversion = "";

			List<string> tbls;

			DB chkdb = new DB(dbfile, AppConst.AppDBPassword);

			try
			{
				tbls = chkdb.GetTableNameList();
			}
			finally
			{
				chkdb.Close();
				chkdb.Dispose();
			}

			//¶ 2026/12/07 CC 開けなかったときもテーブルは 0 件になる。別システムのデータとは区別して、失敗として扱う
			if (tbls.Count == 0)
			{
				ErrLog.WriteLine("復元するData.dbを開けません。");
				return eRestoreResult.Failed;
			}

			//¶ 2026/12/07 CC 会員と医療機関のテーブルは会員管理にしかない（DB パスワードと t_basic は給与管理と共通なので判定に使えない）
			if (tbls.Contains(TableProp.t_kaiin) == false || tbls.Contains(TableProp.t_iryokikan) == false)
			{
				ErrLog.WriteLine("復元するData.dbは会員管理システムのデータではありません。");
				return eRestoreResult.NotKaiinData;
			}

			//¶ 2026/12/07 CC アプリより新しいバージョンのデータを戻すと、再起動後に起動できなくなる（Init で止まる）ので、ここで止める
			if (AppDbUpdateManager.CheckUpperVersion(dbfile) == AppDbUpdateHistory.eVersion.Upper)
			{
				dbversion = AppDbUpdateManager.GetVersion(dbfile);
				ErrLog.WriteLine("復元するData.dbのバージョンがシステムより新しいため、復元できません。");
				return eRestoreResult.UpperVersion;
			}

			return eRestoreResult.Success;
		}

		/// <summary>
		/// DBを圧縮して保存します。
		/// </summary>
		/// <param name="path">保存用パス</param>
		public bool BackupToZip(string path)
		{
			bool ret = false;

			try
			{
				DirectoryIO.Make(AppConst.TempBackupFolder);

				if(DirectoryIO.Exists(AppConst.TempBackupFolder) == true)
				{
					string temppath = string.Format(@"{0}\{1}", AppConst.TempBackupFolder, AppConst.DBPath);
					FileIO.Copy(db.DBLocation, temppath);

					ret = SharpZip.Compress(path, AppConst.TempBackupFolder);

					DirectoryIO.Delete(AppConst.TempBackupFolder);
				}
			}
			catch(Exception ex)
			{
				ErrLog.WriteException(ex);
			}

			return ret;
		}

		/// <summary>
		/// DBを世代管理バックアップします。
		/// </summary>
		/// <param name="path">保存場所</param>
		/// <param name="suffix">ファイル名の後ろに付ける文字</param>
		public void Backup(string path=AppConst.BackupFolder, string suffix="")
		{
			bool ret = false;
			try 
			{
				if (DirectoryIO.Exists(path) == false)
				{
					DirectoryIO.Make(path);
				}

				List<string> files = DirectoryIO.GetFiles(path).ToList<string>();

				files.Sort();

				if (files.Count >= AppConst.MaxBackupFile)
				{
					// 古いファイルを削除する。
					FileIO.Delete(files[0]);
				}

				DateTime dt = DateTime.Now;

				string name		= string.Format("{0}{1}.{2}", dt.ToString("yyyyMMddHHmmss"), suffix, AppConst.BackUpFileExt);
				string dstpath	= string.Format(@"{0}\{1}", path, name);

				// 圧縮して保存
				ret = BackupToZip(dstpath);
				//ret =  FileIO.Copy(db.DBLocation, dstpath);
			}
			catch(Exception ex)
			{
				ErrLog.WriteException(ex);
			}
			finally
			{
				if (ret == false)
				{
					AppMsgBox.Show(AppMsgBoxIndex.ErrorDBBackup);
				}
			}
		}

		/// <summary>
		/// 指定されたテーブルのフィールド値が他のテーブルで使用されているかどうかをチェックします。
		/// </summary>
		/// <param name="tablename">テーブル名</param>
		/// <param name="fld">フィールド名</param>
		/// <param name="val">値</param>
		/// <param name="without">除外</param>
		public bool CheckUsedOtherTable(string tablename, string fld, object val, params string[] without)
		{
			DataTable dt = null;

			List<string> lwo = new List<string>(without);

			foreach(KeyValuePair<string, DataTable> kvp in dicTbl)
			{
				if (kvp.Key != tablename && lwo.Contains(kvp.Key) == false)
				{
					dt = kvp.Value;

					foreach(DataColumn col in dt.Columns)
					{
						if (col.ColumnName == fld)
						{
							DBView dv = new DBView(dt);
							dv.SortQuery(col.ColumnName);

							if (dv.FindRow(val) == true)
							{
								return true;
							}
						}
					}
				}
			}

			return false;
		}

		/// <summary>
		/// 銀行コードと支店コードの組が、基本情報の銀行・会費・会員の口座のどれかで使われていれば true。
		/// </summary>
		/// <remarks>
		/// 銀行コードは ID でなくコードの値で参照されるので、<see cref="CheckUsedOtherTable"/> では調べられない。
		/// メモリー上のテーブルではなく、データベースを直接調べる。
		/// </remarks>
		public bool CheckUsedBankCode(int code, int shiten)
		{
			//¶ 2026/12/07 CC 追加
			//¶ 2026/12/31 CC 銀行コードマスタの訂正でも使うので、一覧の画面（FormMasterBankCode2）から移した（QA-100）
			// テーブル名、銀行コードの項目、支店コードの項目
			string[][] targets =
			{
				new string[] { TableProp.t_bank,  t_bank.FBNK_Code,          t_bank.FBNK_CodeShiten },
				new string[] { TableProp.t_kaihi, t_kaihi.FKaihi_BankCode,   t_kaihi.FKaihi_BankCodeShiten },
				new string[] { TableProp.t_kaiin, t_kaiin.FKaiin_BankCode1,  t_kaiin.FKaiin_BankShitenCode1 },
				new string[] { TableProp.t_kaiin, t_kaiin.FKaiin_BankCode2,  t_kaiin.FKaiin_BankShitenCode2 },
				new string[] { TableProp.t_kaiin, t_kaiin.FKaiin_BankCode3,  t_kaiin.FKaiin_BankShitenCode3 },
			};

			foreach (string[] target in targets)
			{
				DataTable dt = FillQuery(
					$"SELECT TOP 1 {target[1]} FROM {target[0]} WHERE {target[1]} = {code} AND {target[2]} = {shiten}");

				if (dt != null && dt.Rows.Count > 0)
				{
					return true;
				}
			}

			return false;
		}

		/// <summary>
		/// Selectクエリの内容をDataTableにfillします。
		/// </summary>
		/// <param name="sql">実行する Select 文</param>
		/// <returns></returns>
		public DataTable FillQuery(string sql)
		{
			DataTable dt = new DataTable();

			if (db != null)
			{
				DBFill dbf = new DBFill(db, sql);

				if (dbf.Fill(dt) >= 0)
				{
					return dt;
				}
			}

			return null;
		}
		/// <summary>
		/// Selectクエリの内容をDataTableにfillします。
		/// </summary>
		/// <param name="dq"></param>
		/// <returns></returns>
		public DataTable FillQuery(DBQuery dq)
		{
			return FillQuery(dq.Sql);
		}

		/// <summary>
		/// レコードを比較して差異があればtrueを返します。
		/// </summary>
		/// <param name="srcrow">元レコード</param>
		/// <param name="dstrow">後レコード</param>
		/// <returns></returns>
		public static bool CheckModified(DataRow srcrow, DataRow dstrow)
		{
			foreach(DataColumn col in srcrow.Table.Columns)
			{
				if (col.ColumnName == "ID_Auto")
				{
					// ID_Autoは無視
					continue;
				}

				if (dstrow.Table.Columns.Contains(col.ColumnName) == true)
				{
					string src = Cast.String(srcrow[col.ColumnName]);
					string dst = Cast.String(dstrow[col.ColumnName]);

					if (src != dst)
					{
						return true;
					}
				}
			}

			return false;
		}

		/// <summary>
		/// DataRowのカラム情報に基づいてコピーし、マッチしなかったカラムの数を返します。（0なら正しくコピーされた事になる）
		/// </summary>
		/// <param name="srow">コピー元</param>
		/// <param name="drow">コピー先</param>
		/// <returns>マッチしなかったカラムの数（0なら正しくコピーされた事になる）</returns>
		public static int CopyDataRow(DataRow srow, DataRow drow)
		{
			return CopyDataRow(srow, drow, (List<string>)null);
		}
		
		/// <summary>
		/// DataRowのカラム情報に基づいてコピーし、マッチしなかったカラムの数を返します。（0なら正しくコピーされた事になる）
		/// </summary>
		/// <param name="srow">コピー元</param>
		/// <param name="drow">コピー先</param>
		/// <param name="exceptfields">コピー除外フィールドリスト</param>
		/// <returns>マッチしなかったカラムの数（0なら正しくコピーされた事になる）</returns>
		public static int CopyDataRow(DataRow srow, DataRow drow, string[] exceptfields)
		{
			List<string>	lists = new List<string>(exceptfields);
			
			return CopyDataRow(srow, drow, lists);
		}
		
		/// <summary>
		/// DataRowのカラム情報に基づいてコピーし、マッチしなかったカラムの数を返します。（0なら正しくコピーされた事になる）
		/// </summary>
		/// <param name="srow">コピー元</param>
		/// <param name="drow">コピー先</param>
		/// <param name="exceptfields">コピー除外フィールドリスト</param>
		/// <returns>マッチしなかったカラムの数（0なら正しくコピーされた事になる）</returns>
		public static int CopyDataRow(DataRow srow, DataRow drow, List<string> exceptfields)
		{
			DataTable tblDst = drow.Table;
			DataTable tblSrc = srow.Table;

			// 列数
			int cnt = tblDst.Columns.Count;

			foreach (DataColumn col in tblSrc.Columns)
			{
				string name = col.ColumnName;

				// コピー除外フィールドのため、スルー
				if (exceptfields != null && exceptfields.Contains(name) == true)
				{
					continue;
				}
				
				if (tblDst.Columns.Contains(name) == false)
				{
					// 同一カラム名がない
					ErrLog.WriteLine("■ CopyDataRow:同一カラム名が見つかりません。{0}", name);
					continue;	
				}

				if (col.DataType != tblDst.Columns[name].DataType)
				{
					// 型が異なる
					ErrLog.WriteLine("■ CopyDataRow:コピー先の型と異なります。");
					continue;
				}

				// 同一カラム発見
				cnt--;

				if (col.AutoIncrement == true)
				{
					// 自動インクリメント項目は対象外
					continue;
				}

				if (name == "ID_Auto")
				{
					// AutoIncrementを拾えないようなので、泣く泣く固定指定。。。
					continue;
				}

				if (drow[name].ToString() == srow[name].ToString())
				{
					// 同一値なので無視
					continue;
				}

				drow.BeginEdit();
				drow[name] = srow[name];
				drow.EndEdit();
			}

			return cnt;
		}
	}
}
