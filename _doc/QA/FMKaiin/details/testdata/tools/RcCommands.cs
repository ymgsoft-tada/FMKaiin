// 担当 RC（K-21・H-11 のやり直し）が足した命令。IME の宣言（ImmGetContext など）は FhCommands.cs のものを使う。QaCommands.cs の QaRun が順に呼ぶ（組み込みは add-qa-commands.js）。
//   ime-fields <ファイル>                     いまの画面の入力欄（文字・数字・日付・コンボ・表）の規則を、タブ区切りでファイルに書く
//   ime-probe <欄> <型> <文字>[|<読み>]        IME の確定を、型を変えて起こし、欄が受け取った IME のメッセージと、部品が受け取った読みを返す
//       型: both  変換中の文字列と読みを両方入れて確定（FH の ime-commit と同じ）
//           comp  変換中の文字列だけ入れて確定（読みは IME に作らせる）
//           read  読みだけ入れて、IME に変換させてから確定
//           hira  読み（ひらがな）を変換中の文字列として入れて、IME に変換させてから確定
//           kana  both と同じだが、読みを半角カタカナにして入れる
//           msg   IME を通さず、確定したときに欄へ届くメッセージ（WM_IME_COMPOSITION の GCS_RESULTREADSTR）を、
//                 読みを入れた IME の文脈なしで欄へ直接送る（部品の受け口だけを確かめる。IME の作りは通らない）
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

internal static partial class UiDriver
{
	[DllImport("imm32.dll", CharSet = CharSet.Unicode, EntryPoint = "ImmGetCompositionStringW")] private static extern int RcImmGetCompositionString(IntPtr hIMC, int index, byte[] buf, int len);
	[DllImport("user32.dll", EntryPoint = "SendMessageW")] private static extern IntPtr RcSendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

	private const int RcWmImeStart = 0x010D, RcWmImeEnd = 0x010E, RcWmImeComp = 0x010F, RcWmImeChar = 0x0286, RcWmChar = 0x0102, RcWmImeNotify = 0x0282;
	private const int RcGcsResultReadStr = 0x0200, RcGcsResultStr = 0x0800, RcGcsCompStr = 0x0008, RcGcsCompReadStr = 0x0001;

	private static bool QaRunRc(string cmd, string arg, out string note)
	{
		note = null;
		switch (cmd)
		{
			case "ime-open": note = RcImeOpen(arg.Trim()); return true;
			case "ime-spy": note = RcImeSpyCmd(arg.Trim()); return true;
			case "ime-fields": note = RcImeFields(arg.Trim()); return true;
			case "ime-probe":
				{
					string name, rest, mode, body;
					Split(arg, out name, out rest);
					Split(rest, out mode, out body);
					string[] tr = body.Split(new char[] { (char)124 });
					note = RcImeProbe(name, mode, QaUnescape(tr[0]), tr.Length > 1 ? QaUnescape(tr[1]) : null);
					return true;
				}
		}
		return false;
	}

	private static string RcImeFields(string file)
	{
		if (file.Length == 0) { throw new ScenarioException("ime-fields には書き出すファイルを書いてください。"); }
		Form form = Current();
		StringBuilder sb = new StringBuilder();
		sb.Append("画面\t欄\t部品\t見える\t使える\t読み取り専用\tImeMode\t最大\t数え方\t書式\t空白\n");
		int count = 0;
		Ui(form, delegate ()
		{
			Stack<Control> stack = new Stack<Control>();
			stack.Push(form);
			List<Control> found = new List<Control>();
			while (stack.Count > 0)
			{
				Control c = stack.Pop();
				foreach (Control child in c.Controls) { stack.Push(child); }
				if (c == form) { continue; }
				string tn = c.GetType().Name;
				bool input = c is TextBoxBase || c is ComboBox || tn == "SNumberBox" || tn == "SDateBox" || tn == "SDateText" || tn == "STableComboBox" || tn == "SComboBox" || tn == "SDataGrid" || tn == "SFileSelect";
				if (!input) { continue; }
				// 部品の中の部品（SFileSelect の中の欄など）は、外側の名前で 1 回だけ書く
				Control p = c.Parent;
				bool inner = false;
				while (p != null && p != form)
				{
					string pn = p.GetType().Name;
					if (pn == "SFileSelect" || pn == "SDateBox" || pn == "SNumberBox" || pn == "SDataGrid" || pn == "STableComboBox") { inner = true; break; }
					p = p.Parent;
				}
				if (inner && c.Name.Length == 0) { continue; }
				found.Add(c);
			}
			found.Sort(delegate (Control x, Control y) { return string.CompareOrdinal(x.Name, y.Name); });
			foreach (Control c in found)
			{
				object max = RcTry(c, "MaxLength"), unit = RcTry(c, "MaxLengthUnit"), fmt = RcTry(c, "Format"), sp = RcTry(c, "AllowSpace"), ro = RcTry(c, "ReadOnly");
				sb.Append(form.GetType().Name + "\t" + c.Name + "\t" + c.GetType().Name + "\t" + c.Visible + "\t" + c.Enabled + "\t" + ro + "\t" + c.ImeMode + "\t" + max + "\t" + unit + "\t" + fmt + "\t" + sp + "\n");
				count++;
			}
		});
		File.WriteAllText(file, sb.ToString(), new UTF8Encoding(false));
		return count + " 欄 → " + file;
	}

