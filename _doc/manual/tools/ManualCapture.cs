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
	private const int TimeoutSeconds = 1500;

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

			CaptureKaiin(main); //¶ 2026/12/15 CC 第 3 章（会員データ）の画面

			CaptureMasters(main); //¶ 2026/12/15 CC 第 2 章（マスター設定）の画面

			CaptureReports(main); //¶ 2026/12/15 CC 第 4 章（会員登録の帳票・Excel出力）の画面。今月の引落データを作る

			CaptureHikiotoshi(main); //¶ 2026/12/15 CC 第 5 章（引落業務）の画面。CaptureReports が作った今月の引落データを使う

			CaptureMamis(main); //¶ 2026/12/15 CC 第 3 章（MAMISデータ取込）の画面。会員の内容が変わるので、最後に撮る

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

	//¶ 2026/12/15 CC ここから 第 3 章（会員登録）の画面
	/// <summary>会員データの一覧と、そこから開く画面を撮る。どの画面も、登録せずに閉じる。</summary>
	private static void CaptureKaiin(Form main)
	{
		Form kaiin = Open(main, "FormKaiin2");
		Capture(kaiin, "kaiin-list");

		// 訂正（会員 10001）。情報1 ～ 情報3 と、異動情報の入力画面
		SetText(kaiin, "iSearch", "10001");
		Thread.Sleep(1500);
		Form entry = OpenBy(kaiin, "rowEdit", "FormKaiin2_DlgEntry");
		Capture(entry, "kaiin-entry");
		SelectTab(entry, 1);
		Capture(entry, "kaiin-entry-info2");
		SelectTab(entry, 2);
		Capture(entry, "kaiin-entry-info3");
		Post(entry, delegate () { Call(entry, "btnIdoEdit_Click", null, EventArgs.Empty); });
		Form ido = WaitForm("FormKaiin2_DlgEntry_Idoinfo");
		Capture(ido, "kaiin-ido");
		CloseDiscard(ido);
		CloseDiscard(entry);

		// コピー追加（会員 10001 をもとにする）
		Form copy = OpenBy(kaiin, "CopyAdd", "FormKaiin2_DlgEntry");
		Capture(copy, "kaiin-entry-copy");
		CloseDiscard(copy);

		// 会費額調整（会員 10001）
		Form chosei = OpenBy(kaiin, "showChosei", "FormKaiin2_DlgChosei");
		Capture(chosei, "kaiin-chosei");
		CloseDiscard(chosei);

		// 追加
		Form add = OpenBy(kaiin, "rowAdd", "FormKaiin2_DlgEntry");
		Capture(add, "kaiin-entry-add");
		CloseDiscard(add);

		// 退会者を含めた一覧 → 再入会（退会した会員 10008）
		SetText(kaiin, "iSearch", "");
		Ui(kaiin, delegate () { SetProperty(Field(kaiin, "chkUnUsed"), "Checked", true); });
		Thread.Sleep(1500);
		Capture(kaiin, "kaiin-list-taikai");
		SetText(kaiin, "iSearch", "10008");
		Thread.Sleep(1500);
		Form rejoin = OpenBy(kaiin, "RejoinAdd", "FormKaiin2_DlgEntry");
		Capture(rejoin, "kaiin-entry-rejoin");
		CloseDiscard(rejoin);

		// 在籍期間表示（再入会した会員 10010）
		SetText(kaiin, "iSearch", "10010");
		Thread.Sleep(1500);
		Form history = OpenBy(kaiin, "showZaiseki", "FormKaiin2_DlgHistory");
		Capture(history, "kaiin-zaiseki");
		CloseDiscard(history);

		CloseDiscard(kaiin);
	}

	/// <summary>MAMISデータ取込の画面を撮る。作業フォルダーの「申請情報.csv」（架空）を、実際に取り込む。</summary>
	private static void CaptureMamis(Form main)
	{
		Form mamis = Open(main, "FormMamisImport2");
		SetText(mamis, "iFile", "申請情報.csv");
		Capture(mamis, "mamis");

		// 取込設定
		Form items = OpenBy(mamis, "showSetting", "FormMamisImport2_DlgItems");
		Capture(items, "mamis-setting");
		CloseDiscard(items);

		// 取込開始 → 取込確認 → 実行の確認のメッセージ → 取込結果
		Form confirm = OpenBy(mamis, "doExec", "FormMamisImport2_DlgConfirm");
		Capture(confirm, "mamis-confirm");
		Post(confirm, delegate () { Call(confirm, "doExec"); });
		Form msg = WaitForm("SMsgBox");
		Capture(msg, "msgbox-mamis");
		ClickMsg(msg, DialogResult.Yes);
		Form result = WaitForm("FormMamisImport2_DlgLog");
		Capture(result, "mamis-result");
		CloseDiscard(result);

		// 取込履歴
		Form log = OpenBy(mamis, "showHistory", "FormMamisImport2_DlgLog");
		Capture(log, "mamis-history");
		CloseDiscard(log);

		CloseDiscard(mamis);
	}

	/// <summary>会員データの入力画面のタブ（情報1 ～ 情報3）を切り替える。</summary>
	private static void SelectTab(Form entry, int index)
	{
		Ui(entry, delegate () { SetProperty(Field(entry, "tabInfo"), "SelectedIndex", index); });
		Thread.Sleep(700);
	}

	private static void SetProperty(object target, string name, object value)
	{
		PropertyInfo prop = target.GetType().GetProperty(name, Private);
		if (prop == null)
		{
			throw new MissingMemberException(target.GetType().Name, name);
		}
		prop.SetValue(target, value, null);
	}

	/// <summary>画面を閉じる。「入力した内容を破棄しますか」の確認が出たら、「はい」で閉じる。</summary>
	private static void CloseDiscard(Form form)
	{
		Post(form, delegate () { form.Close(); });
		for (int i = 0; i < 15; i++)
		{
			Thread.Sleep(100);
			Form msg = FindForm("SMsgBox");
			if (msg != null)
			{
				Thread.Sleep(500);
				ClickMsg(msg, DialogResult.Yes);
				break;
			}
			if (FindFormObject(form) == false)
			{
				break;
			}
		}
		Thread.Sleep(700);
	}

	/// <summary>メッセージ（SMsgBox）のボタンを押す。</summary>
	private static void ClickMsg(Form msg, DialogResult result)
	{
		Control button = null;
		Ui(msg, delegate () { button = FindButton(msg, result); });
		if (button == null) { throw new InvalidOperationException("メッセージに、押すボタンがありません: " + result); }
		MethodInfo onClick = button.GetType().GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic, null, new Type[] { typeof(EventArgs) }, null);
		Post(msg, delegate () { onClick.Invoke(button, new object[] { EventArgs.Empty }); });
		Thread.Sleep(1000);
	}

	/// <summary>開いている画面から、クラス名が <paramref name="typeName"/> のものを探す（無ければ null）。</summary>
	private static Form FindForm(string typeName)
	{
		try
		{
			foreach (Form f in ToArray(Application.OpenForms))
			{
				if (f.GetType().Name == typeName && f.IsHandleCreated == true && f.Visible == true)
				{
					return f;
				}
			}
		}
		catch (InvalidOperationException)
		{
			// 一覧を見ている間に、画面が開閉された
		}
		catch (ArgumentException)
		{
		}
		return null;
	}

	/// <summary><paramref name="form"/> が、まだ開いているかを返す。</summary>
	private static bool FindFormObject(Form form)
	{
		try
		{
			foreach (Form f in ToArray(Application.OpenForms))
			{
				if (object.ReferenceEquals(f, form) == true && f.Visible == true)
				{
					return true;
				}
			}
		}
		catch (InvalidOperationException)
		{
		}
		catch (ArgumentException)
		{
		}
		return false;
	}
	//¶ 2026/12/15 CC ここまで

	//¶ 2026/12/15 CC ここから 第 4 章（会員登録の帳票・Excel出力）の画面
	/// <summary>帳票の条件の画面と印刷プレビュー、Excel出力の条件の画面を撮る。会費月別内訳に要るので、先に今月の引落データを作る。</summary>
	private static void CaptureReports(Form main)
	{
		// 今月の引落データを作る（対象年月は、開いたときに今月になっている）
		Form hiki = Open(main, "FormHikiotoshi2");
		Post(hiki, delegate () { Call(hiki, "doExec"); });
		ClickMsg(WaitForm("SMsgBox"), DialogResult.Yes);
		Thread.Sleep(3000);
		ClickMsg(WaitForm("SMsgBox"), DialogResult.OK);
		CloseDiscard(hiki);

		// 会員情報。プレビューの画面と、余白設定もここで撮る
		Form joho = Open(main, "FormOutKaiinJoho2");
		Capture(joho, "rep-kaiinjoho");
		Form preview = Preview(joho, "rep-kaiinjoho-preview");
		Post(preview, delegate () { Call(preview, "btnSetting_Click", null, EventArgs.Empty); });
		Form blank = WaitForm("FormOutBlankSetting2");
		Capture(blank, "rep-blank");
		CloseDiscard(blank);
		CloseDiscard(preview);
		CloseDiscard(joho);

		// 会員一覧表（銀行名 → 参加医会）
		Form list = Open(main, "FormOutKaiinList2");
		Capture(list, "rep-kaiinlist");
		CloseDiscard(Preview(list, "rep-kaiinlist-bank-preview"));
		Ui(list, delegate () { SetProperty(Field(list, "rdoIkai"), "Checked", true); });
		CloseDiscard(Preview(list, "rep-kaiinlist-ikai-preview"));
		CloseDiscard(list);

		// 会費月別内訳、年会費内訳書、会費種別一覧表、年間会費徴収予定通知書
		CaptureReport(main, "FormOutKaihiUchiwakeMonth2", "rep-uchiwake-month");
		CaptureReport(main, "FormOutKaihiUchiwakeYear2", "rep-uchiwake-year");
		CaptureReport(main, "FormOutKaihiList2", "rep-kaihilist");
		CaptureReport(main, "FormOutKaihiYoteiYear2", "rep-yotei-year");

		// 医療機関情報（1 件選ぶ）、医療機関一覧表
		Form iryoJoho = OpenIryoKikan(main, "Joho");
		Ui(iryoJoho, delegate () { SetProperty(Field(iryoJoho, "iIryo"), "SelectedIndex", 0); });
		Capture(iryoJoho, "rep-iryojoho");
		CloseDiscard(Preview(iryoJoho, "rep-iryojoho-preview"));
		CloseDiscard(iryoJoho);
		Form iryoList = OpenIryoKikan(main, "List");
		Capture(iryoList, "rep-iryolist");
		CloseDiscard(Preview(iryoList, "rep-iryolist-preview"));
		CloseDiscard(iryoList);

		// Excel出力（条件の画面だけ。出力はしない）
		Form shinsei = Open(main, "FormOutExcelKaihiShinsei2");
		Ui(shinsei, delegate () { SetProperty(Field(shinsei, "iKaiinFrom"), "SelectedIndex", 0); });
		Capture(shinsei, "xls-shinsei");
		CloseDiscard(shinsei);
		Form shimin = Open(main, "FormOutExcelShimingyoinKaihi2");
		Capture(shimin, "xls-shimin");
		CloseDiscard(shimin);
		Form nenkan = Open(main, "FormOutExcelNenkanChoshu2");
		Ui(nenkan, delegate () { SetProperty(Field(nenkan, "iKaiinFrom"), "SelectedIndex", 0); });
		Capture(nenkan, "xls-nenkan");
		CloseDiscard(nenkan);
	}

	//¶ 2026/12/15 CC ここから 第 5 章（引落業務）の画面
	/// <summary>引落データ作成・FBデータ作成・iFAXデータ作成、引落の帳票、宛名ラベル、Excel出力の画面を撮る。</summary>
	private static void CaptureHikiotoshi(Form main)
	{
		// 引落データ作成（今月のデータは、CaptureReports が作ってある）
		Form hiki = Open(main, "FormHikiotoshi2");
		Capture(hiki, "hiki");
		// 編集の画面（先頭の会員）。登録せずに閉じる
		Form entry = OpenBy(hiki, "showEdit", "FormHikiotoshi2_DlgEntry");
		Capture(entry, "hiki-entry");
		CloseDiscard(entry);
		// 作り直しの確認のメッセージ。撮ったら「いいえ」
		Post(hiki, delegate () { Call(hiki, "doExec"); });
		Form remake = WaitForm("SMsgBox");
		Capture(remake, "msgbox-hiki-remake");
		ClickMsg(remake, DialogResult.No);
		CloseDiscard(hiki);

		// FBデータ作成。結果の画面は、保存先を選ぶ画面（Windows の画面）を自動で操作できないので、
		// 作成の処理を直接呼んで、作業フォルダーに作らせてから、結果の画面を開く
		Form fb = Open(main, "FormCreateBankFile2");
		Capture(fb, "fb");
		Post(fb, delegate ()
		{
			object abf = Activator.CreateInstance(AppType("AppBankFile"));
			abf.GetType().GetField("file", Private).SetValue(abf, Path.Combine(Application.StartupPath, "ZENGIN.TXT"));
			DateTime ym = (DateTime)Field(fb, "iDateYM").GetType().GetProperty("Value").GetValue(Field(fb, "iDateYM"), null);
			DateTime day = (DateTime)Field(fb, "iDate").GetType().GetProperty("Value").GetValue(Field(fb, "iDate"), null);
			object bankId = Field(fb, "iBank").GetType().GetProperty("SelectedValue").GetValue(Field(fb, "iBank"), null);
			object banks = AppType("AppGlobal").GetProperty("Banks", BindingFlags.Static | BindingFlags.Public).GetValue(null, null);
			object bank = banks.GetType().GetMethod("Get", new Type[] { typeof(int) }).Invoke(banks, new object[] { Convert.ToInt32(bankId) });
			abf.GetType().GetMethod("CreateHikiotoshi").Invoke(abf, new object[] { new DateTime(ym.Year, ym.Month, 1), bank, day });
			object logs = abf.GetType().GetProperty("Logs").GetValue(abf, null);
			System.Data.DataTable logTable = (System.Data.DataTable)logs.GetType().GetMethod("GetTable").Invoke(logs, null);
			// 保存先の表示に、作業フォルダーの場所（Windows のユーザー名が入る）が写らないよう、見本の場所に置き換える
			foreach (System.Data.DataRow row in logTable.Rows)
			{
				foreach (System.Data.DataColumn col in logTable.Columns)
				{
					if (row[col] is string && ((string)row[col]).Contains(Application.StartupPath) == true)
					{
						row[col] = ((string)row[col]).Replace(Application.StartupPath, @"D:\FB");
					}
				}
			}
			using (Form log = (Form)Activator.CreateInstance(AppType("FormLogView2")))
			{
				SetProperty(log, "SelectedYM", new DateTime(ym.Year, ym.Month, 1));
				SetProperty(log, "Table", logTable);
				SetProperty(log, "TitleText", "FBデータ作成結果");
				log.ShowDialog(fb);
			}
		});
		Form fbLog = WaitForm("FormLogView2");
		Capture(fbLog, "fb-result");
		CloseDiscard(fbLog);
		CloseDiscard(fb);

		// iFAXデータ作成（条件の画面だけ）
		Form ifax = Open(main, "FormCreateIfaxFile2");
		Capture(ifax, "ifax");
		CloseDiscard(ifax);

		// 引落の帳票（年間会費徴収明細書は作成途中なので、撮らない）
		CaptureReport(main, "FormOutHikiotoshiKaiinMeisai2", "rep-hiki-kaiin");
		CaptureReport(main, "FormOutHikiotoshiIkaiMeisai2", "rep-hiki-ikai");
		CaptureReport(main, "FormOutHikiotoshiIkaiShukei2", "rep-hiki-shukei");
		CaptureReport(main, "FormOutHikiotoshiKakunin2", "rep-hiki-kakunin");
		CaptureReport(main, "FormOutSeikyuMinyukin2", "rep-seikyu");
		CaptureReport(main, "FormOutHikiotoshiKozaShukei2", "rep-hiki-koza");

		// 宛名ラベル（宛先: 参加医会 → 医療機関 → 会員。プレビューは会員で撮る）
		Form label = Open(main, "FormOutAtenaLabel2");
		Capture(label, "label");
		Ui(label, delegate () { SetProperty(Field(label, "rdoIryo"), "Checked", true); });
		Thread.Sleep(1500);
		Capture(label, "label-iryo");
		Ui(label, delegate () { SetProperty(Field(label, "rdoKaiin"), "Checked", true); });
		Thread.Sleep(1500);
		Capture(label, "label-kaiin");
		CloseDiscard(Preview(label, "label-preview"));
		CloseDiscard(label);

		// Excel出力（条件の画面だけ。出力はしない）
		Form furikomi = Open(main, "FormOutExcelFurikomi2");
		Capture(furikomi, "xls-furikomi");
		CloseDiscard(furikomi);
		Form irai = Open(main, "FormOutExcelFurikomiIrai2");
		Capture(irai, "xls-irai");
		CloseDiscard(irai);
		Form nofusho = Open(main, "FormOutExcelNofusho2");
		Capture(nofusho, "xls-nofusho");
		CloseDiscard(nofusho);
	}
	//¶ 2026/12/15 CC ここまで

	/// <summary>条件の画面を開いて撮り、既定の条件のまま印刷プレビューを撮って、閉じる。</summary>
	private static void CaptureReport(Form main, string typeName, string name)
	{
		Form cond = Open(main, typeName);
		Capture(cond, name);
		CloseDiscard(Preview(cond, name + "-preview"));
		CloseDiscard(cond);
	}

	/// <summary>条件の画面で印刷プレビュー（F9）を実行して、プレビューの画面を撮って返す。</summary>
	private static Form Preview(Form cond, string name)
	{
		Post(cond, delegate () { Call(cond, "preview"); });
		Form preview = WaitForm("FormReportPreview2");
		// プレビューは最大化して開くので、画面の大きさに左右されないよう、決まった大きさに直してから撮る
		Ui(preview, delegate ()
		{
			preview.WindowState = FormWindowState.Normal;
			preview.Bounds = new Rectangle(40, 20, 1000, 1100);
			Call(preview, "refreshPane");
		});
		Thread.Sleep(2500); // 帳票の描画が終わるまで待つ
		Capture(preview, name);
		return preview;
	}

	/// <summary>医療機関の帳票の条件の画面を開く（どの帳票かを、開くときに渡す画面）。</summary>
	private static Form OpenIryoKikan(Form owner, string report)
	{
		Type type = AppType("FormOutIryoKikan2");
		object kind = Enum.Parse(type.GetNestedType("eReport"), report);
		Post(owner, delegate ()
		{
			using (Form f = (Form)Activator.CreateInstance(type, kind))
			{
				f.ShowDialog(owner);
			}
		});
		return WaitForm("FormOutIryoKikan2");
	}
	//¶ 2026/12/15 CC ここまで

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
