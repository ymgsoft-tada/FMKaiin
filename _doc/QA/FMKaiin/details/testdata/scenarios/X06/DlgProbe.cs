// X06 の対照: FMKaiin を使わずに、Windows の「名前を付けて保存」の画面を開いて取り消すだけを繰り返し、
// プロセスのハンドル・USER・GDI・Private の量を記録する。保存の画面でハンドルが増えるのが、製品の作りによるものか、
// OS（と見えないデスクトップ）によるものかを分けるためのもの。
// 使い方: QaHidden.exe DlgProbe.exe <回数> <何回ごとに記録するか> <記録のファイル> [save|open|oldsave] [owner|noowner]
//   oldsave は AutoUpgradeEnabled を false にした古い形の保存の画面
//   必ず QaHidden.exe 経由で、見えないデスクトップで動かす。ファイルは何も保存しない（必ず取り消す）。
using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static class DlgProbe
{
	[DllImport("user32.dll")] private static extern uint GetGuiResources(IntPtr h, uint flags);
	[DllImport("user32.dll")] private static extern bool PostMessage(IntPtr h, int m, IntPtr w, IntPtr l);
	[DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassNameW(IntPtr h, StringBuilder sb, int n);
	[DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
	private delegate bool EnumProc(IntPtr h, IntPtr l);
	[DllImport("user32.dll")] private static extern bool EnumWindows(EnumProc p, IntPtr l);

	[STAThread]
	private static int Main(string[] args)
	{
		if (args.Length < 3 || string.IsNullOrWhiteSpace(args[2]))
		{
			Console.Error.WriteLine("引数: <回数> <何回ごと> <記録のファイル> [save|open] [owner|noowner]");
			return 2;
		}
		int count = int.Parse(args[0]);
		int every = int.Parse(args[1]);
		string log = Path.GetFullPath(args[2]);
		bool open = args.Length > 3 && args[3] == "open";
		bool old = args.Length > 3 && args[3] == "oldsave";
		bool owner = !(args.Length > 4 && args[4] == "noowner");

		// 取り消し役: 自分のプロセスの #32770 が見えたら、0.8 秒待って取り消す（検査の道具の filedialog cancel と同じ間合い）
		uint me = (uint)Process.GetCurrentProcess().Id;
		Thread canceller = new Thread(delegate ()
		{
			while (true)
			{
				IntPtr found = IntPtr.Zero;
				EnumWindows(delegate (IntPtr h, IntPtr l)
				{
					uint pid; GetWindowThreadProcessId(h, out pid);
					StringBuilder sb = new StringBuilder(64); GetClassNameW(h, sb, 64);
					if (pid == me && sb.ToString() == "#32770" && IsWindowVisible(h)) { found = h; return false; }
					return true;
				}, IntPtr.Zero);
				if (found != IntPtr.Zero)
				{
					Thread.Sleep(800);
					PostMessage(found, 0x0111, (IntPtr)2, IntPtr.Zero);
					Thread.Sleep(300);
				}
				Thread.Sleep(100);
			}
		});
		canceller.IsBackground = true;
		canceller.Start();

		Form form = new Form();
		form.Text = "DlgProbe";
		form.Show();
		Application.DoEvents();

		using (StreamWriter w = new StreamWriter(log, false, new UTF8Encoding(false)))
		{
			w.WriteLine("# 回\tUSER\tGDI\tハンドル\tPrivate(KB)\tスレッド\t種類 " + (open ? "open" : old ? "oldsave" : "save") + (owner ? " owner" : " noowner"));
			Write(w, 0);
			for (int i = 1; i <= count; i++)
			{
				using (FileDialog fd = open ? (FileDialog)new OpenFileDialog() : new SaveFileDialog())
				{
					fd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
					fd.FileName = "probe.xlsx";
					fd.Filter = "Excel|*.xlsx";
					fd.Title = "保存先を指定してください。";
					fd.RestoreDirectory = true;
					if (old) { fd.AutoUpgradeEnabled = false; }
					if (owner) { fd.ShowDialog(form); } else { fd.ShowDialog(); }
				}
				Application.DoEvents();
				if (i % every == 0)
				{
					Write(w, i);
				}
			}
		}
		form.Close();
		return 0;
	}

	private static void Write(StreamWriter w, int i)
	{
		GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
		using (Process p = Process.GetCurrentProcess())
		{
			w.WriteLine(i + "\t" + GetGuiResources(p.Handle, 1) + "\t" + GetGuiResources(p.Handle, 0) + "\t" + p.HandleCount + "\t" + p.PrivateMemorySize64 / 1024 + "\t" + p.Threads.Count);
			w.Flush();
		}
	}
}
