// マニュアル用の画面キャプチャを撮る（FMKaiin のプロジェクトには含めない。ビルドと実行は capture.sh）。
//
// 仕組み:
//   作業フォルダー（bin\Debug のコピーと、架空データを入れた Data.db）をカレント フォルダーにして実行する。
//   別の AppDomain で FMKaiin.exe をそのまま起動し（コントロールのライセンスと見た目を、実際のアプリと同じにするため）、
//   同じ AppDomain の中の別スレッドから、画面を操作して PNG に保存する。
//   画面の操作は、すべて画面のスレッドに頼んで行う（Control.Invoke）。FMKaiin の型は、名前で探して使う（参照しない）。
//
// 使い方:
//   ManualCapture.exe <PNG の保存先フォルダー>
//
// 注意:
//   FMKaiin.exe は二重起動できないので、アプリを実行している間は撮れない。
//   実行中は、アプリの画面が数秒ずつ表示される。その間は、キーボードとマウスに触れなくてよい（入力は送らない）。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

/// <summary>
/// [作成者 CC]
/// マニュアル用の画面キャプチャを撮るプログラム。
/// </summary>
internal static class ManualCapture
{
	//¶ 2026/12/04 CC ログインの画面例に使う、架空の担当者（make-demo-db.ps1 が入れる）
	private const string LoginCode = "1";
	private const string LoginPassword = "mihon";

	//¶ 2026/12/04 CC 全体の制限時間。確認のメッセージなどで止まったままにならないよう、過ぎたら終了する
	private const int TimeoutSeconds = 120;

	private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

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

	private static string _outDir;

	[STAThread]
	private static int Main(string[] args)
	{
		if (args.Length < 1)
		{
			Console.WriteLine("使い方: ManualCapture.exe <PNG の保存先フォルダー>");
			return 2;
		}

		string here = Directory.GetCurrentDirectory();
		string app = Path.Combine(here, "FMKaiin.exe");
		if (File.Exists(app) == false || File.Exists(Path.Combine(here, "Data.db")) == false)
		{
			Console.WriteLine("カレント フォルダーに FMKaiin.exe と Data.db がありません: " + here);
			return 2;
		}

		Directory.CreateDirectory(args[0]);

		//¶ 2026/12/04 CC FMKaiin.exe を「起動した実行ファイル」として動かすため、別の AppDomain で実行する
		AppDomainSetup setup = new AppDomainSetup();
		setup.ApplicationBase = here;
		setup.ConfigurationFile = app + ".config";
		AppDomain domain = AppDomain.CreateDomain("FMKaiin", null, setup);
		domain.SetData("outDir", Path.GetFullPath(args[0]));
		domain.DoCallBack(StartAutomation);
		domain.ExecuteAssembly(app);

		//¶ 2026/12/04 CC ここへ来るのは、撮り終える前にアプリが終了したとき（二重起動で終了した、など）
		Console.WriteLine("NG: 撮り終える前に FMKaiin.exe が終了しました（アプリを実行中のときは、終了してからやり直してください）。");
		return 1;
	}

	/// <summary>FMKaiin.exe と同じ AppDomain で、画面を操作するスレッドを始める。</summary>
	private static void StartAutomation()
	{
		_outDir = (string)AppDomain.CurrentDomain.GetData("outDir");

		Thread worker = new Thread(Automate);
		worker.IsBackground = true;
		worker.Start();

		Thread watchdog = new Thread(delegate ()
		{
			Thread.Sleep(TimeoutSeconds * 1000);
			Console.WriteLine("NG: 制限時間（" + TimeoutSeconds + " 秒）を過ぎたので終了します。");
			Environment.Exit(3);
		});
		watchdog.IsBackground = true;
		watchdog.Start();
	}

