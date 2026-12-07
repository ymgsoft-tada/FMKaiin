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
					int row = int.Parse(b);
					//¶ 2026/12/04 CC 実際に行をクリックしたときと同じように、先に一覧へフォーカスを移す（入力欄からフォーカスが外れて、入力中の値が、それまでの行へ書き戻される）
					Ui(Current(), delegate ()
					{
						if (grid.CanSelect == true)
						{
							grid.Select();
						}
						FindProperty(grid.GetType(), "Row").SetValue(grid, row, null);
					});
				}
				return null;

			case "expect-file":
				// expect-file <パス> <exists|missing>   （パスは、作業フォルダーからの相対でよい）
				Split(arg, out a, out b);
				Expect(b, File.Exists(Path.GetFullPath(a)) ? "exists" : "missing");
				return null;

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
				object app = Field(form, "appToolTip");
				object tip = (app != null) ? Field(app, "toolTip") : null;
				Form popup = (tip != null) ? Field(tip, "_popup") as Form : null;
				if (popup != null && popup.IsDisposed == false && popup.Visible == true)
				{
					shown = "[" + Convert.ToString(Field(popup, "_caption")) + "] " + Convert.ToString(Field(popup, "_text"));
				}
			});

			if (shown != null && shown.IndexOf(text, StringComparison.Ordinal) >= 0)
			{
				return "表示: " + shown;
			}
			Thread.Sleep(100);
		}

		throw new ScenarioException("エラー表示に「" + text + "」がありません。表示中: " + (shown ?? "なし"));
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
