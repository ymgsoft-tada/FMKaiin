// コマンドを、利用者に見えない専用のデスクトップで実行する（検査の画面を利用者の画面に出さず、フォーカスも取らないため）。
//
// 使い方: QaHidden.exe [--limit <名前> <数>] <実行ファイル> [引数…]
//   利用者の作業を遅くしないように、優先度を「通常以下」、使う CPU を 4 個までにして動かす（子のプロセスにも効く）。
//   --limit を付けると、同じ名前のものは、この PC 全体で <数> 個までしか同時に動かない。空くまで待つ。
//   標準出力・標準エラー・終了コードは、実行したコマンドのものがそのまま返る。
//   コマンドが起こした子のプロセスも同じデスクトップで動き、QaHidden が終わる（止められる）と一緒に終わる。
//   上限は、流している途中でも qa-load.sh で変えられる（%TEMP%/FMKaiinQaLimits.txt に「run の数 CPU の数」を書く）。
//   CPU の数は、動いているものにも数秒で効く。run の数は、待っているものと次から始めるものに効く。
//   見えないデスクトップを作れないときは、何も実行せずに終了コード 90 で止まる。
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

internal static class QaHidden
{
	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	private struct STARTUPINFO
	{
		public int cb;
		public string lpReserved, lpDesktop, lpTitle;
		public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
		public short wShowWindow, cbReserved2;
		public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct PROCESS_INFORMATION
	{
		public IntPtr hProcess, hThread;
		public int dwProcessId, dwThreadId;
	}

	[DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern IntPtr CreateDesktopW(string name, IntPtr device, IntPtr devmode, int flags, uint access, IntPtr sa);
	[DllImport("user32.dll")]
	private static extern bool CloseDesktop(IntPtr h);
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
	private static extern bool CreateProcessW(string app, StringBuilder cmd, IntPtr pa, IntPtr ta, bool inherit, uint flags, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);
	[DllImport("kernel32.dll")]
	private static extern IntPtr GetStdHandle(int n);
	[DllImport("kernel32.dll")]
	private static extern bool SetHandleInformation(IntPtr h, int mask, int flags);
	[DllImport("kernel32.dll")]
	private static extern uint WaitForSingleObject(IntPtr h, uint ms);
	[DllImport("kernel32.dll")]
	private static extern bool GetExitCodeProcess(IntPtr h, out int code);
	[DllImport("kernel32.dll")]
	private static extern bool TerminateProcess(IntPtr h, uint code);
	[DllImport("kernel32.dll")]
	private static extern uint ResumeThread(IntPtr h);
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
	private static extern IntPtr CreateJobObjectW(IntPtr sa, string name);
	[DllImport("kernel32.dll")]
	private static extern bool SetInformationJobObject(IntPtr job, int cls, IntPtr info, int size);
	[DllImport("kernel32.dll")]
	private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);

	private static string Quote(string s)
	{
		if (s.Length > 0 && s.IndexOfAny(new char[] { ' ', '\t', '"' }) < 0) { return s; }
		StringBuilder b = new StringBuilder("\"");
		int slashes = 0;
		foreach (char c in s)
		{
			if (c == '\\') { slashes++; continue; }
			b.Append('\\', c == '"' ? slashes * 2 + 1 : slashes);
			slashes = 0;
			b.Append(c);
		}
		b.Append('\\', slashes * 2).Append('"');
		return b.ToString();
	}

	private static int Fail(string what)
	{
		Console.Error.WriteLine("QaHidden: " + what + "（エラー " + Marshal.GetLastWin32Error() + "）。何も実行していません。");
		return 90;
	}

	// 上限を変えるファイルの、index 番目の数。無ければ fallback
	private static int Limit(int index, int fallback)
	{
		try
		{
			string[] v = File.ReadAllText(Path.Combine(Path.GetTempPath(), "FMKaiinQaLimits.txt")).Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
			int n;
			return v.Length > index && int.TryParse(v[index], out n) == true && n >= 0 ? n : fallback;
		}
		catch (IOException)
		{
			return fallback;
		}
	}

	// 同時に動く数の枠。枠のファイルを排他で開いて取る（プロセスが落ちても、OS が閉じるので残らない）
	private static FileStream TakeSlot(string name, int count)
	{
		while (true)
		{
			int limit = name == "run" ? Limit(0, count) : count;
			for (int i = 0; i < limit; i++)
			{
				try
				{
					return new FileStream(Path.Combine(Path.GetTempPath(), "FMKaiinQaSlot_" + name + i + ".lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
				}
				catch (IOException)
				{
				}
			}
			Thread.Sleep(300);
		}
	}

	// 後ろのほうの CPU を、上限の数だけ使う
	private static long CpuMask()
	{
		int cpus = Math.Min(Environment.ProcessorCount, IntPtr.Size * 8 - 1);
		long mask = 0;
		for (int i = Math.Max(0, cpus - Math.Max(1, Limit(1, 4))); i < cpus; i++) { mask |= 1L << i; }
		return mask;
	}

	private static int Main(string[] args)
	{
		FileStream slot = null;
		int count;
		if (args.Length > 3 && args[0] == "--limit" && int.TryParse(args[2], out count) == true && count > 0)
		{
			slot = TakeSlot(args[1], count);
			string[] rest = new string[args.Length - 3];
			Array.Copy(args, 3, rest, 0, rest.Length);
			args = rest;
		}
		if (args.Length == 0) { Console.Error.WriteLine("使い方: QaHidden.exe <実行ファイル> [引数…]"); return 90; }

		string name = "FMKaiinQa_" + Guid.NewGuid().ToString("N");
		IntPtr desk = CreateDesktopW(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000 /* GENERIC_ALL */, IntPtr.Zero);
		if (desk == IntPtr.Zero) { return Fail("見えないデスクトップを作れません"); }

		IntPtr job = CreateJobObjectW(IntPtr.Zero, null);
		int size = IntPtr.Size == 8 ? 144 : 112; // JOBOBJECT_EXTENDED_LIMIT_INFORMATION
		IntPtr info = Marshal.AllocHGlobal(size);
		for (int i = 0; i < size; i++) { Marshal.WriteByte(info, i, 0); }
		// KILL_ON_JOB_CLOSE、AFFINITY、PRIORITY_CLASS
		Marshal.WriteInt32(info, 16, 0x2000 | 0x10 | 0x20);
		long mask = CpuMask();
		Marshal.WriteIntPtr(info, IntPtr.Size == 8 ? 48 : 32, new IntPtr(mask));
		Marshal.WriteInt32(info, IntPtr.Size == 8 ? 56 : 36, 0x4000 /* BELOW_NORMAL */);
		if (SetInformationJobObject(job, 9, info, size) == false) { return Fail("ジョブを設定できません"); }

		StringBuilder cmd = new StringBuilder();
		foreach (string a in args) { cmd.Append(cmd.Length > 0 ? " " : "").Append(Quote(a)); }

		STARTUPINFO si = new STARTUPINFO();
		si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
		si.lpDesktop = "WinSta0\\" + name;
		si.dwFlags = 0x100; // STARTF_USESTDHANDLES
		si.hStdInput = GetStdHandle(-10);
		si.hStdOutput = GetStdHandle(-11);
		si.hStdError = GetStdHandle(-12);
		SetHandleInformation(si.hStdInput, 1, 1);
		SetHandleInformation(si.hStdOutput, 1, 1);
		SetHandleInformation(si.hStdError, 1, 1);

		PROCESS_INFORMATION pi;
		if (CreateProcessW(null, cmd, IntPtr.Zero, IntPtr.Zero, true, 0x4 /* CREATE_SUSPENDED */, IntPtr.Zero, null, ref si, out pi) == false)
		{
			return Fail("起動できません: " + args[0]);
		}
		if (AssignProcessToJobObject(job, pi.hProcess) == false)
		{
			int r = Fail("ジョブに入れられません");
			TerminateProcess(pi.hProcess, 90);
			return r;
		}
		ResumeThread(pi.hThread);
		while (WaitForSingleObject(pi.hProcess, 2000) == 0x102 /* WAIT_TIMEOUT */)
		{
			// 途中で上限が変わったら、動いているものにも当てる
			long now = CpuMask();
			if (now != mask)
			{
				Marshal.WriteIntPtr(info, IntPtr.Size == 8 ? 48 : 32, new IntPtr(now));
				if (SetInformationJobObject(job, 9, info, size) == true) { mask = now; }
			}
		}
		int code;
		GetExitCodeProcess(pi.hProcess, out code);
		CloseDesktop(desk);
		if (slot != null) { slot.Dispose(); }
		return code;
	}
}
