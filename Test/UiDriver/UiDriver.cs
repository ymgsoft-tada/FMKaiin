// 動作検証用のドライバー（FMKaiin のプロジェクトには含めない。ビルドと実行は Test/run-ui.sh）。
//
// 仕組み（_doc/manual/tools/ManualCapture.cs と同じ）:
//   作業フォルダー（bin\Debug のコピーと、検証用の Data.db）をカレント フォルダーにして実行する。
//   別の AppDomain で FMKaiin.exe をそのまま起動し、同じ AppDomain の中の別スレッドから、シナリオの命令どおりに画面を操作する。
//   画面の操作は、すべて画面のスレッドに頼んで行う（Control.Invoke / BeginInvoke）。キーボードとマウスの入力は送らない。
//   FMKaiin の型は、名前で探して使う（参照しない）。
//
// 使い方:
//   UiDriver.exe <シナリオ ファイル> <結果の保存先フォルダー> [制限時間（秒）]
//
// 結果:
//   命令 1 行ごとに「ok 行番号 命令」か「NG 行番号 命令 : 理由」を表示する。すべて通ると、最後に ALL PASSED と表示する。
//   同じ内容を、保存先フォルダーの result.log（UTF-8）にも書く。画像（capture、NG のとき）も同じフォルダーに保存する。
//   終了コード: 0 = すべて合格、1 = NG あり、2 = 使い方の誤り、3 = 制限時間切れ。
//
// シナリオの書き方は Test/scenarios/README.md。
using System;
using System.Collections;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

/// <summary>
/// [作成者 CC]
/// 動作検証用のドライバー。シナリオ ファイルの命令どおりに FMKaiin の画面を操作して、結果を確かめる。
/// </summary>
internal static class UiDriver
{
	private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly;

	//¶ 2026/12/04 CC 画面が開くのを待つ時間の上限（ミリ秒）
	private const int WaitFormTimeout = 30000;

	[DllImport("user32.dll")]
	private static extern bool PrintWindow(IntPtr hWnd, IntPtr hdc, int flags);
	[DllImport("user32.dll")]
	private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
	[DllImport("dwmapi.dll")]
	private static extern int DwmGetWindowAttribute(IntPtr hWnd, int attr, out RECT rect, int size);

	[StructLayout(LayoutKind.Sequential)]
	private struct RECT
	{
		public int Left, Top, Right, Bottom;
	}

	private static string _scenario;
	private static string _outDir;
	private static StreamWriter _log;
	//¶ 2026/12/07 CC 命令ごとの経過時間（timing.log）。結果（result.log）の書式は変えない
	private static StreamWriter _timing;
	private static int _ng = 0;
	private static long _errLogSize = 0;

	//¶ 2026/12/04 CC 操作の対象にしている画面（wait で切り替わる）
	private static Form _current = null;

	//¶ 2026/12/04 CC 待たずに頼んだ操作（Post）の中で起きた例外。次の命令の前に調べる
	private static volatile Exception _asyncError = null;

	[STAThread]
	private static int Main(string[] args)
	{
		Console.OutputEncoding = new UTF8Encoding(false);

		if (args.Length < 2)
		{
			Console.WriteLine("使い方: UiDriver.exe <シナリオ ファイル> <結果の保存先フォルダー> [制限時間（秒）]");
			return 2;
		}

		string here = Directory.GetCurrentDirectory();
		string app = Path.Combine(here, "FMKaiin.exe");
		if (File.Exists(app) == false || File.Exists(Path.Combine(here, "Data.db")) == false)
		{
			Console.WriteLine("カレント フォルダーに FMKaiin.exe と Data.db がありません: " + here);
			return 2;
		}
		//¶ 2026/12/04 CC 開発用の DB を書き換えないための保護（make-demo-db.ps1 と同じ決まり）
		if (here.IndexOf("\\bin\\", StringComparison.OrdinalIgnoreCase) >= 0 || here.EndsWith("\\bin", StringComparison.OrdinalIgnoreCase) == true)
		{
			Console.WriteLine("開発用の出力フォルダーでは実行しません: " + here);
			return 2;
		}
		if (File.Exists(args[0]) == false)
		{
			Console.WriteLine("シナリオ ファイルがありません: " + args[0]);
			return 2;
		}

		int timeout = 180;
		if (args.Length >= 3)
		{
			int.TryParse(args[2], out timeout);
		}

		Directory.CreateDirectory(args[1]);

		//¶ 2026/12/04 CC FMKaiin.exe を「起動した実行ファイル」として動かすため、別の AppDomain で実行する
		AppDomainSetup setup = new AppDomainSetup();
		setup.ApplicationBase = here;
		setup.ConfigurationFile = app + ".config";
		AppDomain domain = AppDomain.CreateDomain("FMKaiin", null, setup);
		domain.SetData("scenario", Path.GetFullPath(args[0]));
		domain.SetData("outDir", Path.GetFullPath(args[1]));
		domain.SetData("timeout", timeout);
		domain.DoCallBack(StartAutomation);
		domain.ExecuteAssembly(app);

		//¶ 2026/12/04 CC ここへ来るのは、シナリオが終わる前にアプリが終了したとき（二重起動で終了した、など）
		Console.WriteLine("NG 0 (起動) : シナリオが終わる前に FMKaiin.exe が終了しました（アプリを実行中のときは、終了してからやり直してください）。");
		return 1;
	}

	/// <summary>FMKaiin.exe と同じ AppDomain で、画面を操作するスレッドを始める。</summary>
	private static void StartAutomation()
	{
		_scenario = (string)AppDomain.CurrentDomain.GetData("scenario");
		_outDir = (string)AppDomain.CurrentDomain.GetData("outDir");
		int timeout = (int)AppDomain.CurrentDomain.GetData("timeout");

		_log = new StreamWriter(Path.Combine(_outDir, "result.log"), false, new UTF8Encoding(false));
		_log.AutoFlush = true;
		_timing = new StreamWriter(Path.Combine(_outDir, "timing.log"), false, new UTF8Encoding(false));
		_timing.AutoFlush = true;
		_timing.WriteLine("# 行\t命令の時間(ms)\t開始からの時間(ms)\t命令");

		string errLog = Path.Combine(Directory.GetCurrentDirectory(), "err.log");
		if (File.Exists(errLog) == true)
		{
			_errLogSize = new FileInfo(errLog).Length;
		}

		Thread worker = new Thread(Automate);
		worker.IsBackground = true;
		worker.Start();

		Thread watchdog = new Thread(delegate ()
		{
			Thread.Sleep(timeout * 1000);
			Write("NG 0 (全体) : 制限時間（" + timeout + " 秒）を過ぎたので終了します。");
			try
			{
				CaptureAll("timeout");
			}
			catch (Exception)
			{
				// 画像が撮れなくても、終了はする
			}
			Environment.Exit(3);
		});
		watchdog.IsBackground = true;
		watchdog.Start();
	}

	private static void Write(string line)
	{
		Console.WriteLine(line);
		if (_log != null)
		{
			_log.WriteLine(line);
		}
	}

	#region シナリオの実行

	private static void Automate()
	{
		string[] lines = File.ReadAllLines(_scenario, Encoding.UTF8);
		//¶ 2026/12/07 CC 経過時間。key や click は処理の終わりを待たないので、処理の時間は、次の wait や msgbox の行に出る
		System.Diagnostics.Stopwatch total = System.Diagnostics.Stopwatch.StartNew();

		for (int i = 0; i < lines.Length; i++)
		{
			string line = lines[i].Trim();
			if (line.Length == 0 || line[0] == '#')
			{
				continue;
			}

			string cmd, arg;
			Split(line, out cmd, out arg);
			if (cmd == "quit")
			{
				break;
			}

			long started = total.ElapsedMilliseconds;
			try
			{
				string note = Run(cmd, arg);
				ThrowAsyncError();
				_timing.WriteLine((i + 1) + "\t" + (total.ElapsedMilliseconds - started) + "\t" + total.ElapsedMilliseconds + "\t" + line);
				Write("ok " + (i + 1) + " " + line + (note != null ? "  [" + note + "]" : ""));
			}
			catch (Exception ex)
			{
				Exception inner = Unwrap(ex);
				_ng++;
				Write("NG " + (i + 1) + " " + line + " : " + inner.GetType().Name + ": " + inner.Message);
				if ((inner is ScenarioException) == false)
				{
					Write(inner.ToString());
				}
				try
				{
					CaptureAll("NG-" + (i + 1));
				}
				catch (Exception)
				{
					// 画像が撮れなくても、結果は出す
				}
				//¶ 2026/12/04 CC 1 つ失敗したら、後ろの命令は前提が崩れているので、そこでやめる
				break;
			}
		}

		Finish();
	}

