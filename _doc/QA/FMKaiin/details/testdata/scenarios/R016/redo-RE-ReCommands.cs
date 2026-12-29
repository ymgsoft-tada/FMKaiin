// やり直しの担当 RE が足した命令。検査用のドライバーの写しにだけ組み込む（FhCommands.cs の QaRunFh が知らない命令をここへ回す）
//   hang-watch start   いま操作の対象の画面について、別のスレッドで 200 ミリ秒ごとに次を記録しはじめる
//                        ・窓が応答するか（SendMessageTimeout で WM_NULL。200 ミリ秒で返らなければ「応答なし」）、IsHungAppWindow
//                        ・その画面の Cursor / UseWaitCursor、Application.UseWaitCursor（画面のスレッドを通さずに読む）
//                        ・このプロセスの見えている窓の題（進み具合の画面が出たかを見る）
//   hang-watch stop    記録をやめて、まとめ（数・応答なしが続いた最長・見えた窓の題・砂時計の有無）を結果に出す
//   操作は vkey で送る（key は処理が終わるまで戻らない）。画面の操作はしない
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	[DllImport("user32.dll", EntryPoint = "SendMessageTimeoutW")] private static extern IntPtr ReSendMessageTimeout(IntPtr hWnd, int msg, IntPtr w, IntPtr l, int flags, int timeout, out IntPtr result);
	[DllImport("user32.dll")] private static extern bool IsHungAppWindow(IntPtr hWnd);
	private delegate bool ReEnumProc(IntPtr hWnd, IntPtr lParam);
	[DllImport("user32.dll", EntryPoint = "EnumWindows")] private static extern bool ReEnumWindows(ReEnumProc proc, IntPtr lParam);
	[DllImport("user32.dll", EntryPoint = "GetWindowThreadProcessId")] private static extern int ReGetWindowThreadProcessId(IntPtr hWnd, out int pid);
	[DllImport("user32.dll", EntryPoint = "IsWindowVisible")] private static extern bool ReIsWindowVisible(IntPtr hWnd);
	[DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "InternalGetWindowText")] private static extern int ReGetWindowText(IntPtr hWnd, StringBuilder sb, int max); // 窓へメッセージを送らずに題を読む（GetWindowText は画面のスレッドが止まると待たされる）

	private static Thread _reWatch;
	private static volatile bool _reStop;
	private static string _reSummary;

	private static bool QaRunRe(string cmd, string arg, out string note)
	{
		note = null;
		if (cmd != "hang-watch")
		{
			return false;
		}
		string a = (arg ?? "").Trim();
		if (a == "start")
		{
			if (_reWatch != null)
			{
				throw new ScenarioException("hang-watch はもう動いています");
			}
			Form form = Current();
			IntPtr hwnd = IntPtr.Zero;
			Ui(form, delegate () { hwnd = form.Handle; });
			_reStop = false;
			_reSummary = null;
			int pid = Process.GetCurrentProcess().Id;
			_reWatch = new Thread(delegate () { _reSummary = ReWatchLoop(form, hwnd, pid); });
			_reWatch.IsBackground = true;
			_reWatch.Start();
			note = "対象: " + form.GetType().Name;
			return true;
		}
		if (a == "stop")
		{
			if (_reWatch == null)
			{
				throw new ScenarioException("hang-watch start が先です");
			}
			_reStop = true;
			_reWatch.Join(5000);
			_reWatch = null;
			note = _reSummary;
			return true;
		}
		throw new ScenarioException("hang-watch start か stop を書きます");
	}

	// 画面の Cursor の欄を、プロパティを通さずに読む（Cursor のプロパティは親へたどるときに画面のスレッドを待つことがある）
	private static bool ReIsWaitCursor(Control c)
	{
		object v = typeof(Control).GetField("cursor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic) == null ? null : typeof(Control).GetField("cursor", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(c);
		return v != null && v == (object)Cursors.WaitCursor;
	}

	private static string ReWatchLoop(Form form, IntPtr hwnd, int pid)
	{
		Stopwatch sw = Stopwatch.StartNew();
		int samples = 0, noReply = 0, hung = 0, waitCursor = 0;
		long run = 0, longest = 0, runStart = -1, firstNoReply = -1, lastNoReply = -1;
		Dictionary<string, int> titles = new Dictionary<string, int>();
		while (_reStop == false)
		{
			long t = sw.ElapsedMilliseconds;
			IntPtr r;
			bool ok = ReSendMessageTimeout(hwnd, 0 /* WM_NULL */, IntPtr.Zero, IntPtr.Zero, 0x0002 /* SMTO_ABORTIFHUNG */, 200, out r) != IntPtr.Zero;
			samples++;
			if (ok == false)
			{
				noReply++;
				if (firstNoReply < 0) firstNoReply = t;
				lastNoReply = t;
				if (runStart < 0) runStart = t;
				run = sw.ElapsedMilliseconds - runStart;
				if (run > longest) longest = run;
			}
			else
			{
				runStart = -1;
			}
			if (IsHungAppWindow(hwnd) == true) hung++;
			try
			{
				if (form.UseWaitCursor == true || Application.UseWaitCursor == true || ReIsWaitCursor(form)) waitCursor++;
			}
			catch (Exception)
			{
			}
			ReEnumWindows(delegate (IntPtr h, IntPtr l)
			{
				int p;
				ReGetWindowThreadProcessId(h, out p);
				if (p == pid && ReIsWindowVisible(h) == true)
				{
					StringBuilder sb = new StringBuilder(256);
					ReGetWindowText(h, sb, 256);
					string s = sb.ToString();
					if (s.Length > 0)
					{
						int c;
						titles.TryGetValue(s, out c);
						titles[s] = c + 1;
					}
				}
				return true;
			}, IntPtr.Zero);
			Thread.Sleep(200);
		}
		List<string> ts = new List<string>();
		foreach (KeyValuePair<string, int> kv in titles) ts.Add("「" + kv.Key + "」" + kv.Value);
		return "記録 " + sw.ElapsedMilliseconds + "ms・" + samples + " 回。応答なし " + noReply + " 回（" + (firstNoReply < 0 ? "-" : firstNoReply + "～" + lastNoReply + "ms") + "、続いた最長 " + longest + "ms）。IsHungAppWindow " + hung + " 回。砂時計 " + waitCursor + " 回。見えた窓: " + string.Join("、", ts.ToArray());
	}
}