	private static void Automate()
	{
		try
		{
			// --- ログイン ---
			Form login = WaitForm("FormLogin2");
			WaitUntil(login, delegate () { return ((Control)Field(login, "secBody")).Enabled; });
			Ui(login, delegate ()
			{
				((Control)Field(login, "iCode")).Text = LoginCode;
				((Control)Field(login, "iPwd")).Text = LoginPassword;
				((Control)Field(login, "iCode")).Select();
			});
			Capture(login, "login");
			Post(login, delegate () { Call(login, "btnLogin_Click", null, EventArgs.Empty); });

			// --- メイン メニュー ---
			Form main = WaitForm("FormMain2");
			Capture(main, "main");

			// --- 会員データ（一覧） ---
			Post(main, delegate ()
			{
				using (Form f = (Form)Activator.CreateInstance(AppType("FormKaiin2")))
				{
					f.ShowDialog(main);
				}
			});
			Form kaiin = WaitForm("FormKaiin2");
			Capture(kaiin, "kaiin-list");

			// --- 会員データ（訂正の入力画面） ---
			Post(kaiin, delegate () { Call(kaiin, "rowEdit"); });
			Form entry = WaitForm("FormKaiin2_DlgEntry");
			Capture(entry, "kaiin-entry");

			// --- 後始末 ---
			Ui(entry, delegate () { entry.Close(); });
			Thread.Sleep(500);
			Ui(kaiin, delegate () { kaiin.Close(); });
			Thread.Sleep(500);
			Ui(main, delegate ()
			{
				//¶ 2026/12/04 CC アプリの終了処理（データベースを閉じる）。メイン画面を閉じると確認が出ることがあるので、直接呼ぶ
				AppType("AppGlobal").GetMethod("Finish", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
			});

			Console.WriteLine("OK: 撮り終えました。");
			Environment.Exit(0);
		}
		catch (Exception ex)
		{
			Console.WriteLine("NG: " + ex);
			Environment.Exit(1);
		}
	}

	#region 画面の操作

	/// <summary>クラス名が <paramref name="typeName"/> の画面が開くまで待って、返す。</summary>
	private static Form WaitForm(string typeName)
	{
		for (int i = 0; i < 600; i++)
		{
			try
			{
				foreach (Form f in new List<Form>(ToArray(Application.OpenForms)))
				{
					if (f.GetType().Name == typeName && f.IsHandleCreated == true && f.Visible == true)
					{
						//¶ 2026/12/04 CC 開いた直後は、初回の表示の処理（一覧の読み込みなど）が続いているので、落ち着くまで待つ
						Thread.Sleep(2000);
						Ui(f, delegate () { Application.DoEvents(); });
						Thread.Sleep(500);
						return f;
					}
				}
			}
			catch (InvalidOperationException)
			{
				// 一覧を見ている間に、画面が開閉された。次の回で見直す
			}
			Thread.Sleep(100);
		}
		throw new TimeoutException("画面が開きませんでした: " + typeName);
	}

	private static Form[] ToArray(FormCollection forms)
	{
		Form[] result = new Form[forms.Count];
		((System.Collections.ICollection)forms).CopyTo(result, 0);
		return result;
	}

	private static void WaitUntil(Form form, Func<bool> condition)
	{
		for (int i = 0; i < 600; i++)
		{
			bool ok = false;
			Ui(form, delegate () { ok = condition(); });
			if (ok == true)
			{
				Thread.Sleep(500);
				return;
			}
			Thread.Sleep(100);
		}
		throw new TimeoutException("準備が終わりませんでした: " + form.GetType().Name);
	}

	/// <summary>画面のスレッドで実行して、終わるまで待つ。</summary>
	private static void Ui(Form form, Action action)
	{
		form.Invoke(action);
	}

	/// <summary>画面のスレッドに実行を頼んで、待たずに戻る（モーダルの画面を開く操作に使う）。</summary>
	private static void Post(Form form, Action action)
	{
		form.BeginInvoke(action);
	}

	private static object Field(object target, string name)
	{
		FieldInfo field = target.GetType().GetField(name, Private);
		if (field == null)
		{
			throw new MissingFieldException(target.GetType().Name, name);
		}
		return field.GetValue(target);
	}

	private static void Call(object target, string name, params object[] args)
	{
		MethodInfo method = target.GetType().GetMethod(name, Private);
		if (method == null)
		{
			throw new MissingMethodException(target.GetType().Name, name);
		}
		method.Invoke(target, args);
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
		throw new TypeLoadException("FMKaiin.exe に型がありません: " + name);
	}

	#endregion

	#region 画像の保存

	/// <summary>画面を、タイトル バーと枠も含めて PNG に保存する。</summary>
	private static void Capture(Form form, string name)
	{
		IntPtr handle = IntPtr.Zero;
		Ui(form, delegate ()
		{
			form.Activate();
			form.Refresh();
			handle = form.Handle;
		});
		Thread.Sleep(700);

		RECT window;
		GetWindowRect(handle, out window);

		//¶ 2026/12/04 CC ウィンドウの四角形には、目に見えない枠（大きさを変えるためのつまみしろ）が含まれるので、見えている範囲だけを切り出す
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
			using (Bitmap cropped = whole.Clone(visible, PixelFormat.Format24bppRgb))
			{
				cropped.Save(path, ImageFormat.Png);
			}
			Console.WriteLine("保存: " + name + ".png  " + visible.Width + " x " + visible.Height);
		}
	}

	#endregion
}
