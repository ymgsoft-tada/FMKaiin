// 「できなかったこと」の確かめ（担当 FH）で足した命令。QaCommands.cs の QaRun が順に呼ぶ（組み込みは add-qa-commands.js）。
//   drop-files <欄> <パス>[|<パス>…]   ファイルを落としたときの受け口の処理（OnDragEnter → OnDragDrop）を呼ぶ。マウスは動かさない
//   mouse-click <欄>                    欄のまん中の点でいちばん手前にある窓へ、左ボタンの押す・離すのメッセージを送る。マウスは動かさない
//   ime-commit <欄> <文字>[|<読み>]           IME の変換中の文字列を入れて確定させる（ImmSetCompositionString → CPS_COMPLETE）。キーは送らない
//   fake-now <yyyy/MM/dd HH:mm:ss>      このプロセスの中だけ、今の日時をずらす（GetSystemTimeAsFileTime の入口を書き換える）。PC の時計は変えない
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	[DllImport("imm32.dll")] private static extern IntPtr ImmGetContext(IntPtr hWnd);
	[DllImport("imm32.dll")] private static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr hIMC);
	[DllImport("imm32.dll")] private static extern bool ImmGetOpenStatus(IntPtr hIMC);
	[DllImport("imm32.dll")] private static extern bool ImmSetOpenStatus(IntPtr hIMC, bool open);
	[DllImport("imm32.dll", CharSet = CharSet.Unicode)] private static extern bool ImmSetCompositionStringW(IntPtr hIMC, int index, string comp, int compLen, string read, int readLen);
	[DllImport("imm32.dll")] private static extern bool ImmNotifyIME(IntPtr hIMC, int action, int index, int value);
	[DllImport("imm32.dll")] private static extern IntPtr ImmGetDefaultIMEWnd(IntPtr hWnd);
	[DllImport("imm32.dll")] private static extern int ImmGetProperty(IntPtr hkl, int index);
	[DllImport("user32.dll")] private static extern IntPtr GetKeyboardLayout(int thread);
	[DllImport("user32.dll", EntryPoint = "PostMessageW")] private static extern bool FhPostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	[DllImport("kernel32.dll", CharSet = CharSet.Ansi, EntryPoint = "GetProcAddress")] private static extern IntPtr FhGetProcAddress(IntPtr module, string name);
	[DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandleW(string name);
	[DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Point p);
	[DllImport("user32.dll")] private static extern bool ScreenToClient(IntPtr hWnd, ref Point p);
	[DllImport("kernel32.dll")] private static extern IntPtr VirtualAlloc(IntPtr addr, UIntPtr size, uint type, uint protect);
	[DllImport("kernel32.dll")] private static extern bool VirtualProtect(IntPtr addr, UIntPtr size, uint protect, out uint old);
	[DllImport("kernel32.dll")] private static extern bool FlushInstructionCache(IntPtr process, IntPtr addr, UIntPtr size);
	[DllImport("kernel32.dll", EntryPoint = "GetCurrentProcess")] private static extern IntPtr FhGetCurrentProcess();

	private static IntPtr _fhStub = IntPtr.Zero;

	private static bool QaRunFh(string cmd, string arg, out string note)
	{
		string a, b;
		Split(arg, out a, out b);
		note = null;
		switch (cmd)
		{
			case "drop-files": note = FhDropFiles(a, b); return true;
			case "mouse-click": note = FhMouseClick(arg); return true;
			case "ime-commit":
				{
					string[] tr = b.Split(new char[] { (char)124 });
					note = FhImeCommit(a, QaUnescape(tr[0]), tr.Length > 1 ? QaUnescape(tr[1]) : null);
					return true;
				}
			case "fake-now": note = FhFakeNow(arg); return true;
		}
		return false;
	}

	private static string FhDropFiles(string name, string list)
	{
		Control ctl = ControlOf(name);
		string[] paths = list.Split('|');
		string result = null;
		Ui(Current(), delegate ()
		{
			DataObject data = new DataObject(DataFormats.FileDrop, paths);
			Point p = ctl.PointToScreen(new Point(3, 3));
			DragEventArgs e = new DragEventArgs(data, 0, p.X, p.Y, DragDropEffects.All, DragDropEffects.None);
			BindingFlags f = BindingFlags.Instance | BindingFlags.NonPublic;
			typeof(Control).GetMethod("OnDragEnter", f).Invoke(ctl, new object[] { e });
			string effect = e.Effect.ToString();
			if (e.Effect != DragDropEffects.None)
			{
				typeof(Control).GetMethod("OnDragDrop", f).Invoke(ctl, new object[] { e });
			}
			result = "AllowDrop=" + ctl.AllowDrop + " 受け付け=" + effect + " → 「" + ctl.Text + "」";
		});
		return result;
	}

	private static string FhMouseClick(string name)
	{
		Control ctl = ControlOf(name);
		IntPtr h = IntPtr.Zero, hit = IntPtr.Zero;
		string state = null;
		Point client = new Point(0, 0);
		Ui(Current(), delegate ()
		{
			h = ctl.Handle;
			Point screen = ctl.PointToScreen(new Point(ctl.Width / 2, ctl.Height / 2));
			hit = WindowFromPoint(screen);
			Control top = Control.FromChildHandle(hit);
			client = screen;
			ScreenToClient(hit, ref client);
			state = "Visible=" + ctl.Visible + " Enabled=" + ctl.Enabled + " TabStop=" + ctl.TabStop + " 位置=" + ctl.Bounds + " その点の手前の窓=" + (hit == h ? "この欄" : (top == null ? "ほかの窓" : (top.Name.Length > 0 ? top.Name : top.GetType().Name)));
		});
		IntPtr pos = (IntPtr)((client.Y << 16) | (client.X & 0xFFFF));
		FhPostMessage(hit, 0x0201 /* WM_LBUTTONDOWN */, (IntPtr)1, pos);
		FhPostMessage(hit, 0x0202 /* WM_LBUTTONUP */, IntPtr.Zero, pos);
		Thread.Sleep(300);
		return state + " → フォーカス: " + QaFocus();
	}

	private static string FhImeCommit(string name, string text, string reading)
	{
		Control ctl = ControlOf(name);
		string result = null;
		Ui(Current(), delegate ()
		{
			ctl.Select();
			IntPtr hwnd = ctl.Handle;
			IntPtr hkl = GetKeyboardLayout(0);
			int prop = ImmGetProperty(hkl, 4 /* IGP_PROPERTY */);
			int setcomp = ImmGetProperty(hkl, 0x14 /* IGP_SETCOMPSTR */);
			IntPtr himc = ImmGetContext(hwnd);
			StringBuilder sb = new StringBuilder();
			sb.Append("配列=" + hkl.ToInt64().ToString("X") + " IME の窓=" + (ImmGetDefaultIMEWnd(hwnd) != IntPtr.Zero) + " 性質=" + prop.ToString("X") + " 設定できる文字列=" + setcomp.ToString("X") + " 文脈=" + (himc != IntPtr.Zero));
			if (himc != IntPtr.Zero)
			{
				bool wasOpen = ImmGetOpenStatus(himc);
				bool open = ImmSetOpenStatus(himc, true);
				bool set = ImmSetCompositionStringW(himc, 9 /* SCS_SETSTR */, text, text.Length * 2, reading, reading == null ? 0 : reading.Length * 2);
				bool done = ImmNotifyIME(himc, 0x15 /* NI_COMPOSITIONSTR */, 1 /* CPS_COMPLETE */, 0);
				sb.Append(" 開いていた=" + wasOpen + " 開く=" + open + " 入れる=" + set + " 確定=" + done);
				ImmReleaseContext(hwnd, himc);
			}
			Application.DoEvents();
			sb.Append(" → 「" + ctl.Text + "」（" + ctl.Text.Length + " 字） ImeMode=" + ctl.ImeMode);
			result = sb.ToString();
		});
		return result;
	}

	/// <summary>
	/// このプロセスの中だけ、今の日時をずらす。GetSystemTimeAsFileTime（.NET の DateTime.Now のもと）の入口を、
	/// 共有のページから時刻を読んで差を足す小さな機械語へ飛ばす。32 ビットのプロセスだけ。PC の時計は変えない。
	/// </summary>
	private static string FhFakeNow(string arg)
	{
		if (IntPtr.Size != 4) { throw new ScenarioException("fake-now は 32 ビットのプロセスでだけ使えます。"); }
		DateTime target = DateTime.ParseExact(arg.Trim(), "yyyy/MM/dd HH:mm:ss", CultureInfo.InvariantCulture);
		// 本当の今（共有のページの SystemTime。書き換えた入口を通らない）
		long real;
		while (true)
		{
			int hi1 = Marshal.ReadInt32((IntPtr)0x7FFE0018);
			int lo = Marshal.ReadInt32((IntPtr)0x7FFE0014);
			int hi2 = Marshal.ReadInt32((IntPtr)0x7FFE001C);
			if (hi1 == hi2) { real = ((long)hi1 << 32) | (uint)lo; break; }
		}
		long offset = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(target, DateTimeKind.Unspecified), TimeZoneInfo.Local).ToFileTimeUtc() - real;
		byte[] lo4 = BitConverter.GetBytes((uint)(offset & 0xFFFFFFFF));
		byte[] hi4 = BitConverter.GetBytes((uint)((ulong)offset >> 32));
		List<byte> code = new List<byte>();
		code.AddRange(new byte[] { 0x8B, 0x4C, 0x24, 0x04 });                 // mov ecx,[esp+4]
		code.AddRange(new byte[] { 0x8B, 0x15, 0x18, 0x00, 0xFE, 0x7F });     // mov edx,[7FFE0018]
		code.AddRange(new byte[] { 0xA1, 0x14, 0x00, 0xFE, 0x7F });           // mov eax,[7FFE0014]
		code.AddRange(new byte[] { 0x3B, 0x15, 0x1C, 0x00, 0xFE, 0x7F });     // cmp edx,[7FFE001C]
		code.AddRange(new byte[] { 0x75, 0xED });                             // jne （読み直す）
		code.Add(0x05); code.AddRange(lo4);                                   // add eax,差の下位
		code.AddRange(new byte[] { 0x81, 0xD2 }); code.AddRange(hi4);         // adc edx,差の上位
		code.AddRange(new byte[] { 0x89, 0x01 });                             // mov [ecx],eax
		code.AddRange(new byte[] { 0x89, 0x51, 0x04 });                       // mov [ecx+4],edx
		code.AddRange(new byte[] { 0xC2, 0x04, 0x00 });                       // ret 4
		StringBuilder sb = new StringBuilder();
		string before = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss");
		if (_fhStub == IntPtr.Zero)
		{
			IntPtr stub = VirtualAlloc(IntPtr.Zero, (UIntPtr)64, 0x3000, 0x40);
			if (stub == IntPtr.Zero) { throw new ScenarioException("機械語の置き場を取れません。"); }
			Marshal.Copy(code.ToArray(), 0, stub, code.Count);
			HashSet<long> done = new HashSet<long>();
			foreach (string fn in new string[] { "GetSystemTimeAsFileTime", "GetSystemTimePreciseAsFileTime" })
			{
				foreach (string module in new string[] { "kernelbase.dll", "kernel32.dll" })
				{
					IntPtr mh = GetModuleHandleW(module);
					IntPtr addr = mh == IntPtr.Zero ? IntPtr.Zero : FhGetProcAddress(mh, fn);
					if (addr == IntPtr.Zero || done.Add(addr.ToInt64()) == false) { continue; }
					byte[] jmp = new byte[5];
					jmp[0] = 0xE9;
					BitConverter.GetBytes((int)(stub.ToInt64() - (addr.ToInt64() + 5))).CopyTo(jmp, 1);
					uint old;
					if (VirtualProtect(addr, (UIntPtr)5, 0x40, out old) == false) { throw new ScenarioException("入口を書き換えられません: " + fn); }
					Marshal.Copy(jmp, 0, addr, 5);
					VirtualProtect(addr, (UIntPtr)5, old, out old);
					FlushInstructionCache(FhGetCurrentProcess(), addr, (UIntPtr)5);
					sb.Append(module + "!" + fn + " ");
				}
			}
			_fhStub = stub;
		}
		else
		{
			Marshal.Copy(code.ToArray(), 0, _fhStub, code.Count);
			sb.Append("（差を入れ直した） ");
		}
		return sb.ToString() + before + " → " + DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss") + " / Today " + DateTime.Today.ToString("yyyy/MM/dd");
	}
}
