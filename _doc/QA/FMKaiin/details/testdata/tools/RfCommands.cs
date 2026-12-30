// 2026-12-29 の回のやり直し（担当 RF）で足した命令。QaCommands.cs の QaRun が順に呼ぶ（組み込みは add-qa-commands.js）。
//   preview-ready [秒]           プレビューが、全ページの並びを作り終え、いまのページを画面に描き終え、前もって作る PDF（全ページ）を書き終えるまで待つ
//   preview-walk                 プレビューで、2 ページ目から最後まで「次のページ」を押し、ページごとに画面に描き終えるまで待つ
//   paste-at <欄> <位置>[:<字数>] <文字>   欄の途中（位置の字の前）に貼り付ける。字数を書くと、そこから字数分を選んで置き換える。規則は paste と同じ
//   printdlg-fake <all|some:<始め>-<終わり>|sel> <部数> <collate|nocollate> <保存先>   または printdlg-fake cancel（次の印刷の画面を取り消しで閉じる）
//                                次に出る印刷の画面（PrintDlgEx）を、利用者が範囲・部数を選んで「印刷」を押したことにして閉じる。
//                                出力は「Microsoft Print to PDF」で、保存先のファイルへ直に書く（保存先を聞く画面は出ない）。1 回だけ効く
//   printdlg-seen                印刷の画面に、アプリが渡した値（最小・最大のページ、フラグ、部数）と、返した値
//   rename <元> <先>             作業フォルダーの中のファイルの名前を変える（テンプレートが無いときを作る・戻す）。作業フォルダーの外は NG
//   wait-file <パス> [秒]        ファイルができて、書き終わる（大きさが 2 回続けて同じで、ほかに開いている者がいない）まで待つ
using System;
using System.Collections;
using System.Diagnostics;
using System.Drawing.Printing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	private static bool QaRunRf(string cmd, string arg, out string note)
	{
		string a, b;
		Split(arg, out a, out b);
		note = null;
		switch (cmd)
		{
			case "preview-ready": note = RfPreviewReady(arg.Length > 0 ? int.Parse(arg) : 120); return true;
			case "preview-walk": note = RfPreviewWalk(); return true;
			case "paste-at":
				{
					string pos, text;
					Split(b, out pos, out text);
					note = RfPasteAt(a, pos, QaUnescape(text));
					return true;
				}
			case "printdlg-fake": note = RfPrintDlgArm(arg); return true;
			case "printdlg-seen": note = _rfSeen ?? "（印刷の画面は、まだ出ていない）"; return true;
			case "rename": note = RfRename(a, b); return true;
			case "wait-file": note = RfWaitFile(a, b.Length > 0 ? int.Parse(b) : 120); return true;
		}
		return false;
	}

	private const BindingFlags RfAll = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private static object RfField(object target, string name)
	{
		for (Type t = target.GetType(); t != null; t = t.BaseType)
		{
			FieldInfo f = t.GetField(name, RfAll | BindingFlags.DeclaredOnly);
			if (f != null) { return f.GetValue(target); }
		}
		throw new ScenarioException(target.GetType().Name + " に、フィールド " + name + " がありません。");
	}

	private static Form RfPreview()
	{
		Form form = Current();
		if (form.GetType().Name != "FormReportPreview2") { throw new ScenarioException("操作の対象がプレビューではありません: " + form.GetType().Name); }
		return form;
	}

	/// <summary>
	/// 描き終わりを待つ。ページの並び（repInfo._pages）ができ、いまのページを画面に描き（ppc.Update で、残っている描き直しを済ませる）、
	/// 前もって作る PDF（repInfo._prepared。全ページを書く）が終わるまで。
	/// </summary>
	private static string RfPreviewReady(int seconds)
	{
		Form form = RfPreview();
		Stopwatch sw = Stopwatch.StartNew();
		object info = Field(form, "repInfo");
		int pages = -1;
		long builtAt = -1, paintedAt = -1;
		string prep;
		while (true)
		{
			bool built = false;
			Ui(form, delegate ()
			{
				IList list = RfField(info, "_pages") as IList;
				if (list == null) { return; }
				built = true;
				pages = list.Count;
				Control ppc = (Control)Field(form, "ppc");
				ppc.Update();
			});
			if (built)
			{
				if (builtAt < 0) { builtAt = sw.ElapsedMilliseconds; paintedAt = builtAt; }
				object p = RfField(info, "_prepared");
				if (p == null)
				{
					prep = "前もって作る PDF は無い";
					break;
				}
				ManualResetEventSlim done = (ManualResetEventSlim)RfField(p, "_finished");
				if (done.IsSet)
				{
					prep = "前もって作る PDF（全ページ）を書き終えた" + (RfField(p, "_pdf") == null ? "（中身なし: 捨てたか、作れなかった）" : "");
					break;
				}
			}
			if (sw.Elapsed.TotalSeconds > seconds) { throw new ScenarioException(seconds + " 秒待っても、描き終わりませんでした（ページの並び " + (builtAt >= 0 ? "済み" : "まだ") + "）。"); }
			Thread.Sleep(50);
		}
		return "ページ " + pages + "、画面に描いた " + paintedAt + " ms、" + prep + " " + sw.ElapsedMilliseconds + " ms";
	}

	/// <summary>「次のページ」のボタンの処理を最後のページまで呼び、ページごとに画面へ描き終えるまで待つ。</summary>
	private static string RfPreviewWalk()
	{
		Form form = RfPreview();
		object info = Field(form, "repInfo");
		MethodInfo next = FindMethod(form.GetType(), "btnPageNext_Click");
		int max = 0, shown = 0;
		long longest = 0;
		Stopwatch all = Stopwatch.StartNew();
		Ui(form, delegate () { max = (int)info.GetType().GetProperty("MaxPage").GetValue(info, null); });
		for (int i = 2; i <= max; i++)
		{
			Stopwatch one = Stopwatch.StartNew();
			int now = 0;
			Ui(form, delegate ()
			{
				next.Invoke(form, new object[] { null, EventArgs.Empty });
				((Control)Field(form, "ppc")).Update();
				now = (int)Field(form, "currentPage");
			});
			if (now != i) { throw new ScenarioException(i + " ページ目へ進めませんでした（いまのページ " + now + "）。"); }
			longest = Math.Max(longest, one.ElapsedMilliseconds);
			shown++;
		}
		return "全 " + max + " ページ。2 ページ目から " + shown + " ページを順に描いた。計 " + all.ElapsedMilliseconds + " ms、1 ページで最も長い " + longest + " ms";
	}

	/// <summary>欄の途中に貼り付ける。QaInput の貼り付けと同じ規則（InputFilter.Accept → ProcessInput → Paste）を、選んだ位置で通す。</summary>
	private static string RfPasteAt(string name, string pos, string text)
	{
		Control ctl = ControlOf(name);
		string[] p = pos.Split(':');
		int start = int.Parse(p[0]);
		int length = p.Length > 1 ? int.Parse(p[1]) : 0;
		string result = null;
		int caret = -1;
		Ui(Current(), delegate ()
		{
			ctl.Select();
			if (ctl.ContainsFocus == false) { throw new ScenarioException(name + " にフォーカスが移りません。"); }
			TextBox box = ctl as TextBox;
			if (box == null) { throw new ScenarioException(name + " は、貼り付けのできる欄ではありません。"); }
			if (start > box.TextLength) { throw new ScenarioException("位置 " + start + " は、中身（" + box.TextLength + " 字）より後ろです。"); }
			box.Select(start, length);
			object filter = Member(ctl, "InputFilter");
			string accepted = (string)FindMethod(filter.GetType(), "Accept").Invoke(filter,
				new object[] { text, box.Text, box.SelectionStart, box.SelectionLength, box.Multiline });
			if (accepted.Length > 0) { accepted = (string)FindMethod(ctl.GetType(), "ProcessInput").Invoke(ctl, new object[] { accepted }); }
			if (accepted.Length > 0) { box.Paste(accepted); }
			result = ctl.Text;
			caret = box.SelectionStart;
		});
		return "→ " + QaShow(result) + " カーソル " + caret;
	}

	// ---- 印刷の画面（PrintDlgExW）を、利用者が選んで「印刷」を押したことにする ----

	[UnmanagedFunctionPointer(CallingConvention.StdCall)]
	private delegate int RfPrintDlgExProc(IntPtr pd);
	private static readonly RfPrintDlgExProc _rfPrintDlgEx = RfPrintDlgEx;
	private static bool _rfHooked;
	private static string _rfMode, _rfFile, _rfSeen;
	private static int _rfFrom, _rfTo, _rfCopies;
	private static bool _rfCollate;

	[DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadLibraryW")] private static extern IntPtr RfLoadLibrary(string name);
	[DllImport("kernel32.dll", CharSet = CharSet.Ansi, EntryPoint = "GetProcAddress")] private static extern IntPtr RfGetProcAddress(IntPtr module, string name);
	[DllImport("kernel32.dll", EntryPoint = "VirtualProtect")] private static extern bool RfVirtualProtect(IntPtr addr, IntPtr size, uint protect, out uint old);

	private static string RfPrintDlgArm(string arg)
	{
		string[] v = arg.Split(new char[] { ' ' }, 4, StringSplitOptions.RemoveEmptyEntries);
		if (arg.Trim() == "cancel")
		{
			RfHook();
			_rfSeen = null;
			_rfFile = null;
			return "次の印刷の画面は、取り消しで閉じる";
		}
		if (v.Length != 4) { throw new ScenarioException("printdlg-fake <all|some:始め-終わり|sel> <部数> <collate|nocollate> <保存先>"); }
		if (IntPtr.Size != 4) { throw new ScenarioException("32 ビットのプロセスでだけ使えます。"); }
		string mode = v[0];
		if (mode.StartsWith("some:", StringComparison.Ordinal))
		{
			string[] r = mode.Substring(5).Split('-');
			_rfFrom = int.Parse(r[0]);
			_rfTo = int.Parse(r[1]);
			mode = "some";
		}
		else if (mode != "all" && mode != "sel")
		{
			throw new ScenarioException("範囲は all・some:始め-終わり・sel のどれかです: " + mode);
		}
		_rfCopies = int.Parse(v[1]);
		_rfCollate = v[2] == "collate";
		string full = Path.GetFullPath(v[3]);
		if (File.Exists(full)) { throw new ScenarioException("保存先にもうファイルがあります: " + full); }
		Directory.CreateDirectory(Path.GetDirectoryName(full));
		if (PrinterSettings.InstalledPrinters.Cast<string>().Contains(RfPrinter) == false) { throw new ScenarioException(RfPrinter + " がありません。"); }
		RfHook();
		_rfSeen = null;
		_rfMode = mode;
		_rfFile = full;
		return "次の印刷の画面で: " + mode + (mode == "some" ? " " + _rfFrom + "-" + _rfTo : "") + "、" + _rfCopies + " 部、" + (_rfCollate ? "部単位" : "ページ単位") + " → " + full;
	}

	private const string RfPrinter = "Microsoft Print to PDF";

	/// <summary>PrintDlgExW の入口を、RfPrintDlgEx へ飛ぶ命令に替える（1 回だけ）。</summary>
	private static void RfHook()
	{
		if (IntPtr.Size != 4) { throw new ScenarioException("32 ビットのプロセスでだけ使えます。"); }
		if (_rfHooked == true) { return; }
		IntPtr p = RfGetProcAddress(RfLoadLibrary("comdlg32.dll"), "PrintDlgExW");
		uint old;
		if (p == IntPtr.Zero || RfVirtualProtect(p, (IntPtr)5, 0x40, out old) == false) { throw new ScenarioException("PrintDlgExW の入口を書き換えられません。"); }
		Marshal.WriteByte(p, 0xE9);
		Marshal.WriteInt32(p, 1, Marshal.GetFunctionPointerForDelegate(_rfPrintDlgEx).ToInt32() - p.ToInt32() - 5);
		RfVirtualProtect(p, (IntPtr)5, old, out old);
		_rfHooked = true;
	}

	// PRINTDLGEX（32 ビット。どの欄も 4 バイト）の位置
	private const int PdFlags = 20, PdRanges = 32, PdMaxRanges = 36, PdRangeList = 40, PdMin = 44, PdMax = 48, PdCopies = 52, PdDevMode = 8, PdDevNames = 12, PdResult = 80;
	private const int PD_SELECTION = 0x1, PD_PAGENUMS = 0x2, PD_NOSELECTION = 0x4, PD_NOPAGENUMS = 0x8, PD_COLLATE = 0x10, PD_PRINTTOFILE = 0x20,
		PD_USEDEVMODECOPIESANDCOLLATE = 0x40000, PD_CURRENTPAGE = 0x400000;

	/// <summary>PrintDlgExW の代わり。画面は出さず、選んだ値を入れて「印刷」で閉じたことにする。値が仕掛けてなければ「取り消し」で閉じる。</summary>
	private static int RfPrintDlgEx(IntPtr pd)
	{
		try
		{
			int flags = Marshal.ReadInt32(pd, PdFlags);
			int min = Marshal.ReadInt32(pd, PdMin), max = Marshal.ReadInt32(pd, PdMax);
			int maxRanges = Marshal.ReadInt32(pd, PdMaxRanges);
			IntPtr ranges = Marshal.ReadIntPtr(pd, PdRangeList);
			StringBuilder sb = new StringBuilder();
			sb.Append("渡された値: Flags=0x" + flags.ToString("X") + " 最小=" + min + " 最大=" + max + " 部数=" + Marshal.ReadInt32(pd, PdCopies) + " 範囲の数=" + Marshal.ReadInt32(pd, PdRanges) + "/" + maxRanges);
			if (ranges != IntPtr.Zero && Marshal.ReadInt32(pd, PdRanges) > 0) { sb.Append(" 範囲=" + Marshal.ReadInt32(ranges, 0) + "-" + Marshal.ReadInt32(ranges, 4)); }
			sb.Append(" 選択した部分=" + ((flags & PD_NOSELECTION) == 0 ? "選べる" : "選べない") + " ページ指定=" + ((flags & PD_NOPAGENUMS) == 0 ? "選べる" : "選べない"));
			string file = _rfFile;
			_rfFile = null;
			if (file == null)
			{
				Marshal.WriteInt32(pd, PdResult, 0 /* PD_RESULT_CANCEL */);
				_rfSeen = sb.Append(" → 仕掛けが無いので取り消した").ToString();
				return 0;
			}
			// 本当の画面が受け付けない選び方は、取り消して知らせる
			string refuse = null;
			if (_rfMode == "sel" && (flags & PD_NOSELECTION) != 0) { refuse = "「選択した部分」は選べない"; }
			if (_rfMode == "some" && ((flags & PD_NOPAGENUMS) != 0 || maxRanges < 1 || _rfFrom < min || _rfTo > max || _rfFrom > _rfTo)) { refuse = "このページの範囲は画面が受け付けない"; }
			if (refuse != null)
			{
				Marshal.WriteInt32(pd, PdResult, 0);
				_rfSeen = sb.Append(" → " + refuse + "ので取り消した").ToString();
				return 0;
			}
			bool devCopies = (flags & PD_USEDEVMODECOPIESANDCOLLATE) != 0;
			PrinterSettings ps = new PrinterSettings();
			ps.PrinterName = RfPrinter;
			ps.PrintFileName = file;
			if (devCopies) { ps.Copies = (short)_rfCopies; ps.Collate = _rfCollate; }
			Marshal.WriteIntPtr(pd, PdDevMode, ps.GetHdevmode());
			Marshal.WriteIntPtr(pd, PdDevNames, ps.GetHdevnames());
			int f = flags & ~(PD_SELECTION | PD_PAGENUMS | PD_COLLATE | PD_CURRENTPAGE);
			if (_rfMode == "some")
			{
				f |= PD_PAGENUMS;
				Marshal.WriteInt32(pd, PdRanges, 1);
				Marshal.WriteInt32(ranges, 0, _rfFrom);
				Marshal.WriteInt32(ranges, 4, _rfTo);
			}
			else if (_rfMode == "sel")
			{
				f |= PD_SELECTION;
			}
			// 保存先をジョブに直に渡すため（本当の画面では、利用者はここを選べない。AllowPrintToFile = false）
			f |= PD_PRINTTOFILE;
			if (devCopies)
			{
				Marshal.WriteInt32(pd, PdCopies, 1);
			}
			else
			{
				Marshal.WriteInt32(pd, PdCopies, _rfCopies);
				if (_rfCollate) { f |= PD_COLLATE; }
			}
			Marshal.WriteInt32(pd, PdFlags, f);
			Marshal.WriteInt32(pd, PdResult, 1 /* PD_RESULT_PRINT */);
			_rfSeen = sb.Append(" → 返した値: Flags=0x" + f.ToString("X") + (devCopies ? "（部数は DEVMODE）" : "（部数は nCopies）")).ToString();
			return 0;
		}
		catch (Exception ex)
		{
			_rfSeen = (_rfSeen ?? "") + " 例外: " + ex;
			return unchecked((int)0x80004005);
		}
	}

	private static string RfRename(string from, string to)
	{
		string here = Path.GetFullPath(Directory.GetCurrentDirectory()).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
		string a = Path.GetFullPath(from), b = Path.GetFullPath(to);
		if (a.StartsWith(here, StringComparison.OrdinalIgnoreCase) == false || b.StartsWith(here, StringComparison.OrdinalIgnoreCase) == false) { throw new ScenarioException("作業フォルダーの外は扱いません: " + a + " → " + b); }
		if (File.Exists(a) == false) { throw new ScenarioException("ファイルがありません: " + a); }
		if (File.Exists(b)) { throw new ScenarioException("先にもうファイルがあります: " + b); }
		File.Move(a, b);
		return a.Substring(here.Length) + " → " + b.Substring(here.Length);
	}

	private static string RfWaitFile(string file, int seconds)
	{
		string full = Path.GetFullPath(file);
		long last = -1;
		for (int i = 0; i < seconds * 2; i++)
		{
			Thread.Sleep(500);
			if (File.Exists(full) == false) { continue; }
			long size = new FileInfo(full).Length;
			if (size > 0 && size == last)
			{
				try
				{
					using (new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.None)) { }
					return full + " " + size + " バイト";
				}
				catch (IOException)
				{
				}
			}
			last = size;
		}
		throw new ScenarioException(seconds + " 秒待っても、ファイルができませんでした: " + full);
	}
}
