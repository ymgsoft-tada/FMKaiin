// マニュアル用の画面キャプチャを撮る（FMKaiin のプロジェクトには含めない。ビルドと実行は capture.sh）。
//
// 仕組み:
//   作業フォルダー（bin\Debug のコピーと、架空データを入れた Data.db）をカレント フォルダーにして実行する。
//   別の AppDomain で FMKaiin.exe をそのまま起動し（コントロールのライセンスと見た目を、実際のアプリと同じにするため）、
//   同じ AppDomain の中の別スレッドから、画面を操作して PNG に保存する。
//   画面の操作は、すべて画面のスレッドに頼んで行う（Control.Invoke）。FMKaiin の型は、名前で探して使う（参照しない）。
//
// 使い方:
//   ManualCapture.exe <PNG の保存先フォルダー>          管理者でログインして、各画面を撮る
//   ManualCapture.exe <PNG の保存先フォルダー> ippan    一般の担当者でログインして、メインメニューだけを撮る（main-ippan.png）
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

	//¶ 2026/12/15 CC 権限が「一般」の架空の担当者（make-demo-db.ps1 -AddIppan が入れる）
	private const string IppanCode = "2";
	private const string IppanPassword = "mihon2";

	//¶ 2026/12/04 CC 全体の制限時間。確認のメッセージなどで止まったままにならないよう、過ぎたら終了する
	private const int TimeoutSeconds = 420;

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
	private static string _mode;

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
		domain.SetData("mode", args.Length >= 2 ? args[1] : string.Empty);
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
		_mode = (string)AppDomain.CurrentDomain.GetData("mode");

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
			//¶ 2026/12/15 CC 一般の担当者でログインしたメインメニュー（マスター設定とデータ復旧が出ない）だけを撮る
			if (_mode == "ippan")
			{
				Form loginIppan = WaitForm("FormLogin2");
				WaitUntil(loginIppan, delegate () { return ((Control)Field(loginIppan, "secBody")).Enabled; });
				Ui(loginIppan, delegate ()
				{
					((Control)Field(loginIppan, "iCode")).Text = IppanCode;
					((Control)Field(loginIppan, "iPwd")).Text = IppanPassword;
				});
				Post(loginIppan, delegate () { Call(loginIppan, "btnLogin_Click", null, EventArgs.Empty); });

				Form mainIppan = WaitForm("FormMain2");
				Capture(mainIppan, "main-ippan");
				Ui(mainIppan, delegate ()
				{
					AppType("AppGlobal").GetMethod("Finish", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
				});

				Console.WriteLine("OK: 撮り終えました（一般）。");
				Environment.Exit(0);
			}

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

			CaptureMasters(main); //¶ 2026/12/15 CC 第 2 章（マスター設定）の画面

			//¶ 2026/12/15 CC ログアウトの確認のメッセージ。メイン画面を閉じようとすると出る。撮ったら「いいえ」で閉じる
			Post(main, delegate () { main.Close(); });
			Form msg = WaitForm("SMsgBox");
			Capture(msg, "msgbox-logout");
			Control no = null;
			Ui(msg, delegate () { no = FindButton(msg, DialogResult.No); });
			if (no == null) { throw new InvalidOperationException("確認のメッセージに「いいえ」のボタンがありません。"); }
			MethodInfo onClick = no.GetType().GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(EventArgs) }, null);
			Post(msg, delegate () { onClick.Invoke(no, new object[] { EventArgs.Empty }); });
			Thread.Sleep(1000);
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

	//¶ 2026/12/15 CC ここから 第 2 章（マスター設定）の画面
	/// <summary>マスター設定の各画面（一覧と、訂正の入力画面）を撮る。どの画面も、何も変えずに閉じる。</summary>
	private static void CaptureMasters(Form main)
	{
		// メイン メニューの「マスター設定」のページ
		Ui(main, delegate ()
		{
			Array pages = (Array)Field(main, "_pages");
			Call(main, "SelectPage", pages.GetValue(2));
		});
		Thread.Sleep(500);
		Capture(main, "main-master");

		// 基本情報 → 銀行情報 → 銀行情報の入力 → 銀行コード選択
		Form basic = Open(main, "FormMasterBasic2");
		Capture(basic, "master-basic");
		Form bank = OpenBy(basic, "showBank", "FormMasterBasic2_Bank");
		Capture(bank, "master-bank");
		Form bankEntry = OpenBy(bank, "rowEdit", "FormMasterBasic2_Bank_DlgEntry");
		Capture(bankEntry, "master-bank-entry");
		Form selector = OpenBy(bankEntry, "showBankCode", "FormSelectorBankCode2");
		Thread.Sleep(3000);
		Capture(selector, "selector-bankcode");
		CloseForm(selector);
		CloseForm(bankEntry);
		CloseForm(bank);
		CloseForm(basic);

		// 担当者マスター → 入力 → パスワード変更
		Form tanto = Open(main, "FormMasterTantosha2");
		Capture(tanto, "master-tanto");
		Form tantoEntry = OpenBy(tanto, "rowEdit", "FormMasterTantosha2_DlgEntry");
		Capture(tantoEntry, "master-tanto-entry");
		Form tantoPwd = OpenBy(tantoEntry, "changePWD", "FormMasterTantosha2_DlgPwd");
		Capture(tantoPwd, "master-tanto-pwd");
		CloseForm(tantoPwd);
		CloseForm(tantoEntry);
		CloseForm(tanto);

		// 銀行マスター（約 3 万行を読み込むので、長めに待つ）→ 横浜銀行 藤沢支店に絞り込んで、入力
		Form bankCode = Open(main, "FormMasterBankCode2");
		Thread.Sleep(6000);
		SetText(bankCode, "iBank", "138");
		Thread.Sleep(1500);
		Capture(bankCode, "master-bankcode");
		SetText(bankCode, "iShiten", "611");
		Thread.Sleep(1500);
		Form bankCodeEntry = OpenBy(bankCode, "rowEdit", "FormMasterBankCode2_DlgEntry");
		Capture(bankCodeEntry, "master-bankcode-entry");
		CloseForm(bankCodeEntry);
		CloseForm(bankCode);

		// 診療科目マスター → 入力
		Form shinryoka = Open(main, "FormMasterShinryoka2");
		Capture(shinryoka, "master-shinryoka");
		Form shinryokaEntry = OpenBy(shinryoka, "rowEdit", "FormMasterShinryoka2_DlgEntry");
		Capture(shinryokaEntry, "master-shinryoka-entry");
		CloseForm(shinryokaEntry);
		CloseForm(shinryoka);

		// 医療機関マスター → 入力
		Form iryo = Open(main, "FormMasterIryoKikan2");
		Capture(iryo, "master-iryokikan");
		Form iryoEntry = OpenBy(iryo, "rowEdit", "FormMasterIryoKikan2_DlgEntry");
		Capture(iryoEntry, "master-iryokikan-entry");
		CloseForm(iryoEntry);
		CloseForm(iryo);

		// 医会会費マスター → 内科医会（40400）に絞り込んで、入力
		Form kaihi = Open(main, "FormMasterKaihi2");
		SetText(kaihi, "iNameKaihi", "内科");   // 先頭は名称の無い行が続くので、名称で絞り込んでから撮る
		Thread.Sleep(1500);
		Capture(kaihi, "master-kaihi");
		SetText(kaihi, "iNameKaihi", "");
		SetText(kaihi, "iCodeKaihi", "40400");
		Thread.Sleep(1500);
		Form kaihiEntry = OpenBy(kaihi, "rowEdit", "FormMasterKaihi2_DlgEntry");
		Capture(kaihiEntry, "master-kaihi-entry");
		CloseForm(kaihiEntry);
		CloseForm(kaihi);

		// メイン メニューを、最初のページに戻す
		Ui(main, delegate ()
		{
			Array pages = (Array)Field(main, "_pages");
			Call(main, "SelectPage", pages.GetValue(0));
		});
		Thread.Sleep(300);
	}

	/// <summary>メイン メニューから開くのと同じように、<paramref name="typeName"/> の画面をモーダルで開いて、返す。</summary>
	private static Form Open(Form owner, string typeName)
	{
		Post(owner, delegate ()
		{
			using (Form f = (Form)Activator.CreateInstance(AppType(typeName)))
			{
				f.ShowDialog(owner);
			}
		});
		return WaitForm(typeName);
	}

	/// <summary><paramref name="form"/> の処理（ファンクション キーに割り当てられたメソッド）を呼んで、開いた画面を返す。</summary>
	private static Form OpenBy(Form form, string method, string typeName)
	{
		Post(form, delegate () { Call(form, method); });
		return WaitForm(typeName);
	}

	/// <summary>画面を閉じる（右上の × と同じ）。何も変えていないので、確認は出ない。</summary>
	private static void CloseForm(Form form)
	{
		Ui(form, delegate () { form.Close(); });
		Thread.Sleep(700);
	}

	/// <summary>入力欄にフォーカスを移して、文字を入れる（一覧の検索欄の絞り込みに使う）。</summary>
	private static void SetText(Form form, string field, string text)
	{
		Ui(form, delegate ()
		{
			Control c = (Control)Field(form, field);
			c.Select();
			c.Text = text;
		});
	}
	//¶ 2026/12/15 CC ここまで

	#region 画面の操作

	//¶ 2026/12/15 CC メッセージ（SMsgBox）のボタンは、Tag に DialogResult を持っている
	/// <summary><paramref name="parent"/> の中から、押した結果が <paramref name="want"/> になるボタンを探す。</summary>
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