	private static object RcTry(Control c, string prop)
	{
		try
		{
			PropertyInfo pi = c.GetType().GetProperty(prop, BindingFlags.Instance | BindingFlags.Public);
			return pi == null ? "" : pi.GetValue(c, null);
		}
		catch (Exception) { return "?"; }
	}

	/// <summary>欄のウィンドウに届く IME のメッセージを数える（窓の処理は変えない）。</summary>
	private sealed class RcImeSpy : NativeWindow
	{
		public readonly StringBuilder Log = new StringBuilder();
		public int Chars, ImeChars;
		public string ResultRead;
		protected override void WndProc(ref Message m)
		{
			switch (m.Msg)
			{
				case RcWmImeStart: Log.Append("[開始]"); break;
				case RcWmImeEnd: Log.Append("[終わり]"); break;
				case RcWmImeComp:
					{
						long f = m.LParam.ToInt64();
						Log.Append("[変換 " + f.ToString("X") + "]");
						if ((f & RcGcsResultReadStr) != 0)
						{
							IntPtr himc = ImmGetContext(m.HWnd);
							if (himc != IntPtr.Zero)
							{
								ResultRead = RcCompString(himc, RcGcsResultReadStr);
								ImmReleaseContext(m.HWnd, himc);
							}
						}
						break;
					}
				case RcWmImeChar: ImeChars++; break;
				case RcWmChar: Chars++; break;
			}
			base.WndProc(ref m);
		}
	}

	[DllImport("imm32.dll")] private static extern bool ImmSetConversionStatus(IntPtr hIMC, int conv, int sent);
	[DllImport("imm32.dll")] private static extern bool ImmGetConversionStatus(IntPtr hIMC, out int conv, out int sent);
	private static RcImeSpy _rcSpy;
	private static List<string> _rcEvents;
	private static Delegate _rcHandler;
	private static EventInfo _rcEvent;
	private static Control _rcCtl;

	/// <summary>欄の IME を開き、ひらがな・ローマ字の入力にする。</summary>
	private static string RcImeOpen(string name)
	{
		Control ctl = ControlOf(name);
		string r = null;
		Ui(Current(), delegate ()
		{
			ctl.Select();
			IntPtr himc = ImmGetContext(ctl.Handle);
			if (himc == IntPtr.Zero) { r = "文脈なし"; return; }
			bool o = ImmSetOpenStatus(himc, true);
			bool s = ImmSetConversionStatus(himc, 0x1 | 0x8 | 0x10, 0x8);
			int conv, sent;
			ImmGetConversionStatus(himc, out conv, out sent);
			r = "開く=" + o + " 入力の形=" + s + " 今の形=" + conv.ToString("X") + " 開いている=" + ImmGetOpenStatus(himc);
			ImmReleaseContext(ctl.Handle, himc);
		});
		return r;
	}

	/// <summary>ime-spy <欄> で数え始め、ime-spy end で結果を返す。間に vkey などを挟む。</summary>
	private static string RcImeSpyCmd(string arg)
	{
		string r = null;
		if (arg == "end")
		{
			Ui(Current(), delegate ()
			{
				Application.DoEvents();
				_rcSpy.ReleaseHandle();
				if (_rcHandler != null) { _rcEvent.RemoveEventHandler(_rcCtl, _rcHandler); }
				r = "欄に届いた: " + _rcSpy.Log + " WM_IME_CHAR=" + _rcSpy.ImeChars + " WM_CHAR=" + _rcSpy.Chars + " 届いた確定の読み=" + (_rcSpy.ResultRead == null ? "(なし)" : "「" + _rcSpy.ResultRead + "」") + " 部品の知らせ=" + (_rcEvents.Count == 0 ? "(なし)" : string.Join(" / ", _rcEvents.ToArray())) + " → 「" + _rcCtl.Text + "」";
			});
			_rcSpy = null;
			return r;
		}
		Control ctl = ControlOf(arg);
		Ui(Current(), delegate ()
		{
			_rcCtl = ctl;
			_rcEvents = new List<string>();
			_rcEvent = ctl.GetType().GetEvent("ImeReadingCommitted");
			_rcHandler = null;
			if (_rcEvent != null)
			{
				List<string> evs = _rcEvents;
				EventHandler<EventArgs> h = delegate (object s, EventArgs e) { evs.Add("読み「" + RcTry2(e, "Reading") + "」文字「" + RcTry2(e, "Text") + "」"); };
				_rcHandler = Delegate.CreateDelegate(_rcEvent.EventHandlerType, h.Target, h.Method);
				_rcEvent.AddEventHandler(ctl, _rcHandler);
			}
			_rcSpy = new RcImeSpy();
			_rcSpy.AssignHandle(ctl.Handle);
		});
		return "数え始め: " + arg;
	}

