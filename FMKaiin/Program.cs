using ComponentDebug;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace App
{
	static class Program
	{
		private static System.Threading.Mutex _mutex;

		/// <summary>
		/// アプリケーションのメイン エントリ ポイントです。
		/// </summary>
		[STAThread]
		static void Main()
		{
			Application.EnableVisualStyles();
			Application.SetCompatibleTextRenderingDefault(false);

			//¶ 2026/12/15 CC S 系コントロールの配色の色相は、最初の画面を作る前に設定する（あとから変えても、開いている画面には反映されない）
			ComponentSUI.SColor.Hue = AppConst.ColorHue;

			//¶ 2026/12/15 CC 帳票のフォントを、BIZ UD のフォントに置き換える（ＭＳ ゴシック・MS UI Gothic → BIZ UDゴシック、ＭＳ 明朝 → BIZ UD明朝）。
			//¶ 置き換えるかどうかは、AppConst.ReportFontBizUd で切り替える。帳票の定義は書き換えない。最初の帳票を作る前に設定する。
			//¶ BIZ UDゴシック と BIZ UD明朝 のどちらかが無い PC では、全部を置き換えない（定義のフォントのまま出る）
			if (AppConst.ReportFontBizUd == true)
			{
				ComponentPrint.RepFontSubstitution.UseBizUd();
			}

			//¶ 2026/12/16 CC 保存してある帳票の余白設定（印字の位置の調整）を、帳票を開くたびに当てる。プレビューにも、直接の印刷にも効く
			//¶ 値は帳票ごとで、読むのは、帳票エンジンが定義を読んだとき（AppReportMargin.Load）。保存先は user.config で、その帳票の値が無ければ以前のレジストリの値を読む
			ComponentPrint.RepReportInfo.MarginProvider = AppReportMargin.Load;

			//■ 二重起動をチェックする。
			_mutex = new System.Threading.Mutex(false, AppConst.AppName);
			
			// ミューテックスの所有権を要求する。
			if (_mutex.WaitOne(0, false) == false)
			{
				// 既に開いているプロセスをアクティブに。
				ShowPrevProcess();
				return;
			}

			ErrLog.ErrorLogFilePath = @"err.log";
			ErrLog.Initialize();

			try
			{
				//DlgSplash2 splash = new DlgSplash2();
				//splash.Show();
				//splash.Cursor = Cursors.WaitCursor;

				//¶ 2026/12/04 CC 起動時の準備（AppGlobal.InitDB と AppGlobal.Init）は、ログイン画面の中へ移した。
				//¶ 2026/12/04 CC 準備に数秒かかり、その間は画面に何も出なかったので、ログイン画面を先に表示して、その上で準備する（FormLogin2.startup）

				//// スプラッシュを閉じる
				//if (splash != null)
				//{
				//	splash.Cursor = Cursors.Default;
				//	splash.Dispose();
				//	splash = null;
				//}

				FormLogin2 login = new FormLogin2();
				login.ShowDialog();

				//¶ 2026/12/04 CC 準備の途中で例外が起きたときは、下の catch と同じ扱いにする（メッセージとログ）
				if (login.StartupException != null)
				{
					AppMsgBox.Show(AppMsgBoxIndex.UnKnownError);
					ErrLog.WriteException(login.StartupException);
					return;
				}

				//¶ 2026/12/07 CC データベースの準備に失敗したときは、終了する（メッセージは AppDb.Init で出している）。
				//¶ 2026/12/07 CC 以前は再起動していたが、上位バージョン・接続できない DB では、再起動しても同じ失敗になり、再起動を繰り返していた（J-02、J-03）
				if (login.StartupFailed == true)
				{
					return;
				}

				if (login.FormCloseReason == FormCloseReason.Exec)
				{
					//Form1 frm = new Form1();
					//Form1 frm = new Form1();

					FormMain2 frm = new FormMain2();

					// メイン画面を最前面へ
					AppApi.SetForegroundWindow(frm.Handle);
					Application.Run(frm);
				}
			}
			catch(Exception ex)
			{
				AppMsgBox.Show(AppMsgBoxIndex.UnKnownError);
				ErrLog.WriteException(ex);
			}
			finally
			{
				AppGlobal.Finish();
			}
		}

		/// <summary>
		/// 既に開いているプロセスをアクティブに。
		/// </summary>
		static bool ShowPrevProcess()
		{
			Process hThisProcess	= Process.GetCurrentProcess();
			Process[] hProcesses	= Process.GetProcessesByName(hThisProcess.ProcessName);
			int iThisProcessId		= hThisProcess.Id;
			
			foreach (Process hProcess in hProcesses)
			{
				if (hProcess.Id != iThisProcessId)
				{
					AppApi.ShowWindow(hProcess.MainWindowHandle, AppApi.SW_NORMAL);
					AppApi.SetForegroundWindow(hProcess.MainWindowHandle);
					return true;
				}
			}
			
			return false;
		}
	}
}
