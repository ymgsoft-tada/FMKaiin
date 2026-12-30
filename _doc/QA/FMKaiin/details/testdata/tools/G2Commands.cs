// 担当 G2 が足した命令（2026-12-30-2 の回）。
//   fake-monitor <幅> <高さ> <作業領域の高さ>
//     このプロセスの中だけ、ディスプレイの大きさと作業領域を、その値に見せる（user32!GetMonitorInfoW の入口を書き換える）。
//     どのディスプレイも (0,0)-(幅,高さ) の主のディスプレイで、作業領域は (0,0)-(幅,作業領域の高さ) になる。
//     倍率を上げた小さい画面で、作業領域に収まらない画面の扱い（FormFrame2.fitToWorkingArea、QA-054）を確かめるためのもの。
//     PC の表示の設定は変えない。戻す命令は無いので、シナリオを分ける。32 ビットのプロセスだけ
//   scroll-to <x> <y>
//     操作の対象の画面のスクロールの位置を変える（AutoScrollPosition）。大きい値で端まで動く
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static partial class UiDriver
{
	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate bool G2MonitorInfoFn(IntPtr monitor, IntPtr info);

	[DllImport("kernel32.dll", CharSet = CharSet.Ansi, EntryPoint = "GetProcAddress")] private static extern IntPtr G2GetProcAddress(IntPtr module, string name);
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetModuleHandleW")] private static extern IntPtr G2GetModuleHandle(string name);
	[DllImport("kernel32.dll", EntryPoint = "VirtualProtect")] private static extern bool G2VirtualProtect(IntPtr addr, UIntPtr size, uint protect, out uint old);
	[DllImport("kernel32.dll", EntryPoint = "FlushInstructionCache")] private static extern bool G2FlushInstructionCache(IntPtr process, IntPtr addr, UIntPtr size);
	[DllImport("kernel32.dll", EntryPoint = "GetCurrentProcess")] private static extern IntPtr G2GetCurrentProcess();

	// 書き換えた入口から呼ばれるので、ごみ集めで消えないように持っておく
	private static G2MonitorInfoFn _g2Hook;
	private static int _g2Width, _g2Height, _g2WorkHeight;
	private static int _g2Calls;

	private static bool QaRunG2(string cmd, string arg, out string note)
	{
		note = null;
		if (cmd == "scroll-to")
		{
			// scroll-to <x> <y>   操作の対象の画面（AutoScroll）のスクロールの位置を変える。大きい値を書くと、いちばん端まで動く
			string[] q = arg.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			Form form = Current();
			string result = null;
			Ui(form, delegate ()
			{
				form.AutoScrollPosition = new System.Drawing.Point(int.Parse(q[0]), int.Parse(q[1]));
				result = "位置: " + form.AutoScrollPosition + "、縦 " + form.VerticalScroll.Value + "/" + form.VerticalScroll.Maximum + "、横 " + form.HorizontalScroll.Value + "/" + form.HorizontalScroll.Maximum;
			});
			note = result;
			return true;
		}
		if (cmd != "fake-monitor")
		{
			return false;
		}
		if (IntPtr.Size != 4) { throw new ScenarioException("fake-monitor は 32 ビットのプロセスでだけ使えます。"); }
		string[] p = arg.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
		if (p.Length != 3) { throw new ScenarioException("fake-monitor <幅> <高さ> <作業領域の高さ>"); }
		_g2Width = int.Parse(p[0]);
		_g2Height = int.Parse(p[1]);
		_g2WorkHeight = int.Parse(p[2]);
		if (_g2Hook == null)
		{
			_g2Hook = G2MonitorInfo;
			IntPtr target = Marshal.GetFunctionPointerForDelegate(_g2Hook);
			IntPtr addr = G2GetProcAddress(G2GetModuleHandle("user32.dll"), "GetMonitorInfoW");
			if (addr == IntPtr.Zero) { throw new ScenarioException("GetMonitorInfoW が見つかりません。"); }
			byte[] jmp = new byte[5];
			jmp[0] = 0xE9;
			BitConverter.GetBytes((int)(target.ToInt64() - (addr.ToInt64() + 5))).CopyTo(jmp, 1);
			uint old;
			if (G2VirtualProtect(addr, (UIntPtr)5, 0x40, out old) == false) { throw new ScenarioException("入口を書き換えられません。"); }
			Marshal.Copy(jmp, 0, addr, 5);
			G2VirtualProtect(addr, (UIntPtr)5, old, out old);
			G2FlushInstructionCache(G2GetCurrentProcess(), addr, (UIntPtr)5);
		}
		note = "ディスプレイ " + _g2Width + "×" + _g2Height + "、作業領域 " + _g2Width + "×" + _g2WorkHeight
			+ "。いまの Screen.PrimaryScreen.WorkingArea: " + System.Windows.Forms.Screen.PrimaryScreen.WorkingArea
			+ "、Screen.FromPoint(0,0).WorkingArea: " + System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(0, 0)).WorkingArea;
		return true;
	}

	/// <summary>GetMonitorInfoW の代わり。MONITORINFO（40 バイト）と MONITORINFOEXW（104 バイト）を埋める。</summary>
	private static bool G2MonitorInfo(IntPtr monitor, IntPtr info)
	{
		_g2Calls++;
		if (info == IntPtr.Zero) { return false; }
		int size = Marshal.ReadInt32(info);
		if (size < 40) { return false; }
		int[] rect = { 0, 0, _g2Width, _g2Height, 0, 0, _g2Width, _g2WorkHeight, 1 };
		for (int i = 0; i < rect.Length; i++)
		{
			Marshal.WriteInt32(info, 4 + i * 4, rect[i]);
		}
		if (size >= 104)
		{
			string device = "\\\\.\\DISPLAY1";
			for (int i = 0; i < 32; i++)
			{
				Marshal.WriteInt16(info, 40 + i * 2, i < device.Length ? device[i] : '\0');
			}
		}
		return true;
	}
}
