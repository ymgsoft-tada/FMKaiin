// 検査のドライバー（qa-common スキルの tools/winforms/driver）の拡張のうち、FMKaiin だけのこと。
// ドライバーと一緒にコンパイルする（このフォルダーは、../qa.config.json の extensions に書いてある）。
//
// ここに書くこと: FMKaiin の画面やクラスの名前に頼る手順（起動の後の処理、ログインの仕方、終了の仕方、DB の開き方）。
// ここに書かないこと: 値だけで済むもの（../qa.config.json に書く）、S 系の部品の扱い方（_Library の _All/qa/winforms）、
// ふつうの WinForms で成り立つこと（ドライバーの本体）。
// 拡張の約束（フックの意味、使ってよい入口）は、ドライバーの Extension.cs と Api.cs の先頭。
//
// 命令:
//   login <担当者コード> <パスワード>  ログイン画面で入力して、ログイン ボタンを押す。メイン画面が開くのは待たない（後ろに wait を書く）
//
// 環境変数（決まったシナリオの横の道具だけが渡す。ふつうの検査では渡さない）:
//   X04_CWD         アプリを起動する前に、カレント フォルダーを、ここ（作業フォルダーからの道）へ変える。
//                   作業フォルダーが実行ファイルの横でない起動をまねる（scenarios/X04）
//   QA_REAL_MUTEX   1 のとき、二重起動を防ぐ鍵を放さない（製品と同じく、終わるまで持つ）。鍵を分けないのは、ドライバーの本体（scenarios/F002 の K-46 の道具）
//   RF_EXIT_DELAY   アプリが終わってから、ドライバーのプロセスが終わるまでを、このミリ秒だけ遅らせる。鍵は持ったまま
//                   （前のプロセスの終わりが遅い PC の代わり。同じく K-46 の道具）
using System;
using System.Data.Common;
using System.Data.OleDb;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using static UiDriver.Qa;

/// <summary>
/// [作成者 CC]
/// 検査のドライバーの拡張。FMKaiin の起動・ログイン・終了・DB の扱い方。
/// </summary>
internal sealed class FMKaiinExtension : QaExtension
{
	// S 系の部品の拡張より先に聞かれるようにする
	public override int Priority
	{
		get { return 100; }
	}

	public override bool Command(string cmd, string arg, out string note)
	{
		note = null;
		switch (cmd)
		{
			case "login":
				// login <担当者コード> <パスワード>
				{
					string code, password;
					Split(arg, out code, out password);
					Login(code, password);
				}
				return true;

			default:
				return false;
		}
	}

	/// <summary>環境変数 X04_CWD があれば、カレント フォルダーをそこへ変えてから起動する（結果のフォルダーとシナリオの場所は、もう決まっている）。</summary>
	public override void Started()
	{
		string cwd = Environment.GetEnvironmentVariable("X04_CWD");
		if (string.IsNullOrEmpty(cwd) == false)
		{
			Directory.CreateDirectory(cwd);
			Directory.SetCurrentDirectory(cwd);
			// 記録（driver.log）にだけ書く。結果（result.log）には書かない
			Console.WriteLine("X04: カレント フォルダー = " + Directory.GetCurrentDirectory());
		}
	}

	/// <summary>環境変数 RF_EXIT_DELAY（ミリ秒）だけ、ドライバーのプロセスが終わるのを遅らせる。終わってよいかは、決めない（本体に任せる）。</summary>
	public override bool AppExited(AppDomain appDomain, string scenario)
	{
		int delay;
		if (int.TryParse(Environment.GetEnvironmentVariable("RF_EXIT_DELAY"), out delay) == true && delay > 0)
		{
			Thread.Sleep(delay);
		}
		return false;
	}

	/// <summary>二重起動を防ぐ鍵を、持ち主（ログイン画面のスレッド）から放す。環境変数 QA_REAL_MUTEX が 1 のときは、放さない。</summary>
	public override void AppLaunched()
	{
		string last = "ログイン画面が出ませんでした";
		for (int i = 0; i < 600; i++)
		{
			try
			{
				Form login = null;
				foreach (Form f in Application.OpenForms)
				{
					if (f != null && f.GetType().Name == "FormLogin2" && f.IsHandleCreated == true)
					{
						login = f;
					}
				}
				if (login != null)
				{
					if (Environment.GetEnvironmentVariable("QA_REAL_MUTEX") == "1")
					{
						return;
					}
					Ui(login, delegate ()
					{
						((Mutex)AppType("Program").GetField("_mutex", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null)).ReleaseMutex();
					});
					return;
				}
			}
			catch (Exception ex)
			{
				// 画面が開閉されている途中。見直す
				last = Unwrap(ex).Message;
			}
			Thread.Sleep(50);
		}
		Write("NG 0 (QA) : 二重起動を防ぐ鍵を放せませんでした: " + last);
		Environment.Exit(1);
	}

	public override bool WaitAppReady()
	{
		WaitLoginReady();
		return true;
	}

	/// <summary>ログイン画面が出て、起動時の準備が終わるまで待つ。</summary>
	private static Form WaitLoginReady()
	{
		Form login = WaitTop("FormLogin2", WaitFormTimeout);
		SetCurrent(login);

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

	//¶ 2026/12/04 CC アプリの終了処理（データベースを閉じる）。メイン画面を閉じると確認が出るので、直接呼ぶ
	public override bool CloseApp(Form top)
	{
		Ui(top, delegate ()
		{
			AppType("AppGlobal").GetMethod("Finish", BindingFlags.Static | BindingFlags.Public).Invoke(null, null);
		});
		return true;
	}

	/// <summary>作業フォルダーの Data.db を、アプリとは別の接続で開く。パスワードは、アプリのコードから実行時に読む。</summary>
	public override bool OpenAppDb(out DbConnection connection)
	{
		string password = (string)AppType("AppConst").GetField("AppDBPassword", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetValue(null);
		string db = Path.Combine(Directory.GetCurrentDirectory(), "Data.db");
		OleDbConnection cn = new OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=" + db + ";Jet OLEDB:Database Password=" + password);
		cn.Open();
		connection = cn;
		return true;
	}
}
