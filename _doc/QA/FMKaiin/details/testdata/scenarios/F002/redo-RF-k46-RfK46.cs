// K-46（QA-048）: データ復旧の後の再起動で、新しい FMKaiin.exe が開き直るかを、何回か流して数える。担当 RF。
//
// 使い方（QaHidden.exe から起こす。見えないデスクトップでないと止まる）:
//   QaHidden.exe RfK46.exe <ひな形のフォルダー> <作業の親フォルダー> <シナリオ> <回数> [見る秒数]
//   ひな形のフォルダー: FMKaiin の bin/Debug の写しに、検査用の Data.db と UiDriver.exe（ふつうの検査のドライバー）を置いたもの。アプリの設定（環境変数 QA_…）は、起こす側が渡す
//   回ごとに、ひな形を <作業の親>/<回> へ写し、そこで UiDriver.exe を QA_REAL_MUTEX=1 で起こす（製品と同じ名前付きの二重起動の鍵を持つ）。
//   ドライバーの中のアプリが復旧して Application.Restart を呼ぶと、新しい FMKaiin.exe が起きる。それを外から見る:
//     起きた時刻、窓（見えるもの）の題、終わった時刻と終了コード。見る秒数のうちに窓が出たら「開き直った」として、その番号のプロセスを止める。
//   自分と子のプロセスを、入れ子のジョブ（閉じたら止める・扱われない例外で止める）に入れる。例外の画面（WER）は出ない。
// 作業の親の外には書かない。止めるのは、自分が起こした（その回のフォルダーの）プロセスだけ。
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal static class RfK46
{
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr CreateJobObjectW(IntPtr sa, string name);
	[DllImport("kernel32.dll")] private static extern bool SetInformationJobObject(IntPtr job, int cls, IntPtr info, int size);
	[DllImport("kernel32.dll")] private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
	[DllImport("kernel32.dll")] private static extern IntPtr GetCurrentProcess();
	[DllImport("user32.dll")] private static extern IntPtr GetThreadDesktop(int threadId);
	[DllImport("kernel32.dll")] private static extern int GetCurrentThreadId();
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetUserObjectInformationW(IntPtr h, int index, StringBuilder info, int length, out int needed);
	private delegate bool EnumProc(IntPtr hWnd, IntPtr lParam);
	[DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc proc, IntPtr lParam);
	[DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
	[DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder text, int max);

	private static int Main(string[] args)
	{
		Console.OutputEncoding = new UTF8Encoding(false);
		if (args.Length < 4) { Console.WriteLine("使い方: RfK46.exe <ひな形> <作業の親> <シナリオ> <回数> [見る秒数]"); return 2; }
		StringBuilder dn = new StringBuilder(256);
		int needed;
		if (GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), 2, dn, 512, out needed) == false || dn.ToString().StartsWith("QaHidden_", StringComparison.Ordinal) == false)
		{
			Console.WriteLine("見えないデスクトップではないので、動かしません（" + dn + "）。QaHidden.exe から起こしてください。");
			return 2;
		}
		string template = Path.GetFullPath(args[0]);
		string parent = Path.GetFullPath(args[1]);
		string scenario = Path.GetFullPath(args[2]);
		int count = int.Parse(args[3]);
		int watch = args.Length > 4 ? int.Parse(args[4]) : 60;
		if (template.Length < 10 || parent.Length < 10 || File.Exists(Path.Combine(template, "FMKaiin.exe")) == false || File.Exists(Path.Combine(template, "UiDriver.exe")) == false)
		{
			Console.WriteLine("ひな形のフォルダーに FMKaiin.exe と UiDriver.exe がありません: " + template);
			return 2;
		}

		// 入れ子のジョブ: 閉じたら止める（0x2000）・扱われない例外で止める（0x400。例外の画面を出さない）
		IntPtr job = CreateJobObjectW(IntPtr.Zero, null);
		int size = IntPtr.Size == 8 ? 144 : 112;
		IntPtr info = Marshal.AllocHGlobal(size);
		for (int i = 0; i < size; i++) { Marshal.WriteByte(info, i, 0); }
		Marshal.WriteInt32(info, 16, 0x2000 | 0x400);
		if (SetInformationJobObject(job, 9, info, size) == false || AssignProcessToJobObject(job, GetCurrentProcess()) == false)
		{
			Console.WriteLine("ジョブを作れませんでした（エラー " + Marshal.GetLastWin32Error() + "）。");
			return 2;
		}

		Dictionary<string, int> tally = new Dictionary<string, int>();
		for (int n = 1; n <= count; n++)
		{
			string work = Path.Combine(parent, n.ToString("00"));
			if (Directory.Exists(work)) { Console.WriteLine(n + ": 作業フォルダーがもうあります: " + work); return 2; }
			CopyDir(template, work);
			string outcome = OneRun(n, work, scenario, watch);
			int c;
			tally.TryGetValue(outcome, out c);
			tally[outcome] = c + 1;
		}
		Console.WriteLine("== まとめ（" + count + " 回）");
		foreach (KeyValuePair<string, int> kv in tally) { Console.WriteLine(kv.Key + ": " + kv.Value + " 回"); }
		return 0;
	}

	private static string OneRun(int n, string work, string scenario, int watch)
	{
		Stopwatch sw = Stopwatch.StartNew();
		ProcessStartInfo si = new ProcessStartInfo(Path.Combine(work, "UiDriver.exe"), "\"" + scenario + "\" result 600");
		si.UseShellExecute = false;
		si.WorkingDirectory = work;
		si.RedirectStandardOutput = true;
		si.EnvironmentVariables["QA_REAL_MUTEX"] = "1";
		Process driver = Process.Start(si);
		StringBuilder dlog = new StringBuilder();
		driver.OutputDataReceived += delegate (object s, DataReceivedEventArgs e) { if (e.Data != null) { lock (dlog) { dlog.AppendLine(e.Data); } } };
		driver.BeginOutputReadLine();

		long driverExit = -1;
		Dictionary<int, Process> seen = new Dictionary<int, Process>();
		Dictionary<int, long> seenAt = new Dictionary<int, long>();
		Dictionary<int, string> windows = new Dictionary<int, string>();
		Dictionary<int, long> windowAt = new Dictionary<int, long>();
		Dictionary<int, long> exitAt = new Dictionary<int, long>();
		long deadline = -1;
		string exe = Path.Combine(work, "FMKaiin.exe");
		while (true)
		{
			if (driverExit < 0 && driver.HasExited) { driverExit = sw.ElapsedMilliseconds; if (deadline < 0) { deadline = driverExit + watch * 1000L; } }
			foreach (Process p in Process.GetProcessesByName("FMKaiin"))
			{
				if (seen.ContainsKey(p.Id)) { continue; }
				string path = null;
				try { path = p.MainModule.FileName; IntPtr h = p.Handle; } catch (Exception) { }
				if (path == null || string.Equals(path, exe, StringComparison.OrdinalIgnoreCase) == false) { continue; }
				seen[p.Id] = p;
				seenAt[p.Id] = sw.ElapsedMilliseconds;
				if (deadline < 0 || deadline < sw.ElapsedMilliseconds + watch * 1000L) { deadline = sw.ElapsedMilliseconds + watch * 1000L; }
			}
			foreach (KeyValuePair<int, Process> kv in seen)
			{
				if (exitAt.ContainsKey(kv.Key) == false && kv.Value.HasExited) { exitAt[kv.Key] = sw.ElapsedMilliseconds; }
				if (windows.ContainsKey(kv.Key) == false && exitAt.ContainsKey(kv.Key) == false)
				{
					string t = VisibleTitles((uint)kv.Key);
					if (t.Length > 0) { windows[kv.Key] = t; windowAt[kv.Key] = sw.ElapsedMilliseconds; }
				}
			}
			bool allSettled = seen.Count > 0 && driverExit >= 0;
			foreach (int id in seen.Keys) { if (exitAt.ContainsKey(id) == false && windows.ContainsKey(id) == false) { allSettled = false; } }
			// 窓が出たら、すぐ止める（ほかの担当の tools/run-ui.sh は、FMKaiin.exe が動いている間は始まらないため、動かす時間を短くする）
			if (allSettled) { break; }
			if (deadline >= 0 && sw.ElapsedMilliseconds > deadline) { break; }
			if (sw.ElapsedMilliseconds > 900000) { break; }
			Thread.Sleep(5);
		}
		StringBuilder report = new StringBuilder();
		string outcome;
		if (driverExit < 0) { report.Append("ドライバーが終わらなかった。"); try { driver.Kill(); } catch (Exception) { } }
		if (seen.Count == 0)
		{
			outcome = "新しいプロセスが起きなかった";
		}
		else
		{
			List<string> kinds = new List<string>();
			foreach (KeyValuePair<int, Process> kv in seen)
			{
				int id = kv.Key;
				Process p = kv.Value;
				string w = windows.ContainsKey(id) ? windows[id] : "";
				if (p.HasExited == false)
				{
					string again = VisibleTitles((uint)id);
					if (again.Length > 0) { w = again; }
				}
				report.Append("[pid " + id + " 起きた " + seenAt[id] + " ms（ドライバーの終わり " + driverExit + " ms）");
				if (windowAt.ContainsKey(id)) { report.Append("、窓 " + windowAt[id] + " ms「" + w + "」"); }
				if (p.HasExited)
				{
					report.Append("、終わった " + (exitAt.ContainsKey(id) ? exitAt[id] : -1) + " ms 終了コード 0x" + p.ExitCode.ToString("X"));
					kinds.Add(p.ExitCode == 0 ? "何も出さずに終わった（終了コード 0）" : "落ちた（終了コード 0x" + p.ExitCode.ToString("X") + "）");
				}
				else
				{
					report.Append("、動いている → 止めた");
					kinds.Add(w.Length > 0 ? "開き直った（窓「" + w + "」）" : "動いているが窓が出ない");
					try { p.Kill(); p.WaitForExit(5000); } catch (Exception) { }
				}
				report.Append("] ");
			}
			outcome = string.Join(" / ", kinds.ToArray());
		}
		string err = Path.Combine(work, "err.log");
		if (File.Exists(err)) { report.Append("err.log " + new FileInfo(err).Length + " バイト。"); }
		string dl;
		lock (dlog) { dl = dlog.ToString(); }
		File.WriteAllText(Path.Combine(work, "driver.log"), dl, new UTF8Encoding(false));
		int ok = 0;
		foreach (string line in dl.Split('\n')) { if (line.StartsWith("ok ")) { ok++; } }
		string lastNg = "";
		foreach (string line in dl.Split('\n')) { if (line.StartsWith("NG ")) { lastNg = line.Trim(); } }
		Console.WriteLine(n + ": " + outcome + " ／ ドライバー ok " + ok + " 行 " + lastNg + " ／ " + report);
		return outcome.Replace("「", "").Replace("」", "");
	}

	private static string VisibleTitles(uint pid)
	{
		List<string> list = new List<string>();
		EnumWindows(delegate (IntPtr h, IntPtr l)
		{
			uint owner;
			GetWindowThreadProcessId(h, out owner);
			if (owner == pid && IsWindowVisible(h))
			{
				StringBuilder t = new StringBuilder(256);
				GetWindowTextW(h, t, 256);
				list.Add(t.ToString());
			}
			return true;
		}, IntPtr.Zero);
		return string.Join("|", list.ToArray());
	}

	private static void CopyDir(string from, string to)
	{
		Directory.CreateDirectory(to);
		foreach (string f in Directory.GetFiles(from)) { File.Copy(f, Path.Combine(to, Path.GetFileName(f))); }
		foreach (string d in Directory.GetDirectories(from)) { CopyDir(d, Path.Combine(to, Path.GetFileName(d))); }
	}
}