	/// <summary>アプリを終わらせて、ログを調べ、結果を表示して終了する。</summary>
	private static void Finish()
	{
		try
		{
			Form top = Top();
			if (top != null)
			{
				//¶ 2026/12/04 CC アプリの終了処理（データベースを閉じる）。メイン画面を閉じると確認が出るので、直接呼ぶ
				Ui(top, delegate ()
				{
					AppType("AppGlobal").GetMethod("Finish", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
				});
			}
		}
		catch (Exception ex)
		{
			_ng++;
			Write("NG 0 (終了処理) : " + Unwrap(ex).Message);
		}

		//¶ 2026/12/04 CC アプリがエラー ログに書いていたら、画面の上では通っていても NG にする
		try
		{
			string errLog = Path.Combine(Directory.GetCurrentDirectory(), "err.log");
			if (File.Exists(errLog) == true && new FileInfo(errLog).Length > _errLogSize)
			{
				string added;
				using (FileStream fs = new FileStream(errLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
				{
					fs.Seek(_errLogSize, SeekOrigin.Begin);
					using (StreamReader reader = new StreamReader(fs, Encoding.GetEncoding(932)))
					{
						added = reader.ReadToEnd();
					}
				}

				//¶ 2026/12/04 CC 起動のたびに書かれる開始・終了の行（[Error Log System]）は、エラーではないので数えない
				bool error = false;
				foreach (string logLine in added.Replace("\r\n", "\n").Split('\n'))
				{
					if (logLine.Trim().Length > 0 && logLine.IndexOf("[Error Log System]", StringComparison.Ordinal) < 0)
					{
						error = true;
						break;
					}
				}
				if (error == true)
				{
					_ng++;
					Write("NG 0 (err.log) : 実行中に、エラー ログへの書き込みがありました。");
					Write(added);
				}
			}
		}
		catch (Exception ex)
		{
			Write("（err.log を調べられませんでした: " + ex.Message + "）");
		}

		if (_ng == 0)
		{
			Write("ALL PASSED");
		}
		else
		{
			Write("FAILED " + _ng);
		}
		_log.Close();
		Environment.Exit(_ng == 0 ? 0 : 1);
	}

	/// <summary>命令を 1 つ実行する。結果に添える補足（無ければ null）を返す。</summary>
	private static string Run(string cmd, string arg)
	{
		string a, b;
		switch (cmd)
		{
			case "login":
				// login <担当者コード> <パスワード>
				Split(arg, out a, out b);
				Login(a, b);
				return null;

			case "wait":
				// wait <画面のクラス名>
				_current = WaitTop(arg, WaitFormTimeout);
				return "タイトル: " + TextOf(_current);

			//¶ 2026/12/15 CC 時間のかかる処理（全ページの PDF 保存など）の後に、画面が戻るのを待つ
			case "wait-long":
				// wait-long <画面のクラス名> <待つ秒数>
				Split(arg, out a, out b);
				_current = WaitTop(a, int.Parse(b) * 1000);
				return "タイトル: " + TextOf(_current);

			case "click":
				// click <コントロールのフィールド名>
				Click(arg);
				return null;

			case "key":
				// key <F1～F12>
				PressKey(arg);
				return null;

			case "call":
				// call <引数なしのメソッド名>
				{
					//¶ 2026/12/04 CC 「sgrid.SelectInput」のように、画面のフィールドの先のメソッドも呼べる（一覧を入力状態にする、など）
					Form form = Current();
					object target = form;
					string name = arg;
					int dot = arg.LastIndexOf('.');
					if (dot >= 0)
					{
						target = ResolvePath(arg.Substring(0, dot));
						name = arg.Substring(dot + 1);
						if (target == null)
						{
							throw new ScenarioException(arg.Substring(0, dot) + " が null です。");
						}
					}
					MethodInfo method = null;
					for (Type type = target.GetType(); type != null && method == null; type = type.BaseType)
					{
						foreach (MethodInfo m in type.GetMethods(Declared))
						{
							if (m.Name == name && m.GetParameters().Length == 0)
							{
								method = m;
								break;
							}
						}
					}
					if (method == null)
					{
						throw new ScenarioException(target.GetType().Name + " に、引数なしのメソッド " + name + " がありません。");
					}
					Post(form, delegate () { method.Invoke(target, null); });
				}
				return null;

			case "set":
				// set <コントロールのフィールド名> <値>
				Split(arg, out a, out b);
				return SetValue(a, b);

			case "msgbox":
				// msgbox <Yes|No|OK|Cancel> [メッセージに含まれる文字]
				Split(arg, out a, out b);
				return AnswerMsgBox(a, b);

			case "close":
				{
					Form form = Current();
					Post(form, delegate () { form.Close(); });
				}
				return null;

			case "capture":
				// capture <画像の名前>
				Capture(Current(), arg);
				return null;

			case "sleep":
				Thread.Sleep(int.Parse(arg));
				return null;

			case "expect-title":
				// expect-title <タイトル バーの文字列>
				Expect(arg, TextOf(Current()));
				return null;

			case "expect-text":
				// expect-text <コントロールのフィールド名> <文字列>   （文字列の末尾が * なら、前方一致）
				Split(arg, out a, out b);
				{
					Control ctl = ControlOf(a);
					string actual = null;
					Ui(Current(), delegate () { actual = ReadText(ctl); });
					Expect(b, actual);
				}
				return null;

			case "expect-visible":
				// expect-visible <コントロールのフィールド名> <true|false>
				Split(arg, out a, out b);
				{
					Control ctl = ControlOf(a);
					bool actual = false;
					Ui(Current(), delegate () { actual = ctl.Visible; });
					Expect(b.ToLowerInvariant(), actual ? "true" : "false");
				}
				return null;

			//¶ 2026/12/15 CC 画面の幅に合わせて広がるコントロールが、右端まで届いているか（右の余白が、左の余白と同じか）を確かめる
			case "expect-side-margins":
				// expect-side-margins <コントロールのフィールド名>
				{
					Control ctl = ControlOf(arg.Trim());
					int left = 0;
					int right = 0;
					Ui(Current(), delegate ()
					{
						left = ctl.Left;
						right = ctl.Parent.ClientSize.Width - ctl.Right;
					});
					Expect("左 " + left + " / 右 " + left, "左 " + left + " / 右 " + right);
				}
				return null;

			//¶ 2026/12/15 CC 画面を最大化する・元の大きさに戻す（タイトル バーのボタンを押したのと同じ状態にする）
			case "window-state":
				// window-state <Normal|Maximized>
				{
					FormWindowState state = (FormWindowState)Enum.Parse(typeof(FormWindowState), arg.Trim(), true);
					Form form = Current();
					Ui(form, delegate () { form.WindowState = state; });
				}
				return null;

			//¶ 2026/12/07 CC ここから Enter・Tab でのフォーカスの移動を確かめる命令
			case "press":
				// press <Enter|Tab|Shift+Enter|Shift+Tab>   （フォーカスのあるコントロールで、キーを押す）
				PressFocusKey(arg);
				return null;

			case "expect-focus":
				// expect-focus <コントロールのフィールド名>   （フォーカスが、そのコントロールか、その中にある）
				{
					Control ctl = ControlOf(arg);
					string actual = null;
					Ui(Current(), delegate () { actual = FocusName(ctl, arg); });
					Expect(arg, actual);
				}
				return null;
			//¶ 2026/12/07 CC ここまで

			case "expect-enabled":
				// expect-enabled <コントロールのフィールド名> <true|false>
				Split(arg, out a, out b);
				{
					Control ctl = ControlOf(a);
					bool actual = false;
					Ui(Current(), delegate () { actual = ctl.Enabled; });
					Expect(b.ToLowerInvariant(), actual ? "true" : "false");
				}
				return null;

			case "expect-sql":
				// expect-sql <期待する値> <値を 1 つ返す SQL>
				Split(arg, out a, out b);
				ExpectSql(a, b);
				return null;

			case "show-sql":
				// show-sql <値を 1 つ返す SQL>   （値を表示するだけ。合否には関係しない）
				return "値: " + Scalar(arg);

			case "sql":
				// sql <更新の SQL>   （ログインの前に書く。検証用のデータを足す・変えるためのもの）
				WaitLoginReady();
				return "行数: " + Execute(arg);

			case "filedialog":
				// filedialog <保存先・開くファイルのパス | cancel>   （OS 標準の「名前を付けて保存」「開く」に答える）
				return AnswerFileDialog(arg);

			case "expect-value":
				// expect-value <メンバーの道筋> <値>   （例: expect-value dvGrid.Count 7 / expect-value iTotalCost.Value 173550）
				Split(arg, out a, out b);
				Expect(b, ReadPath(a));
				return null;

			case "show-value":
				// show-value <メンバーの道筋>
				return "値: " + ReadPath(arg);

			case "expect-value-sql":
				// expect-value-sql <メンバーの道筋> <値を 1 つ返す SQL>   （画面の値と、SQL の結果が一致する。期待値を決め打ちにできない #db copy 用）
				Split(arg, out a, out b);
				{
					string screen = ReadPath(a);
					string db = null;
					for (int i = 0; i < 20; i++)
					{
						db = Scalar(b);
						if (db == screen)
						{
							break;
						}
						Thread.Sleep(500);
					}
					if (db != screen)
					{
						throw new ScenarioException("画面: " + screen + " / SQL: " + db);
					}
					return "値: " + screen;
				}

			case "count-table":
				// count-table <メンバーの道筋> <文字列>   （その文字列を含む行の数を表示するだけ。中身は書き出さない。#db copy 用）
				Split(arg, out a, out b);
				{
					System.Data.DataTable table = ReadTable(a);
					int count = 0;
					foreach (System.Data.DataRow row in table.Rows)
					{
						foreach (object cell in row.ItemArray)
						{
							if (Format(cell).IndexOf(b, StringComparison.Ordinal) >= 0)
							{
								count++;
								break;
							}
						}
					}
					return "行数: " + count + " / 全 " + table.Rows.Count + " 行";
				}

			case "expect-tooltip":
				// expect-tooltip <文字列>   （入力欄の横に出ているエラー表示（ツール チップ）に、その文字列が含まれる）
				return ExpectToolTip(arg);

			case "expect-table-contains":
				// expect-table-contains <メンバーの道筋> <文字列>   （表のどこかのセルに、その文字列が含まれる）
				Split(arg, out a, out b);
				ExpectTableContains(a, b, true);
				return null;

			case "expect-table-lacks":
				// expect-table-lacks <メンバーの道筋> <文字列>   （表のどのセルにも、その文字列が含まれない）
				Split(arg, out a, out b);
				ExpectTableContains(a, b, false);
				return null;

			case "show-table":
				// show-table <メンバーの道筋>   （表の中身を、結果に書き出す。50 行まで）
				ShowTable(arg);
				return null;

			case "select-row":
				// select-row <一覧のフィールド名> <行（0 始まり）>
				Split(arg, out a, out b);
				{
					Control grid = ControlOf(a);
					//¶ 2026/12/15 CC 行の後ろに列（0 始まり）を書くと、その列も指す（1 列目が入力できない一覧で、入力できる列のセルをクリックしたのと同じにする）
					string[] rowCol = b.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
					int row = int.Parse(rowCol[0]);
					int col = rowCol.Length > 1 ? int.Parse(rowCol[1]) : -1;
					//¶ 2026/12/04 CC 実際に行をクリックしたときと同じように、先に一覧へフォーカスを移す（入力欄からフォーカスが外れて、入力中の値が、それまでの行へ書き戻される）
					Ui(Current(), delegate ()
					{
						if (grid.CanSelect == true)
						{
							grid.Select();
						}
						FindProperty(grid.GetType(), "Row").SetValue(grid, row, null);
						if (col >= 0)
						{
							FindProperty(grid.GetType(), "Col").SetValue(grid, col, null);
						}
					});
				}
				return null;

			case "expect-file":
				// expect-file <パス> <exists|missing>   （パスは、作業フォルダーからの相対でよい）
				Split(arg, out a, out b);
				Expect(b, File.Exists(Path.GetFullPath(a)) ? "exists" : "missing");
				return null;

			//¶ 2026/12/08 CC ここからモンキー（Test/cases/M_モンキー.md）
			case "monkey":
				// monkey <種> <手数> <open|fkey|input|burst>   （終わるとメイン画面に戻る。操作の記録は monkey-<モード>-<種>.log）
				return Monkey(arg);

			case "check-db":
				// check-db <検査の SQL のファイル>   （ファイルの 1 行が、0 を返すべき SQL。# で始まる行と空行は飛ばす）
				return CheckDb(arg);
			//¶ 2026/12/08 CC ここまで

			default:
				throw new ScenarioException("知らない命令です: " + cmd);
		}
	}

	/// <summary>ログイン画面が出て、起動時の準備が終わるまで待つ。</summary>
	private static Form WaitLoginReady()
	{
		Form login = WaitTop("FormLogin2", WaitFormTimeout);
		_current = login;

		//¶ 2026/12/04 CC 起動時の準備が終わるまで、入力欄のパネルは無効になっている
		Control body = (Control)Field(login, "secBody");
		for (int i = 0; ; i++)
		{
			bool enabled = false;
			Ui(login, delegate () { enabled = body.Enabled; });
			if (enabled == true)
			{
				break;
			}
			if (i >= 600)
			{
				throw new ScenarioException("起動時の準備が終わりませんでした。");
			}
			Thread.Sleep(100);
		}
		return login;
	}

	private static void Login(string code, string password)
	{
		Form login = WaitLoginReady();

		SetValue("iCode", code);
		SetValue("iPwd", password);
		MethodInfo method = FindMethod(login.GetType(), "btnLogin_Click");
		Post(login, delegate () { method.Invoke(login, new object[] { null, EventArgs.Empty }); });
	}

	private static void Click(string name)
	{
		Form form = Current();
		Control ctl = ControlOf(name);

		bool usable = false;
		Ui(form, delegate () { usable = ctl.Visible == true && ctl.Enabled == true; });
		if (usable == false)
		{
			throw new ScenarioException("表示されていないか、無効になっています: " + name);
		}

		//¶ 2026/12/04 CC Button でない部品（メニューの左のボタンなど）もあるので、クリックの処理（OnClick）を直接呼ぶ
		MethodInfo onClick = FindMethod(ctl.GetType(), "OnClick");
		Post(form, delegate ()
		{
			//¶ 2026/12/04 CC 実際のクリックと同じように、ボタンへフォーカスを移してから押す（入力欄からフォーカスが外れて、入力中の値が行へ書き戻される）。
			//¶ 2026/12/04 CC フォーカスを受けない部品（メニューの左のボタンなど）は、そのまま押す
			if (ctl.CanSelect == true)
			{
				ctl.Select();
			}
			onClick.Invoke(ctl, new object[] { EventArgs.Empty });
		});
	}

	private static void PressKey(string keyName)
	{
		Form form = Current();
		Keys key = (Keys)Enum.Parse(typeof(Keys), keyName, true);

		object binder = Field(form, "funcKeys");
		if (binder == null)
		{
			throw new ScenarioException("この画面には、ファンクション キーの帯（funcKeys）がありません。");
		}

		//¶ 2026/12/04 CC 定義されていないキーと、無効・非表示のボタンのキーは、実機では何も起きない。シナリオの誤りか不具合なので、NG にする
		object bar = FindProperty(binder.GetType(), "Bar").GetValue(binder, null);
		Control button = null;
		Ui(form, delegate () { button = (Control)bar.GetType().GetMethod("GetButton").Invoke(bar, new object[] { key }); });
		if (button == null)
		{
			throw new ScenarioException("この画面には、" + keyName + " のボタンがありません。");
		}
		bool usable = false;
		Ui(form, delegate () { usable = button.Visible == true && button.Enabled == true; });
		if (usable == false)
		{
			throw new ScenarioException(keyName + " のボタンは、表示されていないか、無効になっています。");
		}

		MethodInfo exec = binder.GetType().GetMethod("Exec", new Type[] { typeof(Keys) });
		Post(form, delegate () { exec.Invoke(binder, new object[] { key }); });
	}

	//¶ 2026/12/07 CC ここから Enter・Tab でのフォーカスの移動を確かめる命令
	[DllImport("user32.dll")]
	private static extern IntPtr GetFocus();
	[DllImport("user32.dll")]
	private static extern bool GetKeyboardState(byte[] state);
	[DllImport("user32.dll")]
	private static extern bool SetKeyboardState(byte[] state);
	[DllImport("user32.dll", EntryPoint = "SendMessage")]
	private static extern IntPtr SendKeyMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	/// <summary>
	/// フォーカスのあるコントロールで、キーを押す（Enter・Tab と、Shift との組み合わせ）。
	/// </summary>
	/// <remarks>
	/// 実際のキー入力（SendInput）は、画面がいちばん手前に無いと届かず、ほかのアプリへ入ってしまうおそれがあるので使わない。
	/// メッセージ ループがキーのメッセージに対して行うこと（PreProcessControlMessage → 処理されなければウィンドウへ渡す）を、
	/// 画面のスレッドでそのまま行う。Shift は、このスレッドのキーの状態を書き換えて、押していることにする。
	/// </remarks>
	private static void PressFocusKey(string keyName)
	{
		const int WM_KEYDOWN = 0x0100;
		const int WM_KEYUP = 0x0101;
		const int VK_SHIFT = 0x10;

		Form form = Current();
		bool shift = false;
		string name = keyName.Trim();
		if (name.StartsWith("Shift+", StringComparison.OrdinalIgnoreCase) == true)
		{
			shift = true;
			name = name.Substring(6);
		}
		Keys key = (Keys)Enum.Parse(typeof(Keys), name, true);
		if (key != Keys.Enter && key != Keys.Tab)
		{
			throw new ScenarioException("press で押せるのは、Enter と Tab（と Shift との組み合わせ）だけです: " + keyName);
		}

		bool focused = true;
		Ui(form, delegate ()
		{
			IntPtr hwnd = GetFocus();
			Control target = hwnd == IntPtr.Zero ? null : Control.FromChildHandle(hwnd);
			if (target == null)
			{
				focused = false;
				return;
			}

			byte[] state = new byte[256];
			GetKeyboardState(state);
			byte saved = state[VK_SHIFT];
			state[VK_SHIFT] = (byte)(shift ? 0x80 : 0);
			SetKeyboardState(state);
			try
			{
				Message msg = Message.Create(hwnd, WM_KEYDOWN, (IntPtr)(int)key, (IntPtr)1);
				if (target.PreProcessControlMessage(ref msg) != PreProcessControlState.MessageProcessed)
				{
					SendKeyMessage(hwnd, WM_KEYDOWN, msg.WParam, msg.LParam);
				}
				// 離したキーは、そのときフォーカスのあるところへ届く
				IntPtr now = GetFocus();
				if (now != IntPtr.Zero)
				{
					SendKeyMessage(now, WM_KEYUP, (IntPtr)(int)key, unchecked((IntPtr)(int)0xC0000001));
				}
			}
			finally
			{
				state[VK_SHIFT] = saved;
				SetKeyboardState(state);
			}
		});
		if (focused == false)
		{
			throw new ScenarioException("フォーカスのあるコントロールがありません。");
		}
	}

	/// <summary>
	/// フォーカスが <paramref name="expected"/> か、その中にあれば <paramref name="expectedName"/>。
	/// なければ、フォーカスのあるコントロールの名前（中に作られた名前の無いコントロールなら、親の名前）。画面のスレッドで呼ぶ。
	/// </summary>
	private static string FocusName(Control expected, string expectedName)
	{
		IntPtr hwnd = GetFocus();
		Control focused = hwnd == IntPtr.Zero ? null : Control.FromChildHandle(hwnd);
		if (focused == null)
		{
			return "（フォーカスなし）";
		}

		string name = null;
		for (Control ctl = focused; ctl != null; ctl = ctl.Parent)
		{
			if (ctl == expected)
			{
				return expectedName;
			}
			if (name == null && string.IsNullOrEmpty(ctl.Name) == false)
			{
				name = ctl.Name;
			}
		}
		return name ?? focused.GetType().Name;
	}
	//¶ 2026/12/07 CC ここまで

	private static string SetValue(string name, string value)
	{
		Form form = Current();
		Control ctl = ControlOf(name);
		bool focused = true;

		Ui(form, delegate ()
		{
			//¶ 2026/12/04 CC 入力欄は、フォーカスが外れるときに行へ書き戻す作りなので、実際の入力と同じように、フォーカスを移してから値を入れる
			ctl.Select();
			//¶ 2026/12/04 CC 一覧つきの画面では、一覧が入力状態でないと、入力欄へフォーカスが移らないことがある。そのときは、値が行へ書き戻されないので、結果に書く
			focused = ctl.ContainsFocus == true || IsActive(form, ctl) == true;

			string type = ctl.GetType().Name;
			if (type == "SDateBox")
			{
				PropertyInfo prop = FindProperty(ctl.GetType(), "Value");
				if (value.Length == 0)
				{
					prop.SetValue(ctl, null, null);
				}
				else
				{
					prop.SetValue(ctl, DateTime.Parse(value), null);
				}
			}
			else if (value.StartsWith("index:") == true)
			{
				// コンボの、上から何番目か（0 始まり）
				FindProperty(ctl.GetType(), "SelectedIndex").SetValue(ctl, int.Parse(value.Substring(6)), null);
			}
			else if (value.StartsWith("checked:") == true)
			{
				FindProperty(ctl.GetType(), "Checked").SetValue(ctl, value.Substring(8).ToLowerInvariant() == "true", null);
			}
			//¶ 2026/12/16 CC スクロール バーのように、Text ではなく整数の Value を持つコントロール（余白設定の画面の横・縦）。「set hScroll value:70」
			else if (value.StartsWith("value:") == true)
			{
				FindProperty(ctl.GetType(), "Value").SetValue(ctl, int.Parse(value.Substring(6)), null);
			}
			//¶ 2026/12/16 CC ここまで
			else
			{
				FindProperty(ctl.GetType(), "Text").SetValue(ctl, value, null);
			}
		});
		return focused ? null : "注意: フォーカスが移らなかった（行へ書き戻されない可能性がある。一覧の入力欄なら、先に call sgrid.SelectInput で入力状態にする）";
	}

	/// <summary>画面の中で、いまフォーカスを持っているコントロール（入れ子のコンテナーの中までたどる）が、<paramref name="ctl"/> か、その中にあるか。</summary>
	private static bool IsActive(ContainerControl container, Control ctl)
	{
		Control active = container.ActiveControl;
		ContainerControl inner = active as ContainerControl;
		while (inner != null && inner.ActiveControl != null)
		{
			active = inner.ActiveControl;
			inner = active as ContainerControl;
		}
		for (Control c = active; c != null; c = c.Parent)
		{
			if (c == ctl)
			{
				return true;
			}
		}
		return false;
	}

	private static string AnswerMsgBox(string answer, string contains)
	{
		Form box = WaitTop("SMsgBox", WaitFormTimeout);
		string text = MsgBoxText(box);
		if (string.IsNullOrEmpty(contains) == false && text.IndexOf(contains, StringComparison.Ordinal) < 0)
		{
			throw new ScenarioException("メッセージが違います。期待: 「" + contains + "」を含む / 実際: " + text);
		}

		DialogResult want = (DialogResult)Enum.Parse(typeof(DialogResult), answer, true);
		Control button = null;
		Ui(box, delegate () { button = FindButton(box, want); });
		if (button == null)
		{
			throw new ScenarioException("メッセージに「" + answer + "」のボタンがありません: " + text);
		}

		MethodInfo onClick = FindMethod(button.GetType(), "OnClick");
		Post(box, delegate () { onClick.Invoke(button, new object[] { EventArgs.Empty }); });
		return "メッセージ: " + text;
	}

	private static Control FindButton(Control parent, DialogResult want)
	{
		foreach (Control child in parent.Controls)
		{
			if (child.Tag is DialogResult && (DialogResult)child.Tag == want)
			{
				return child;
			}
			Control found = FindButton(child, want);
			if (found != null)
			{
				return found;
			}
		}
		return null;
	}

	/// <summary>メッセージ ボックス（SMsgBox）の本文を、1 行にして返す。</summary>
	private static string MsgBoxText(Form box)
	{
		StringBuilder sb = new StringBuilder();
		try
		{
			IEnumerable lines = (IEnumerable)Field(box, "_lines");
			foreach (object line in lines)
			{
				if (sb.Length > 0)
				{
					sb.Append(" / ");
				}
				sb.Append(Convert.ToString(Member(line, "Text")));
			}
		}
		catch (Exception)
		{
			sb.Append("（本文を読めませんでした）");
		}
		return "[" + TextOf(box) + "] " + sb;
	}

	private static void Expect(string expected, string actual)
	{
		bool ok;
		if (expected.EndsWith("*") == true)
		{
			ok = actual != null && actual.StartsWith(expected.Substring(0, expected.Length - 1), StringComparison.Ordinal);
		}
		else
		{
			ok = expected == actual;
		}
		if (ok == false)
		{
			throw new ScenarioException("期待: " + expected + " / 実際: " + actual);
		}
	}

	private static void ExpectSql(string expected, string sql)
	{
		//¶ 2026/12/04 CC アプリとは別の接続で読むので、書き込みが見えるまで少し遅れることがある。合うまで、しばらく読み直す
		string actual = null;
		for (int i = 0; i < 20; i++)
		{
			actual = Scalar(sql);
			if (actual == expected)
			{
				return;
			}
			Thread.Sleep(500);
		}
		throw new ScenarioException("期待: " + expected + " / 実際: " + actual);
	}

	private static OleDbConnection OpenDb()
	{
		string password = (string)AppType("AppConst").GetField("AppDBPassword", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
		string db = Path.Combine(Directory.GetCurrentDirectory(), "Data.db");
		OleDbConnection cn = new OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + db + ";Jet OLEDB:Database Password=" + password);
		cn.Open();
		return cn;
	}

	private static int Execute(string sql)
	{
		using (OleDbConnection cn = OpenDb())
		{
			using (OleDbCommand cmd = cn.CreateCommand())
			{
				cmd.CommandText = sql;
				return cmd.ExecuteNonQuery();
			}
		}
	}

	#region メンバーの値と、表の読み取り

	/// <summary>
	/// 対象の画面から、ピリオド区切りの道筋（フィールド名・プロパティ名）をたどって、値を取り出す。
	/// </summary>
	private static object ResolvePath(string path)
	{
		Form form = Current();
		object value = null;
		Ui(form, delegate ()
		{
			object target = form;
			foreach (string name in path.Split('.'))
			{
				if (target == null)
				{
					throw new ScenarioException(path + " の途中（" + name + " の手前）が null です。");
				}
				target = Member(target, name);
			}
			value = target;
		});
		return value;
	}

	private static string ReadPath(string path)
	{
		return Format(ResolvePath(path));
	}

	private static string Format(object value)
	{
		if (value == null || value == DBNull.Value)
		{
			return "";
		}
		if (value is DateTime)
		{
			DateTime dt = (DateTime)value;
			return dt.TimeOfDay == TimeSpan.Zero ? dt.ToString("yyyy/MM/dd") : dt.ToString("yyyy/MM/dd HH:mm:ss");
		}
		if (value is decimal)
		{
			return ((decimal)value).ToString("0.####");
		}
		if (value is double)
		{
			return ((double)value).ToString("0.####");
		}
		if (value is bool)
		{
			return (bool)value ? "true" : "false";
		}
		return Convert.ToString(value);
	}

	/// <summary>道筋の先（DataTable・DataView・DBView）を、表にして返す。</summary>
	private static System.Data.DataTable ReadTable(string path)
	{
		object value = ResolvePath(path);
		System.Data.DataTable table = null;
		Ui(Current(), delegate ()
		{
			if (value is System.Data.DataTable)
			{
				table = ((System.Data.DataTable)value).Copy();
			}
			else if (value is System.Data.DataView)
			{
				table = ((System.Data.DataView)value).ToTable();
			}
			else if (value != null)
			{
				//¶ 2026/12/04 CC comset の DBView は、絞り込んだ結果を ToTable() で返す
				MethodInfo toTable = value.GetType().GetMethod("ToTable", Type.EmptyTypes);
				if (toTable != null)
				{
					table = (System.Data.DataTable)toTable.Invoke(value, null);
				}
			}
		});
		if (table == null)
		{
			throw new ScenarioException("表として読めません: " + path);
		}
		return table;
	}

	private static void ExpectTableContains(string path, string text, bool expected)
	{
		System.Data.DataTable table = ReadTable(path);
		bool found = false;
		foreach (System.Data.DataRow row in table.Rows)
		{
			foreach (object cell in row.ItemArray)
			{
				if (Format(cell).IndexOf(text, StringComparison.Ordinal) >= 0)
				{
					found = true;
					break;
				}
			}
			if (found == true)
			{
				break;
			}
		}
		if (found != expected)
		{
			throw new ScenarioException(expected ? "表に「" + text + "」がありません（" + table.Rows.Count + " 行）。" : "表に「" + text + "」があります。");
		}
	}

	private static void ShowTable(string path)
	{
		System.Data.DataTable table = ReadTable(path);
		StringBuilder sb = new StringBuilder();
		foreach (System.Data.DataColumn col in table.Columns)
		{
			sb.Append(col.ColumnName).Append('\t');
		}
		Write("    " + sb.ToString().TrimEnd('\t'));
		for (int i = 0; i < table.Rows.Count && i < 50; i++)
		{
			sb.Length = 0;
			foreach (object cell in table.Rows[i].ItemArray)
			{
				sb.Append(Format(cell)).Append('\t');
			}
			Write("    " + sb.ToString().TrimEnd('\t'));
		}
		Write("    （" + table.Rows.Count + " 行）");
	}

	#endregion

	#region OS 標準のファイル ダイアログ

	private delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);

	[DllImport("user32.dll")]
	private static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
	[DllImport("user32.dll")]
	private static extern bool EnumChildWindows(IntPtr parent, EnumProc proc, IntPtr lParam);
	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(IntPtr hWnd, StringBuilder name, int max);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);
	[DllImport("user32.dll")]
	private static extern bool IsWindowVisible(IntPtr hWnd);
	[DllImport("user32.dll")]
	private static extern bool IsWindow(IntPtr hWnd);
	[DllImport("user32.dll")]
	private static extern IntPtr GetParent(IntPtr hWnd);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
	[DllImport("user32.dll")]
	private static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private static string ClassOf(IntPtr hWnd)
	{
		StringBuilder sb = new StringBuilder(256);
		GetClassName(hWnd, sb, sb.Capacity);
		return sb.ToString();
	}

	private static string CaptionOf(IntPtr hWnd)
	{
		StringBuilder sb = new StringBuilder(512);
		GetWindowText(hWnd, sb, sb.Capacity);
		return sb.ToString();
	}

	/// <summary>
	/// このプロセスが表示しているツール チップ（クラス名が tooltips_class32 で始まるウィンドウ）の文字列を集めて、
	/// その中に <paramref name="text"/> を含むものがあることを確かめる。
	/// </summary>
	private static string ExpectToolTip(string text)
	{
		//¶ 2026/12/04 CC エラー表示は、OS のツール チップではなく、comset の SToolTip（小さな画面 SToolTipPopup を出す）。
		//¶ 2026/12/04 CC 画面の appToolTip（AppToolTip）→ toolTip（SToolTip）→ _popup とたどって、表示中の見出しと本文を読む
		Form form = Current();
		string shown = null;

		for (int i = 0; i < 30; i++)
		{
			shown = null;
			Ui(form, delegate ()
			{
				//¶ 2026/12/31 CC 日付の欄の知らせ（appDateToolTip）も見る。2 つ出ているときは、両方をつなげる（QA-003）
				shown = ToolTipText(form);
			});

			if (shown != null && shown.IndexOf(text, StringComparison.Ordinal) >= 0)
			{
				return "表示: " + shown;
			}
			Thread.Sleep(100);
		}

		throw new ScenarioException("エラー表示に「" + text + "」がありません。表示中: " + (shown ?? "なし"));
	}

	//¶ 2026/12/31 CC 追加（QA-003）
	/// <summary>
	/// 画面が出している入力エラーの表示（SToolTipPopup）を集める。画面の知らせ（appToolTip）と、日付の欄の知らせ（appDateToolTip）の 2 つがある。
	/// 画面のスレッドで呼ぶこと。
	/// </summary>
	private static List<Form> ToolTipPopups(Form form)
	{
		List<Form> popups = new List<Form>();
		foreach (string name in new string[] { "appToolTip", "appDateToolTip" })
		{
			object app = FieldOrNull(form, name);
			object tip = (app != null) ? Field(app, "toolTip") : null;
			Form popup = (tip != null) ? Field(tip, "_popup") as Form : null;
			if (popup != null && popup.IsDisposed == false && popup.Visible == true)
			{
				popups.Add(popup);
			}
		}
		return popups;
	}

	/// <summary>出ている入力エラーの表示の、見出しと本文。2 つ出ていれば「 ／ 」でつなげる。出ていなければ null。画面のスレッドで呼ぶこと。</summary>
	private static string ToolTipText(Form form)
	{
		string shown = null;
		foreach (Form popup in ToolTipPopups(form))
		{
			shown = (shown != null ? shown + " ／ " : "") + "[" + Convert.ToString(Field(popup, "_caption")) + "] " + Convert.ToString(Field(popup, "_text"));
		}
		return shown;
	}

	/// <summary>このプロセスが出している、OS 標準のダイアログ（クラス #32770）を探す。無ければ IntPtr.Zero。</summary>
	private static IntPtr FindDialog()
	{
		uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
		IntPtr found = IntPtr.Zero;
		EnumWindows(delegate (IntPtr hWnd, IntPtr lParam)
		{
			uint pid;
			GetWindowThreadProcessId(hWnd, out pid);
			if (pid == me && IsWindowVisible(hWnd) == true && ClassOf(hWnd) == "#32770")
			{
				found = hWnd;
				return false;
			}
			return true;
		}, IntPtr.Zero);
		return found;
	}

	/// <summary>
	/// 「名前を付けて保存」「開く」のダイアログに、ファイル名を入れて確定する（cancel なら取り消す）。
	/// キー入力は送らず、ダイアログの入力欄とボタンへ、メッセージを直接送る。
	/// </summary>
	private static string AnswerFileDialog(string arg)
	{
		IntPtr dialog = IntPtr.Zero;
		for (int i = 0; i < 150 && dialog == IntPtr.Zero; i++)
		{
			ThrowAsyncError();
			dialog = FindDialog();
			if (dialog == IntPtr.Zero)
			{
				Thread.Sleep(100);
			}
		}
		if (dialog == IntPtr.Zero)
		{
			throw new ScenarioException("ファイルのダイアログが出ませんでした。");
		}
		string caption = CaptionOf(dialog);
		Thread.Sleep(500);

		const int WM_SETTEXT = 0x000C;
		const int WM_COMMAND = 0x0111;

		if (arg == "cancel")
		{
			PostMessage(dialog, WM_COMMAND, (IntPtr)2 /* IDCANCEL */, IntPtr.Zero);
		}
		else
		{
			string path = Path.GetFullPath(arg);
			Directory.CreateDirectory(Path.GetDirectoryName(path));

			//¶ 2026/12/04 CC ファイル名の入力欄は、コンボ ボックスの中の Edit。アドレス バーの Edit（親の親が ComboBoxEx32 ではない側）と区別する
			IntPtr edit = IntPtr.Zero;
			IntPtr fallback = IntPtr.Zero;
			EnumChildWindows(dialog, delegate (IntPtr hWnd, IntPtr lParam)
			{
				if (ClassOf(hWnd) == "Edit" && IsWindowVisible(hWnd) == true)
				{
					IntPtr parent = GetParent(hWnd);
					if (ClassOf(parent) == "ComboBox")
					{
						if (ClassOf(GetParent(parent)) == "ComboBoxEx32")
						{
							if (fallback == IntPtr.Zero)
							{
								fallback = hWnd;
							}
						}
						else if (edit == IntPtr.Zero)
						{
							edit = hWnd;
						}
					}
				}
				return true;
			}, IntPtr.Zero);
			if (edit == IntPtr.Zero)
			{
				edit = fallback;
			}
			if (edit == IntPtr.Zero)
			{
				throw new ScenarioException("ダイアログ「" + caption + "」に、ファイル名の入力欄が見つかりません。");
			}

			SendMessage(edit, WM_SETTEXT, IntPtr.Zero, path);
			Thread.Sleep(300);
			PostMessage(dialog, WM_COMMAND, (IntPtr)1 /* IDOK */, IntPtr.Zero);
		}

		for (int i = 0; i < 100; i++)
		{
			if (IsWindow(dialog) == false || IsWindowVisible(dialog) == false)
			{
				Thread.Sleep(300);
				return "ダイアログ: " + caption;
			}
			Thread.Sleep(100);
		}
		//¶ 2026/12/04 CC 閉じないのは、上書きの確認などが出ているとき。残したままだと後ろが止まるので、取り消してから失敗にする
		PostMessage(dialog, WM_COMMAND, (IntPtr)2 /* IDCANCEL */, IntPtr.Zero);
		throw new ScenarioException("ダイアログ「" + caption + "」が閉じませんでした（上書きの確認などが出ている可能性があります）。");
	}

	#endregion

	#region モンキー

	//¶ 2026/12/08 CC でたらめな操作で、例外・固まり・データの不整合を探す（Test/cases/M_モンキー.md）。
	// 合否は「例外（画面の処理の中の例外、処理されない例外のダイアログ）が起きない」「画面が応答しなくならない」だけで決める。
	// DB の不整合は、終わった後に check-db で調べる。

	//¶ 2026/12/08 CC メイン画面のメニューで、押さないもの（データ復旧: DB を置き換える、遠隔サポート: 外部のプログラムを起動する、
	// ログアウト: ログイン画面に戻る、旧データ移行: DB を作り直す、宛名ラベル: 仕様が確定するまで検証の対象外）
	private static readonly string[] MonkeyExcluded = { "btnDataRestore", "btnRemoteSupport", "btnLogout", "btnMasterKyuDataIko", "btnRepAtenaLabel" };

	//¶ 2026/12/08 CC 画面が応答しなくなったと見なすまでの時間（ミリ秒）
	private const int MonkeyHangTimeout = 30000;

	//¶ 2026/12/08 CC 入力欄に入れる文字列の部品（M-03）。1～3 個をつないで使う
	private static readonly string[] MonkeyFragments =
	{
		"", "a", "ｱｲｳ", "あいう", "見本　太郎", "  前後の空白  ", "髙﨑", "𠮷野家", "😀", "１２３４５", "０",
		"-1", "-99999999", "99999999999999999999", "0.5", "1,000", "1e5",
		"'", "\"", "%", "*", "[", "]", "_", "' OR '1'='1", "--", ";", "\\", "/", "<>", "&", "|", "~", "`",
		"\t", "\r\n", "\u0001", "\u001F",
		"2026/02/30", "0000/00/00", "9999/12/31", "R08.12.08", "H31/05/01", "2026-12-08",
		"0466-00-0000", "251-0000", "abc@example.jp",
	};

	[DllImport("user32.dll")]
	private static extern uint GetGuiResources(IntPtr hProcess, uint flags);

	//¶ 2026/12/08 CC 文字（WM_CHAR）は Unicode 版で送る。SendKeyMessage は ANSI 版（SendMessageA）になり、全角の文字が下位 1 バイトに化ける（あ → B）
	[DllImport("user32.dll", EntryPoint = "SendMessageW")]
	private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private static string Monkey(string arg)
	{
		string[] p = arg.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
		if (p.Length < 3)
		{
			throw new ScenarioException("monkey <種> <手数> <open|fkey|input|burst> と書いてください。");
		}
		int seed = int.Parse(p[0]);
		int steps = int.Parse(p[1]);
		string mode = p[2];
		if (mode != "open" && mode != "fkey" && mode != "input" && mode != "burst")
		{
			throw new ScenarioException("モードは open・fkey・input・burst のどれかです: " + mode);
		}

		Random rnd = new Random(seed);
		string name = "monkey-" + mode + "-" + seed;
		Queue<string> recent = new Queue<string>();
		Dictionary<string, int> counts = new Dictionary<string, int>();

		using (StreamWriter mlog = new StreamWriter(Path.Combine(_outDir, name + ".log"), false, new UTF8Encoding(false)))
		using (StreamWriter rlog = new StreamWriter(Path.Combine(_outDir, name + "-res.log"), false, new UTF8Encoding(false)))
		{
			mlog.AutoFlush = true;
			rlog.AutoFlush = true;
			mlog.WriteLine("# monkey 種 " + seed + "、" + steps + " 手、モード " + mode);
			rlog.WriteLine("# 手\tUSER\tGDI\tハンドル\tPrivateBytes(KB)\tマネージド(KB、GC 後)");
			WriteResource(rlog, 0);

			for (int step = 1; step <= steps; step++)
			{
				string action;
				try
				{
					action = MonkeyStep(rnd, mode);
					ThrowAsyncError();
				}
				catch (Exception)
				{
					//¶ 2026/12/08 CC 失敗したときは、直前の 20 手を結果に残す（同じ種で再現するときの手がかり）
					Write("--- monkey 種 " + seed + " の " + step + " 手目で失敗。直前の手 ---");
					foreach (string r in recent)
					{
						Write("  " + r);
					}
					throw;
				}

				string line = step + "\t" + action;
				mlog.WriteLine(line);
				recent.Enqueue(line);
				if (recent.Count > 20)
				{
					recent.Dequeue();
				}
				string kind = action.Split(':')[0];
				counts[kind] = (counts.ContainsKey(kind) ? counts[kind] : 0) + 1;

				if (step % 50 == 0)
				{
					WriteResource(rlog, step);
				}
			}

			MonkeyReturnToMain(rnd, mlog);
			WriteResource(rlog, steps);
		}

		StringBuilder sb = new StringBuilder();
		foreach (KeyValuePair<string, int> kv in counts)
		{
			sb.Append(sb.Length > 0 ? "、" : "").Append(kv.Key).Append(" ").Append(kv.Value);
		}
		return "種 " + seed + "、" + steps + " 手（" + sb + "）。記録: " + name + ".log";
	}

	/// <summary>手前の画面を見て、1 手だけ操作する。行った操作の説明（「種類: 中身」）を返す。</summary>
	private static string MonkeyStep(Random rnd, string mode)
	{
		IntPtr dialog = FindDialog();
		if (dialog != IntPtr.Zero)
		{
			return CloseOsDialog(dialog);
		}

		Form top = MonkeySettle();
		if (top == null)
		{
			// 待っている間に OS のダイアログが出た。次の手で閉じる
			return "待つ: OS のダイアログが出た";
		}
		_current = top;
		string type = top.GetType().Name;

		if (type == "ThreadExceptionDialog")
		{
			throw new ScenarioException("処理されない例外のダイアログが出ました: " + AllText(top));
		}
		if (type == "FormLogin2")
		{
			throw new ScenarioException("ログイン画面に戻りました（ログアウトは押さないはず）。");
		}
		if (type == "SMsgBox")
		{
			return MonkeyAnswer(rnd, top, false);
		}
		if (type == "FormMain2")
		{
			return MonkeyMenu(rnd, top);
		}

		List<Keys> keys = EnabledKeys(top);
		int dice = rnd.Next(100);
		switch (mode)
		{
			case "open":
				// 開いた画面は、なるべく閉じる（開閉を繰り返す）
				if (dice < 55)
				{
					return keys.Contains(Keys.F12) ? MonkeyKey(top, Keys.F12) : MonkeyClose(top);
				}
				if (dice < 80)
				{
					return MonkeyClose(top);
				}
				return MonkeyRandomKey(rnd, top, keys);

			case "fkey":
				if (dice < 85)
				{
					return MonkeyRandomKey(rnd, top, keys);
				}
				return MonkeyClose(top);

			case "input":
				if (dice < 55)
				{
					return MonkeyType(rnd, top) ?? MonkeyRandomKey(rnd, top, keys);
				}
				if (dice < 65)
				{
					return MonkeyChoose(rnd, top) ?? MonkeyRandomKey(rnd, top, keys);
				}
				if (dice < 80 && keys.Contains(Keys.F11))
				{
					return MonkeyKey(top, Keys.F11);
				}
				if (dice < 92)
				{
					return MonkeyRandomKey(rnd, top, keys);
				}
				return MonkeyClose(top);

			default: // burst
				if (dice < 70 && keys.Count > 0)
				{
					return MonkeyBurst(rnd, top, keys[rnd.Next(keys.Count)]);
				}
				if (dice < 90)
				{
					return MonkeyRandomKey(rnd, top, keys);
				}
				return MonkeyClose(top);
		}
	}

	/// <summary>
	/// いちばん手前の画面が落ち着く（同じ画面のまま、画面のスレッドが応答する）まで待って、その画面を返す。
	/// 待っている間に OS のダイアログが出たら null。応答しないまま <see cref="MonkeyHangTimeout"/> を過ぎたら失敗にする。
	/// </summary>
	private static Form MonkeySettle()
	{
		System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
		while (sw.ElapsedMilliseconds < MonkeyHangTimeout)
		{
			ThrowAsyncError();
			if (FindDialog() != IntPtr.Zero)
			{
				return null;
			}

			Form top = Top();
			if (top == null)
			{
				Thread.Sleep(100);
				continue;
			}

			IAsyncResult ar;
			try
			{
				ar = top.BeginInvoke((Action)delegate () { });
			}
			catch (Exception)
			{
				// 調べている間に閉じた
				Thread.Sleep(100);
				continue;
			}
			int left = (int)Math.Max(1, MonkeyHangTimeout - sw.ElapsedMilliseconds);
			if (ar.AsyncWaitHandle.WaitOne(left) == false)
			{
				break;
			}

			Thread.Sleep(150);
			if (Top() == top && FindDialog() == IntPtr.Zero)
			{
				return top;
			}
		}

		if (FindDialog() != IntPtr.Zero)
		{
			return null;
		}
		Form now = Top();
		throw new ScenarioException("画面が " + (MonkeyHangTimeout / 1000) + " 秒たっても落ち着きません（応答なし、または開閉を繰り返している）。いちばん手前の画面: " + (now != null ? now.GetType().Name : "なし"));
	}

	/// <summary>OS のダイアログ（保存・開く・印刷など）を、取り消して閉じる。</summary>
	private static string CloseOsDialog(IntPtr dialog)
	{
		const int WM_COMMAND = 0x0111;
		const int WM_CLOSE = 0x0010;

		const int WM_SETTEXT = 0x000C;

		string caption = CaptionOf(dialog);
		//¶ 2026/12/08 CC 出たばかりのダイアログは準備の途中なので、少し待ってから操作する（filedialog 命令と同じく 0.5 秒以上）
		Thread.Sleep(800);

		//¶ 2026/12/08 CC 保存のダイアログは、既定でデスクトップを開く（AppBankFile など）。万一「保存」で確定されても利用者のファイルを上書きしないよう、
		// 先にファイル名の欄を作業フォルダーの中のパスにしておく（M-03 の初回の実行で、取り消しの後に上書きの確認が出たため）
		IntPtr edit = FileNameEdit(dialog);
		if (edit != IntPtr.Zero)
		{
			string safe = Path.Combine(Directory.GetCurrentDirectory(), "out\\monkey\\monkey.txt");
			Directory.CreateDirectory(Path.GetDirectoryName(safe));
			SendMessage(edit, WM_SETTEXT, IntPtr.Zero, safe);
			Thread.Sleep(200);
		}

		//¶ 2026/12/08 CC 取り消し → いいえ（「キャンセル」の無い確認。上書きの確認では、上書きしない側）→ 閉じる、の順に試す
		int[] commands = { 2 /* IDCANCEL */, 7 /* IDNO */ };
		string[] names = { "取り消し", "いいえ" };
		for (int c = 0; c < commands.Length; c++)
		{
			PostMessage(dialog, WM_COMMAND, (IntPtr)commands[c], IntPtr.Zero);
			for (int i = 0; i < 30; i++)
			{
				if (IsWindow(dialog) == false || IsWindowVisible(dialog) == false)
				{
					Thread.Sleep(300);
					return "OS ダイアログ: " + names[c] + "「" + caption + "」";
				}
				Thread.Sleep(100);
			}
		}
		PostMessage(dialog, WM_CLOSE, IntPtr.Zero, IntPtr.Zero);
		Thread.Sleep(500);
		if (IsWindow(dialog) == true && IsWindowVisible(dialog) == true)
		{
			throw new ScenarioException("OS のダイアログ「" + caption + "」が閉じません。");
		}
		return "OS ダイアログ: 閉じる「" + caption + "」";
	}

	/// <summary>保存・開くのダイアログの、ファイル名の入力欄（AnswerFileDialog と同じ探し方）。無ければ IntPtr.Zero。</summary>
	private static IntPtr FileNameEdit(IntPtr dialog)
	{
		IntPtr edit = IntPtr.Zero;
		EnumChildWindows(dialog, delegate (IntPtr hWnd, IntPtr lParam)
		{
			if (ClassOf(hWnd) == "Edit" && IsWindowVisible(hWnd) == true)
			{
				IntPtr parent = GetParent(hWnd);
				if (ClassOf(parent) == "ComboBox" && ClassOf(GetParent(parent)) != "ComboBoxEx32" && edit == IntPtr.Zero)
				{
					edit = hWnd;
				}
			}
			return true;
		}, IntPtr.Zero);
		return edit;
	}

	/// <summary>メッセージに答える。終了の確認には、必ず「いいえ」で答える。<paramref name="leaving"/> は、メイン画面へ戻る途中（「はい」を選ぶ）。</summary>
	private static string MonkeyAnswer(Random rnd, Form box, bool leaving)
	{
		string text = MsgBoxText(box);
		List<Control> buttons = new List<Control>();
		Ui(box, delegate () { CollectButtons(box, buttons); });

		Control chosen = null;
		string label;
		if (text.IndexOf("アプリケーションを終了します", StringComparison.Ordinal) >= 0)
		{
			Ui(box, delegate () { chosen = FindButton(box, DialogResult.No); });
		}
		else if (leaving == true)
		{
			foreach (DialogResult want in new DialogResult[] { DialogResult.Yes, DialogResult.OK, DialogResult.No, DialogResult.Cancel })
			{
				Ui(box, delegate () { chosen = FindButton(box, want); });
				if (chosen != null)
				{
					break;
				}
			}
		}
		else if (buttons.Count == 0 || rnd.Next(100) < 15)
		{
			// 右上の ×（ボタンを押さずに閉じる）
			Post(box, delegate () { box.Close(); });
			return "メッセージ: × " + text;
		}
		else
		{
			chosen = buttons[rnd.Next(buttons.Count)];
		}

		if (chosen == null)
		{
			Post(box, delegate () { box.Close(); });
			return "メッセージ: × " + text;
		}
		label = Convert.ToString(chosen.Tag);
		Control target = chosen;
		MethodInfo onClick = FindMethod(target.GetType(), "OnClick");
		Post(box, delegate () { onClick.Invoke(target, new object[] { EventArgs.Empty }); });
		return "メッセージ: " + label + " " + text;
	}

	private static void CollectButtons(Control parent, List<Control> list)
	{
		foreach (Control child in parent.Controls)
		{
			if (child.Tag is DialogResult && child.Visible == true && child.Enabled == true)
			{
				list.Add(child);
			}
			CollectButtons(child, list);
		}
	}

	/// <summary>メイン画面で、メニューのボタン（左の分類と、右のボタン）を 1 つ押す。</summary>
	private static string MonkeyMenu(Random rnd, Form main)
	{
		List<Control> list = new List<Control>();
		Ui(main, delegate ()
		{
			foreach (FieldInfo f in main.GetType().GetFields(Declared))
			{
				if ((f.Name.StartsWith("btn") == false && f.Name.StartsWith("nav") == false) || Array.IndexOf(MonkeyExcluded, f.Name) >= 0)
				{
					continue;
				}
				Control c = f.GetValue(main) as Control;
				if (c != null && c.Visible == true && c.Enabled == true)
				{
					list.Add(c);
				}
			}
		});
		if (list.Count == 0)
		{
			throw new ScenarioException("メイン画面に、押せるメニューがありません。");
		}

		Control ctl = list[rnd.Next(list.Count)];
		InvokeClick(main, ctl);
		return "メニュー: " + ctl.Name;
	}

	private static void InvokeClick(Form form, Control ctl)
	{
		MethodInfo onClick = FindMethod(ctl.GetType(), "OnClick");
		Post(form, delegate ()
		{
			if (ctl.CanSelect == true)
			{
				ctl.Select();
			}
			onClick.Invoke(ctl, new object[] { EventArgs.Empty });
		});
	}

	/// <summary>画面のファンクション キーの帯で、いま押せるキー。帯の無い画面は空。</summary>
	private static List<Keys> EnabledKeys(Form form)
	{
		List<Keys> keys = new List<Keys>();
		object binder = FieldOrNull(form, "funcKeys");
		if (binder == null)
		{
			return keys;
		}
		object bar = FindProperty(binder.GetType(), "Bar").GetValue(binder, null);
		MethodInfo getButton = bar.GetType().GetMethod("GetButton");
		Ui(form, delegate ()
		{
			for (Keys k = Keys.F1; k <= Keys.F12; k++)
			{
				Control button = (Control)getButton.Invoke(bar, new object[] { k });
				if (button != null && button.Visible == true && button.Enabled == true)
				{
					keys.Add(k);
				}
			}
		});
		return keys;
	}

	private static string MonkeyKey(Form form, Keys key)
	{
		object binder = Field(form, "funcKeys");
		MethodInfo exec = binder.GetType().GetMethod("Exec", new Type[] { typeof(Keys) });
		Post(form, delegate () { exec.Invoke(binder, new object[] { key }); });
		return "キー: " + key + "（" + form.GetType().Name + "）";
	}

	private static string MonkeyRandomKey(Random rnd, Form form, List<Keys> keys)
	{
		if (keys.Count == 0)
		{
			return MonkeyClose(form);
		}
		return MonkeyKey(form, keys[rnd.Next(keys.Count)]);
	}

	/// <summary>右上の × で閉じる。</summary>
	private static string MonkeyClose(Form form)
	{
		Post(form, delegate () { form.Close(); });
		return "×: " + form.GetType().Name;
	}

	/// <summary>
	/// 同じキーを、間を空けずに続けて押す（M-05）。2 回目からは、そのとき手前にある画面で、押せる場合だけ押す
	/// （実際の連打も、手前の画面へ届くため）。
	/// </summary>
	private static string MonkeyBurst(Random rnd, Form form, Keys key)
	{
		int times = 2 + rnd.Next(4);
		int pressed = 0;
		for (int i = 0; i < times; i++)
		{
			Form top = (i == 0) ? form : Top();
			if (top == null || top.GetType().Name == "SMsgBox" || EnabledKeys(top).Contains(key) == false)
			{
				break;
			}
			object binder = FieldOrNull(top, "funcKeys");
			MethodInfo exec = binder.GetType().GetMethod("Exec", new Type[] { typeof(Keys) });
			top.BeginInvoke((Action)delegate ()
			{
				try
				{
					exec.Invoke(binder, new object[] { key });
				}
				catch (Exception ex)
				{
					_asyncError = ex;
				}
			});
			pressed++;
			Thread.Sleep(50);
		}
		Thread.Sleep(300);
		return "連打: " + key + " × " + pressed + "（" + form.GetType().Name + "）";
	}

	/// <summary>
	/// 入力欄を 1 つ選び、でたらめな文字列を 1 文字ずつ入れる（M-03）。入力欄が無ければ null。
	/// 実際のキー入力と同じく WM_CHAR で送るので、入力の制限（文字の種類・桁）が効く。
	/// </summary>
	private static string MonkeyType(Random rnd, Form form)
	{
		List<Control> inputs = new List<Control>();
		Ui(form, delegate () { CollectInputs(form, inputs, false); });
		if (inputs.Count == 0)
		{
			return null;
		}

		Control ctl = inputs[rnd.Next(inputs.Count)];
		StringBuilder sb = new StringBuilder();
		int parts = 1 + rnd.Next(3);
		for (int i = 0; i < parts; i++)
		{
			sb.Append(MonkeyFragments[rnd.Next(MonkeyFragments.Length)]);
		}
		//¶ 2026/12/08 CC ときどき長い文字列（桁の上限を超える）にする
		if (rnd.Next(10) == 0)
		{
			string unit = sb.Length > 0 ? sb.ToString() : "長";
			while (sb.Length < 300)
			{
				sb.Append(unit);
			}
		}
		string text = sb.ToString();

		const int WM_CHAR = 0x0102;
		string result = null;
		Ui(form, delegate ()
		{
			if (ctl.IsDisposed == true || ctl.Visible == false || ctl.Enabled == false)
			{
				return;
			}
			ctl.Select();
			((TextBoxBase)ctl).SelectAll();
			// 全選択の上から入れる（空なら BackSpace で消す）
			if (text.Length == 0)
			{
				SendMessageW(ctl.Handle, WM_CHAR, (IntPtr)8, (IntPtr)1);
			}
			foreach (char c in text)
			{
				if (ctl.IsDisposed == true)
				{
					break;
				}
				SendMessageW(ctl.Handle, WM_CHAR, (IntPtr)c, (IntPtr)1);
			}
			result = ctl.IsDisposed ? "（入力中に閉じた）" : ((TextBoxBase)ctl).Text;
		});
		return "入力: " + PathOf(ctl) + " ← " + Escape(text) + " → " + Escape(result ?? "（入れられなかった）");
	}

	/// <summary>コンボ・チェック・ラジオを 1 つ選んで、でたらめに変える。無ければ null。</summary>
	private static string MonkeyChoose(Random rnd, Form form)
	{
		List<Control> inputs = new List<Control>();
		Ui(form, delegate () { CollectInputs(form, inputs, true); });
		if (inputs.Count == 0)
		{
			return null;
		}

		Control ctl = inputs[rnd.Next(inputs.Count)];
		string done = null;
		int pick = rnd.Next(1000);
		Ui(form, delegate ()
		{
			if (ctl.IsDisposed == true || ctl.Visible == false || ctl.Enabled == false)
			{
				return;
			}
			ctl.Select();
			ComboBox combo = ctl as ComboBox;
			if (combo != null)
			{
				int index = combo.Items.Count == 0 ? -1 : pick % (combo.Items.Count + 1) - 1;
				combo.SelectedIndex = index;
				done = "選ぶ " + index;
			}
			else
			{
				// チェック・ラジオは、実際のクリックと同じ処理
				FindMethod(ctl.GetType(), "OnClick").Invoke(ctl, new object[] { EventArgs.Empty });
				done = "クリック";
			}
		});
		return "選択: " + PathOf(ctl) + " " + (done ?? "（できなかった）");
	}

	/// <summary>表示されていて、使える入力欄を集める。<paramref name="choices"/> が true ならコンボ・チェック・ラジオ、false なら文字の入力欄。画面のスレッドで呼ぶ。</summary>
	private static void CollectInputs(Control parent, List<Control> list, bool choices)
	{
		foreach (Control child in parent.Controls)
		{
			if (child.Visible == false || child.Enabled == false)
			{
				continue;
			}
			if (choices == true)
			{
				if (child is ComboBox || child is CheckBox || child is RadioButton)
				{
					list.Add(child);
					continue;
				}
			}
			else
			{
				TextBoxBase box = child as TextBoxBase;
				if (box != null)
				{
					if (box.ReadOnly == false)
					{
						list.Add(child);
					}
					continue;
				}
			}
			CollectInputs(child, list, choices);
		}
	}

	/// <summary>メイン画面へ戻る（開いている画面を閉じ、メッセージには「はい」側で答える）。</summary>
	private static void MonkeyReturnToMain(Random rnd, StreamWriter mlog)
	{
		for (int i = 0; i < 60; i++)
		{
			IntPtr dialog = FindDialog();
			if (dialog != IntPtr.Zero)
			{
				mlog.WriteLine("後始末\t" + CloseOsDialog(dialog));
				continue;
			}
			Form top = MonkeySettle();
			if (top == null)
			{
				continue;
			}
			ThrowAsyncError();
			string type = top.GetType().Name;
			if (type == "FormMain2")
			{
				_current = top;
				return;
			}
			if (type == "ThreadExceptionDialog")
			{
				throw new ScenarioException("処理されない例外のダイアログが出ました: " + AllText(top));
			}
			if (type == "SMsgBox")
			{
				mlog.WriteLine("後始末\t" + MonkeyAnswer(rnd, top, true));
				continue;
			}
			//¶ 2026/12/08 CC × で閉じない画面（入力エラーで留まるなど）は、F12 も試す
			List<Keys> keys = EnabledKeys(top);
			mlog.WriteLine("後始末\t" + ((i % 2 == 1 && keys.Contains(Keys.F12)) ? MonkeyKey(top, Keys.F12) : MonkeyClose(top)));
		}
		throw new ScenarioException("メイン画面に戻れませんでした。いちばん手前の画面: " + (Top() != null ? Top().GetType().Name : "なし"));
	}

	/// <summary>USER・GDI のハンドル数、プロセスのハンドル数、メモリーを記録する。</summary>
	private static void WriteResource(StreamWriter rlog, int step)
	{
		using (System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess())
		{
			uint user = GetGuiResources(me.Handle, 1);
			uint gdi = GetGuiResources(me.Handle, 0);
			long managed = GC.GetTotalMemory(true) / 1024;
			me.Refresh();
			rlog.WriteLine(step + "\t" + user + "\t" + gdi + "\t" + me.HandleCount + "\t" + (me.PrivateMemorySize64 / 1024) + "\t" + managed);
		}
	}

	/// <summary>画面の中の文字（処理されない例外のダイアログの詳細など）を、まとめて返す。</summary>
	private static string AllText(Form form)
	{
		StringBuilder sb = new StringBuilder();
		Ui(form, delegate () { AppendText(form, sb); });
		return sb.Length > 4000 ? sb.ToString(0, 4000) : sb.ToString();
	}

	private static void AppendText(Control parent, StringBuilder sb)
	{
		foreach (Control child in parent.Controls)
		{
			if ((child is TextBoxBase || child is Label) && string.IsNullOrEmpty(child.Text) == false)
			{
				sb.Append(child.Text).Append(Environment.NewLine);
			}
			AppendText(child, sb);
		}
	}

	/// <summary>コントロールの名前（名前の無い部品は、名前のある親までたどる）。</summary>
	private static string PathOf(Control ctl)
	{
		string path = "";
		for (Control c = ctl; c != null && (c is Form) == false; c = c.Parent)
		{
			if (string.IsNullOrEmpty(c.Name) == false)
			{
				return c.Name + path;
			}
			path = "/" + c.GetType().Name + path;
		}
		return path.TrimStart('/');
	}

	/// <summary>記録に書くため、制御文字を見える形にする。</summary>
	private static string Escape(string text)
	{
		StringBuilder sb = new StringBuilder();
		foreach (char c in text)
		{
			if (char.IsControl(c) == true)
			{
				sb.Append("\\x").Append(((int)c).ToString("X2"));
			}
			else
			{
				sb.Append(c);
			}
		}
		string s = sb.ToString();
		return "「" + (s.Length > 60 ? s.Substring(0, 60) + "…（" + text.Length + " 文字）" : s) + "」";
	}

	/// <summary>
	/// DB の検査（M_モンキー.md の「DB の不整合」）。ファイルの各行の SQL が 0 を返すこと。
	/// 1 つでも 0 以外があれば、全部の結果を出してから失敗にする。
	/// </summary>
	private static string CheckDb(string arg)
	{
		string path = Path.GetFullPath(arg);
		if (File.Exists(path) == false)
		{
			throw new ScenarioException("検査の SQL のファイルがありません: " + arg);
		}

		int total = 0;
		List<string> bad = new List<string>();
		List<string> kept = new List<string>();
		foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
		{
			string sql = raw.Trim();
			if (sql.Length == 0 || sql[0] == '#')
			{
				continue;
			}
			total++;

			//¶ 2026/12/08 CC 「増えない」で始まる行は、0 でなくてよい（テンプレートに最初からある行など）。最初の check-db の値より増えなければよい
			const string NotIncrease = "増えない ";
			if (sql.StartsWith(NotIncrease, StringComparison.Ordinal) == true)
			{
				sql = sql.Substring(NotIncrease.Length).Trim();
				long now = long.Parse(Scalar(sql));
				if (_checkBase.ContainsKey(sql) == false)
				{
					_checkBase[sql] = now;
				}
				if (now > _checkBase[sql])
				{
					bad.Add(now + "（最初は " + _checkBase[sql] + "）← " + sql);
				}
				else if (now > 0)
				{
					kept.Add(now.ToString());
				}
				continue;
			}

			string value = Scalar(sql);
			if (value != "0")
			{
				bad.Add(value + " ← " + sql);
			}
		}
		if (bad.Count > 0)
		{
			throw new ScenarioException("DB の検査で " + bad.Count + " 件 / " + total + " 件に不整合: " + string.Join(" ／ ", bad.ToArray()));
		}
		return "検査 " + total + " 件、問題なし" + (kept.Count > 0 ? "（「増えない」の検査で、最初からある行: " + string.Join("・", kept.ToArray()) + "）" : "");
	}

	//¶ 2026/12/08 CC 「増えない」の検査の、最初の値
	private static readonly Dictionary<string, long> _checkBase = new Dictionary<string, long>();

	#endregion

	private static string Scalar(string sql)
	{
		using (OleDbConnection cn = OpenDb())
		{
			using (OleDbCommand cmd = cn.CreateCommand())
			{
				cmd.CommandText = sql;
				object value = cmd.ExecuteScalar();
				//¶ 2026/12/04 CC 通貨型の 0 が「0.0000」になるので、画面の値と同じ形に揃える
				return Format(value);
			}
		}
	}

	#endregion

	#region 画面の操作

	/// <summary>いちばん手前の画面（最後に開いた、表示中の画面）を返す。無ければ null。</summary>
	private static Form Top()
	{
		for (int attempt = 0; attempt < 20; attempt++)
		{
			try
			{
				FormCollection forms = Application.OpenForms;
				Form[] list = new Form[forms.Count];
				((ICollection)forms).CopyTo(list, 0);
				for (int i = list.Length - 1; i >= 0; i--)
				{
					//¶ 2026/12/04 CC 入力エラーの表示（SToolTipPopup）も画面の 1 つとして数えられるので、飛ばす
					if (list[i] != null && list[i].IsDisposed == false && list[i].IsHandleCreated == true && list[i].Visible == true
						&& list[i].GetType().Name != "SToolTipPopup")
					{
						return list[i];
					}
				}
				return null;
			}
			catch (Exception)
			{
				// 一覧を見ている間に、画面が開閉された。見直す
				Thread.Sleep(50);
			}
		}
		return null;
	}

	/// <summary>
	/// いちばん手前の画面が、クラス名 <paramref name="typeName"/> の画面になって、落ち着くまで待つ。
	/// 待っている間に、予期しないメッセージ ボックスが出たら、その本文を付けて失敗にする。
	/// </summary>
	private static Form WaitTop(string typeName, int timeout)
	{
		int stable = 0;
		int msgbox = 0;
		Form last = null;

		for (int elapsed = 0; elapsed < timeout; elapsed += 100)
		{
			ThrowAsyncError();

			Form top = Top();
			if (top != null && top.GetType().Name == typeName)
			{
				stable = (top == last) ? stable + 1 : 1;
				last = top;
				if (stable >= 6)
				{
					//¶ 2026/12/04 CC 画面のスレッドが、たまっている処理（初回の表示など）を終えるのを待つ
					Ui(top, delegate () { });
					Thread.Sleep(200);
					if (Top() == top)
					{
						return top;
					}
					stable = 0;
				}
			}
			else
			{
				stable = 0;
				last = null;
				if (top != null && top.GetType().Name == "SMsgBox")
				{
					msgbox++;
					if (msgbox >= 10)
					{
						throw new ScenarioException("予期しないメッセージが出ています: " + MsgBoxText(top));
					}
				}
				else
				{
					msgbox = 0;
				}
			}
			Thread.Sleep(100);
		}

		Form now = Top();
		throw new ScenarioException("画面が開きませんでした: " + typeName + "（いちばん手前の画面: " + (now != null ? now.GetType().Name : "なし") + "）");
	}

	private static Form Current()
	{
		if (_current == null || _current.IsDisposed == true)
		{
			throw new ScenarioException("操作の対象の画面がありません（先に wait で画面を指定してください）。");
		}
		return _current;
	}

	private static Control ControlOf(string name)
	{
		Control ctl = Field(Current(), name) as Control;
		if (ctl == null)
		{
			throw new ScenarioException("コントロールではありません: " + name);
		}
		return ctl;
	}

	private static string TextOf(Form form)
	{
		string text = null;
		Ui(form, delegate () { text = form.Text; });
		return text;
	}

	private static string ReadText(Control ctl)
	{
		return Convert.ToString(FindProperty(ctl.GetType(), "Text").GetValue(ctl, null));
	}

	/// <summary>画面のスレッドで実行して、終わるまで待つ。</summary>
	private static void Ui(Form form, Action action)
	{
		form.Invoke(action);
	}

	/// <summary>
	/// 画面のスレッドに実行を頼んで、待たずに戻る（モーダルの画面やメッセージを開く操作は、閉じるまで戻らないため）。
	/// 中で起きた例外は覚えておき、次の命令の前に失敗として報告する。
	/// </summary>
	private static void Post(Form form, Action action)
	{
		form.BeginInvoke((Action)delegate ()
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				_asyncError = ex;
			}
		});
		Thread.Sleep(300);
	}

	private static void ThrowAsyncError()
	{
		Exception ex = _asyncError;
		if (ex != null)
		{
			_asyncError = null;
			throw new ApplicationException("画面の処理の中で例外が起きました: " + Unwrap(ex), ex);
		}
	}

	private static Exception Unwrap(Exception ex)
	{
		while (ex is TargetInvocationException && ex.InnerException != null)
		{
			ex = ex.InnerException;
		}
		return ex;
	}

	#endregion

	#region リフレクション

	//¶ 2026/12/04 CC 基底クラスの private なメンバーや、new で隠されたプロパティも見つけられるよう、クラスを 1 つずつさかのぼって探す

	private static object Field(object target, string name)
	{
		for (Type type = target.GetType(); type != null; type = type.BaseType)
		{
			FieldInfo field = type.GetField(name, Declared);
			if (field != null)
			{
				return field.GetValue(target);
			}
		}
		throw new ScenarioException(target.GetType().Name + " に、フィールド " + name + " がありません。");
	}

	//¶ 2026/12/08 CC フィールドが無ければ null（モンキーで、ファンクション キーの帯の無い画面を扱うため）
	private static object FieldOrNull(object target, string name)
	{
		for (Type type = target.GetType(); type != null; type = type.BaseType)
		{
			FieldInfo field = type.GetField(name, Declared);
			if (field != null)
			{
				return field.GetValue(target);
			}
		}
		return null;
	}

	private static object Member(object target, string name)
	{
		for (Type type = target.GetType(); type != null; type = type.BaseType)
		{
			FieldInfo field = type.GetField(name, Declared);
			if (field != null)
			{
				return field.GetValue(target);
			}
			PropertyInfo prop = type.GetProperty(name, Declared);
			if (prop != null)
			{
				return prop.GetValue(target, null);
			}
		}
		throw new ScenarioException(target.GetType().Name + " に、" + name + " がありません。");
	}

	private static PropertyInfo FindProperty(Type start, string name)
	{
		for (Type type = start; type != null; type = type.BaseType)
		{
			foreach (PropertyInfo prop in type.GetProperties(Declared))
			{
				if (prop.Name == name && prop.GetIndexParameters().Length == 0)
				{
					return prop;
				}
			}
		}
		throw new ScenarioException(start.Name + " に、プロパティ " + name + " がありません。");
	}

	private static MethodInfo FindMethod(Type start, string name)
	{
		for (Type type = start; type != null; type = type.BaseType)
		{
			foreach (MethodInfo method in type.GetMethods(Declared))
			{
				if (method.Name == name)
				{
					return method;
				}
			}
		}
		throw new ScenarioException(start.Name + " に、メソッド " + name + " がありません。");
	}

	/// <summary>FMKaiin.exe の中の型を、クラス名で探す。</summary>
	private static Type AppType(string name)
	{
		foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
		{
			if (asm.GetName().Name != "FMKaiin")
			{
				continue;
			}
			foreach (Type type in asm.GetTypes())
			{
				if (type.Name == name)
				{
					return type;
				}
			}
		}
		throw new ScenarioException("FMKaiin.exe に型がありません: " + name);
	}

	#endregion

	#region 画像の保存

	/// <summary>開いている画面を、奥から順に、すべて保存する（NG や時間切れのときの記録用）。</summary>
	private static void CaptureAll(string prefix)
	{
		FormCollection forms = Application.OpenForms;
		Form[] list = new Form[forms.Count];
		((ICollection)forms).CopyTo(list, 0);
		for (int i = 0; i < list.Length; i++)
		{
			if (list[i] != null && list[i].IsDisposed == false && list[i].IsHandleCreated == true && list[i].Visible == true)
			{
				Capture(list[i], prefix + "-" + i + "-" + list[i].GetType().Name);
			}
		}
	}

	/// <summary>画面を、タイトル バーと枠も含めて PNG に保存する。</summary>
	private static void Capture(Form form, string name)
	{
		IntPtr handle = IntPtr.Zero;
		//¶ 2026/12/04 CC 画面のスレッドがモーダルの処理で詰まっていても止まらないよう、ハンドルは待ち時間つきで取る
		IAsyncResult ar = form.BeginInvoke((Action)delegate ()
		{
			form.Refresh();
			handle = form.Handle;
		});
		ar.AsyncWaitHandle.WaitOne(3000);
		if (handle == IntPtr.Zero)
		{
			return;
		}
		Thread.Sleep(300);

		RECT window;
		GetWindowRect(handle, out window);

		//¶ 2026/12/04 CC ウィンドウの四角形には、目に見えない枠が含まれるので、見えている範囲だけを切り出す
		RECT frame;
		if (DwmGetWindowAttribute(handle, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out frame, Marshal.SizeOf(typeof(RECT))) != 0)
		{
			frame = window;
		}

		string path = Path.Combine(_outDir, name + ".png");
		using (Bitmap whole = new Bitmap(window.Right - window.Left, window.Bottom - window.Top, PixelFormat.Format32bppArgb))
		{
			using (Graphics g = Graphics.FromImage(whole))
			{
				IntPtr hdc = g.GetHdc();
				PrintWindow(handle, hdc, 2 /* PW_RENDERFULLCONTENT */);
				g.ReleaseHdc(hdc);
			}

			Rectangle visible = Rectangle.FromLTRB(frame.Left - window.Left, frame.Top - window.Top, frame.Right - window.Left, frame.Bottom - window.Top);
			visible.Intersect(new Rectangle(0, 0, whole.Width, whole.Height));
			//¶ 2026/12/07 CC 見えない枠は数ピクセル。それより大きく削ることになるときは、2 つの四角形の座標の単位が合っていない
			//（画面の拡大率が 100% でないときに起きる）ので、切り出さずに全体を保存する
			if (visible.Width < whole.Width - 40 || visible.Height < whole.Height - 40)
			{
				visible = new Rectangle(0, 0, whole.Width, whole.Height);
			}
			using (Bitmap cropped = whole.Clone(visible, PixelFormat.Format24bppRgb))
			{
				cropped.Save(path, ImageFormat.Png);
			}
		}
	}

	#endregion

	/// <summary>命令と、その後ろの文字列に分ける。</summary>
	private static void Split(string line, out string head, out string rest)
	{
		line = (line ?? "").Trim();
		int pos = line.IndexOfAny(new char[] { ' ', '\t' });
		if (pos < 0)
		{
			head = line;
			rest = "";
		}
		else
		{
			head = line.Substring(0, pos);
			rest = line.Substring(pos + 1).Trim();
		}
	}
}

/// <summary>
/// [作成者 CC]
/// シナリオの期待と違った、またはシナリオの書き方が誤っているときの例外（スタック トレースを表示しない）。
/// </summary>
internal sealed class ScenarioException : Exception
{
	public ScenarioException(string message) : base(message)
	{
	}
}