	private static string RcCompString(IntPtr himc, int kind)
	{
		int n = RcImmGetCompositionString(himc, kind, null, 0);
		if (n <= 0) { return n == 0 ? "" : "(誤り " + n + ")"; }
		byte[] buf = new byte[n];
		n = RcImmGetCompositionString(himc, kind, buf, n);
		return n <= 0 ? "" : Encoding.Unicode.GetString(buf, 0, n);
	}

	private static string RcImeProbe(string name, string mode, string text, string reading)
	{
		Control ctl = ControlOf(name);
		string result = null;
		Ui(Current(), delegate ()
		{
			ctl.Select();
			IntPtr hwnd = ctl.Handle;
			StringBuilder sb = new StringBuilder("型=" + mode);
			// 部品の読みの知らせ（STextBox.ImeReadingCommitted）を受ける
			List<string> events = new List<string>();
			EventInfo ev = ctl.GetType().GetEvent("ImeReadingCommitted");
			Delegate handler = null;
			if (ev != null)
			{
				EventHandler<EventArgs> h = delegate (object s, EventArgs e)
				{
					events.Add("読み「" + RcTry2(e, "Reading") + "」文字「" + RcTry2(e, "Text") + "」");
				};
				handler = Delegate.CreateDelegate(ev.EventHandlerType, h.Target, h.Method);
				ev.AddEventHandler(ctl, handler);
			}
			RcImeSpy spy = new RcImeSpy();
			spy.AssignHandle(hwnd);
			try
			{
				if (mode == "msg")
				{
					// IME の文脈の中身は作らず、確定の知らせだけを送る。部品が読みを取りに行っても、IME の文脈には何も無い
					RcSendMessage(hwnd, RcWmImeComp, IntPtr.Zero, (IntPtr)(RcGcsResultReadStr | RcGcsResultStr));
					foreach (char c in text) { RcSendMessage(hwnd, RcWmChar, (IntPtr)c, (IntPtr)1); }
				}
				else
				{
					IntPtr himc = ImmGetContext(hwnd);
					sb.Append(" 文脈=" + (himc != IntPtr.Zero));
					if (himc != IntPtr.Zero)
					{
						ImmSetOpenStatus(himc, true);
						string read = reading;
						if (mode == "kana" && read != null) { read = Microsoft.VisualBasic.Strings.StrConv(read, Microsoft.VisualBasic.VbStrConv.Katakana | Microsoft.VisualBasic.VbStrConv.Narrow, 0x411); }
						bool set;
						switch (mode)
						{
							case "both":
							case "kana":
								set = ImmSetCompositionStringW(himc, 9, text, text.Length * 2, read, read == null ? 0 : read.Length * 2);
								break;
							case "comp":
								set = ImmSetCompositionStringW(himc, 9, text, text.Length * 2, null, 0);
								break;
							case "read":
								set = ImmSetCompositionStringW(himc, 9, null, 0, read, read == null ? 0 : read.Length * 2);
								break;
							case "hira":
								set = ImmSetCompositionStringW(himc, 9, read, read == null ? 0 : read.Length * 2, null, 0);
								break;
							default: throw new ScenarioException("知らない型です: " + mode);
						}
						sb.Append(" 入れる=" + set);
						sb.Append(" 変換中「" + RcCompString(himc, RcGcsCompStr) + "」読み「" + RcCompString(himc, RcGcsCompReadStr) + "」");
						if (mode == "read" || mode == "hira")
						{
							bool conv = ImmNotifyIME(himc, 0x15, 0x10 /* CPS_CONVERT */, 0);
							Application.DoEvents();
							sb.Append(" 変換=" + conv + " 変換後「" + RcCompString(himc, RcGcsCompStr) + "」読み「" + RcCompString(himc, RcGcsCompReadStr) + "」");
						}
						bool done = ImmNotifyIME(himc, 0x15, 1 /* CPS_COMPLETE */, 0);
						sb.Append(" 確定=" + done);
						Application.DoEvents();
						sb.Append(" 確定の文字「" + RcCompString(himc, RcGcsResultStr) + "」確定の読み「" + RcCompString(himc, RcGcsResultReadStr) + "」");
						ImmReleaseContext(hwnd, himc);
					}
				}
				Application.DoEvents();
			}
			finally
			{
				spy.ReleaseHandle();
				if (handler != null) { ev.RemoveEventHandler(ctl, handler); }
			}
			sb.Append(" 欄に届いた: " + spy.Log + " WM_IME_CHAR=" + spy.ImeChars + " WM_CHAR=" + spy.Chars);
			sb.Append(" 届いた確定の読み=" + (spy.ResultRead == null ? "(なし)" : "「" + spy.ResultRead + "」"));
			sb.Append(" 部品の知らせ=" + (events.Count == 0 ? "(なし)" : string.Join(" / ", events.ToArray())));
			sb.Append(" → 「" + ctl.Text + "」（" + ctl.Text.Length + " 字）");
			result = sb.ToString();
		});
		return result;
	}

	private static string RcTry2(object o, string prop)
	{
		PropertyInfo pi = o.GetType().GetProperty(prop);
		return pi == null ? "?" : Convert.ToString(pi.GetValue(o, null));
	}
}
