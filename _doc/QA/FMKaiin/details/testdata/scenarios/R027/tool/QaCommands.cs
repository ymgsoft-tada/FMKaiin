// 検査用のドライバー（QaUiDriver.cs）に足す命令。QaUiDriver.cs と一緒にコンパイルする（組み込みは add-qa-commands.js）。
//
// 命令の一覧と気をつけることは qa-commands.md。もとからある命令（Test/scenarios/README.md）の働きは変えない。
// 利用者のクリップボードには触らない。
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

internal static partial class UiDriver
{
	private const int QaWmKeyDown = 0x0100, QaWmKeyUp = 0x0101, QaWmChar = 0x0102, QaWmSysKeyDown = 0x0104;

	/// <summary>足した命令を実行する。知らない命令なら false。</summary>
	private static bool QaRun(string cmd, string arg, out string note)
	{
		string a, b;
		Split(arg, out a, out b);
		note = null;
		if (G4Run(cmd, arg, out note)) { return true; }
		switch (cmd)
		{
			// ---- 文字を入れる ----
			case "type": note = QaInput(a, QaUnescape(b), false, false); return true;
			case "type-add": note = QaInput(a, QaUnescape(b), false, true); return true;
			case "paste": note = QaInput(a, QaUnescape(b), true, false); return true;
			case "paste-add": note = QaInput(a, QaUnescape(b), true, true); return true;
			case "type-read":
				{
					// type-read <欄> <読み>|<文字>[|add]
					string[] parts = b.Split('|');
					if (parts.Length < 2) { throw new ScenarioException("type-read は「<欄> <読み>|<文字>」の形で書いてください。"); }
					Control ctl = ControlOf(a);
					Ui(Current(), delegate () { ctl.Select(); FindProperty(ctl.GetType(), "ImeReading").SetValue(ctl, parts[0], null); });
					note = QaInput(a, QaUnescape(parts[1]), false, parts.Length > 2);
					return true;
				}

			// ---- キー・フォーカス・マウス ----
			case "vkey":
				{
					// vkey <Ctrl+Shift+Alt+キー> [回数] [間隔のミリ秒]
					string count, gap;
					Split(b, out count, out gap);
					note = QaKeys(a, count.Length == 0 ? 1 : int.Parse(count), gap.Length == 0 ? 300 : int.Parse(gap));
					return true;
				}
			case "focus":
				Ui(Current(), delegate () { ControlOf(arg).Select(); });
				note = "フォーカス: " + QaFocus();
				return true;
			case "show-focus": note = "フォーカス: " + QaFocus(); return true;
			case "tab-order":
				{
					// tab-order <Tab|Shift+Tab|Enter> <回数>
					StringBuilder order = new StringBuilder(QaFocus());
					for (int i = 0; i < int.Parse(b); i++)
					{
						PressFocusKey(a);
						order.Append(" → ").Append(QaFocus());
					}
					note = order.ToString();
					return true;
				}
			case "dblclick":
				{
					Control ctl = ControlOf(arg);
					MouseEventArgs e = new MouseEventArgs(MouseButtons.Left, 2, 3, 3, 0);
					Post(Current(), delegate () { ctl.Select(); FindMethod(ctl.GetType(), "OnMouseDoubleClick").Invoke(ctl, new object[] { e }); });
					return true;
				}

			// ---- 見る・確かめる ----
			case "show-text":
				{
					Control ctl = ControlOf(arg);
					string text = null;
					Ui(Current(), delegate () { text = ReadText(ctl); });
					note = QaShow(text);
					return true;
				}
			case "show-combo":
				{
					Control ctl = ControlOf(arg);
					Ui(Current(), delegate ()
					{
						System.Collections.IList items = (System.Collections.IList)FindProperty(ctl.GetType(), "Items").GetValue(ctl, null);
						arg = items.Count + " 件 " + string.Concat(items.Cast<object>().Select(item => "[" + item + "]").ToArray());
					});
					note = arg;
					return true;
				}
			case "show-tooltip": note = QaToolTip(); return true;
			case "expect-no-tooltip": Expect("なし", QaToolTip()); return true;
			case "show-top":
				{
					Thread.Sleep(1500);
					Form top = Top();
					note = top.GetType().Name + " " + (top.GetType().Name == "SMsgBox" ? MsgBoxText(top) : TextOf(top));
					return true;
				}
			case "msgbox-none":
				Thread.Sleep(500);
				Expect(Current().GetType().Name, Top().GetType().Name);
				return true;
			case "dump-table": note = QaDumpTable(a, b); return true;
			case "print-image": note = QaPrintImage(a, b); return true;
			case "kbd":
				{
					StringBuilder layout = new StringBuilder(16);
					Ui(Current(), delegate () { GetKeyboardLayoutNameW(layout); });
					note = "キー配列 " + layout;
					return true;
				}

			// ---- 量と時間 ----
			case "res": note = QaResources(); return true;
			case "open-time": note = QaOpenTime(a, b); return true;

			// ---- 流し方 ----
			case "repeat":
				{
					// repeat <回数> <命令> | <命令> | …
					System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
					for (int i = 0; i < int.Parse(a); i++)
					{
						foreach (string one in b.Split('|'))
						{
							string c, rest;
							Split(one, out c, out rest);
							Run(c, rest);
							ThrowAsyncError();
						}
					}
					note = a + " 回 " + watch.ElapsedMilliseconds + "ms";
					return true;
				}
			case "chk":
				// chk <命令>   違っても止めない
				try
				{
					string inner = Run(a, b);
					ThrowAsyncError();
					note = "SAME" + (inner != null ? " " + inner : "");
				}
				catch (Exception ex)
				{
					note = "DIFF " + Unwrap(ex).Message;
				}
				return true;
		}
		return false;
	}

	/// <summary>\xHH \uHHHH \r \n \t \s（空白） \\ と、{字*回数} を戻す。</summary>
	private static string QaUnescape(string s)
	{
		s = Regex.Replace(s, @"\{([^{}]+)\*(\d+)\}", delegate (Match m)
		{
			return string.Concat(Enumerable.Repeat(m.Groups[1].Value, int.Parse(m.Groups[2].Value)).ToArray());
		});
		return Regex.Replace(s, @"\\(x[0-9A-Fa-f]{2}|u[0-9A-Fa-f]{4}|[rnts\\])", delegate (Match m)
		{
			string code = m.Groups[1].Value;
			switch (code[0])
			{
				case 'r': return "\r";
				case 'n': return "\n";
				case 't': return "\t";
				case 's': return " ";
				case '\\': return "\\";
				default: return ((char)Convert.ToInt32(code.Substring(1), 16)).ToString();
			}
		});
	}

	private static string QaShow(string text)
	{
		return Escape(text) + "（" + text.Length + " 字）";
	}

	/// <summary>
	/// 欄に文字を入れる。打鍵は WM_CHAR を 1 字ずつ送る。貼り付けは、クリップボードを読む所だけを飛ばして、
	/// 部品の貼り付けと同じ規則（InputFilter.Accept → ProcessInput → Paste）を通す。
	/// </summary>
	private static string QaInput(string name, string text, bool paste, bool add)
	{
		Control ctl = ControlOf(name);
		string result = null;
		Ui(Current(), delegate ()
		{
			ctl.Select();
			if (ctl.ContainsFocus == false) { throw new ScenarioException(name + " にフォーカスが移りません。"); }
			TextBoxBase box = ctl as TextBoxBase;
			if (box != null)
			{
				if (add) { box.Select(box.TextLength, 0); } else { box.SelectAll(); }
			}
			if (paste)
			{
				if (box == null) { throw new ScenarioException(name + " は、貼り付けのできる欄ではありません。"); }
				object filter = Member(ctl, "InputFilter");
				string accepted = (string)FindMethod(filter.GetType(), "Accept").Invoke(filter,
					new object[] { text, box.Text, box.SelectionStart, box.SelectionLength, box.Multiline });
				if (accepted.Length > 0) { accepted = (string)FindMethod(ctl.GetType(), "ProcessInput").Invoke(ctl, new object[] { accepted }); }
				if (accepted.Length > 0) { ((TextBox)box).Paste(accepted); }
			}
			else
			{
				// 空なら、選んだ中身を BackSpace で消す
				foreach (char c in text.Length == 0 ? "\b" : text) { SendMessageW(ctl.Handle, QaWmChar, (IntPtr)c, (IntPtr)1); }
			}
			result = ctl.Text;
		});
		return "→ " + QaShow(result);
	}

	[StructLayout(LayoutKind.Sequential)]
	private struct QaGuiInfo { public int cbSize, flags; public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret; public int l, t, r, b; }
	[StructLayout(LayoutKind.Sequential)]
	private struct QaMsg { public IntPtr hwnd; public int message; public IntPtr wParam, lParam; public int time, x, y; }
	[DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(int thread, ref QaGuiInfo info);
	[DllImport("user32.dll")] private static extern bool TranslateMessage(ref QaMsg msg);
	[DllImport("user32.dll")] private static extern IntPtr DispatchMessageW(ref QaMsg msg);
	[DllImport("user32.dll")] private static extern int MapVirtualKeyW(int code, int type);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool GetKeyboardLayoutNameW(StringBuilder name);

	/// <summary>
	/// フォーカスのある所へキーを送る。修飾の無いキーは、押すたびに、その時点でフォーカスのあるウィンドウの待ち行列へ入れて、
	/// アプリのメッセージ ループ（ファンクション キーを拾うメッセージ フィルターを含む）に任せる。
	/// </summary>
	private static string QaKeys(string combo, int count, int gap)
	{
		string[] parts = combo.Split('+');
		bool ctrl = false, shift = false, alt = false;
		foreach (string part in parts.Take(parts.Length - 1))
		{
			switch (part.ToLowerInvariant())
			{
				case "ctrl": ctrl = true; break;
				case "shift": shift = true; break;
				case "alt": alt = true; break;
				default: throw new ScenarioException("知らない修飾キーです: " + part);
			}
		}
		Keys key = (Keys)Enum.Parse(typeof(Keys), parts[parts.Length - 1], true);
		if ((ctrl && (key == Keys.C || key == Keys.X || key == Keys.V || key == Keys.Insert)) || (shift && (key == Keys.Insert || key == Keys.Delete)))
		{
			throw new ScenarioException("利用者のクリップボードに触るキーは使えません（貼り付けは paste）: " + combo);
		}

		int thread = 0;
		Ui(Top(), delegate () { thread = GetCurrentThreadId(); });
		long scan = (long)MapVirtualKeyW((int)key, 0) << 16;
		for (int i = 0; i < count; i++)
		{
			if (ctrl || shift || alt)
			{
				Post(Top(), delegate () { QaModifiedKey((int)key, scan, ctrl, shift, alt); });
			}
			else
			{
				QaGuiInfo info = new QaGuiInfo();
				info.cbSize = Marshal.SizeOf(typeof(QaGuiInfo));
				if (GetGUIThreadInfo(thread, ref info) && info.hwndFocus != IntPtr.Zero)
				{
					PostMessage(info.hwndFocus, QaWmKeyDown, (IntPtr)(int)key, (IntPtr)(1 | scan));
					PostMessage(info.hwndFocus, QaWmKeyUp, (IntPtr)(int)key, unchecked((IntPtr)(int)(0xC0000001 | scan)));
				}
				else if (i == 0)
				{
					throw new ScenarioException("フォーカスのあるウィンドウがありません。");
				}
			}
			Thread.Sleep(gap);
		}
		return QaSettle();
	}

	private static void QaModifiedKey(int key, long scan, bool ctrl, bool shift, bool alt)
	{
		IntPtr hwnd = GetFocus();
		if (hwnd == IntPtr.Zero) { throw new ScenarioException("フォーカスのあるウィンドウがありません。"); }
		byte[] saved = new byte[256], state = new byte[256];
		GetKeyboardState(saved);
		state[0x11] = state[0xA2] = (byte)(ctrl ? 0x80 : 0);
		state[0x10] = state[0xA0] = (byte)(shift ? 0x80 : 0);
		state[0x12] = state[0xA4] = (byte)(alt ? 0x80 : 0);
		state[key] = 0x80;
		SetKeyboardState(state);
		try
		{
			Message m = Message.Create(hwnd, alt ? QaWmSysKeyDown : QaWmKeyDown, (IntPtr)key, (IntPtr)(1 | scan | (alt ? 0x20000000L : 0)));
			Control target = Control.FromChildHandle(hwnd);
			if (target == null || target.PreProcessControlMessage(ref m) != PreProcessControlState.MessageProcessed)
			{
				QaMsg q = new QaMsg { hwnd = hwnd, message = m.Msg, wParam = m.WParam, lParam = m.LParam };
				TranslateMessage(ref q);
				DispatchMessageW(ref q);
			}
		}
		finally
		{
			SetKeyboardState(saved);
		}
	}

	/// <summary>
	/// 送ったキーと、キーから生まれた文字（WM_CHAR）が処理されるのを待ち、フォーカスのある欄の名前を返す。
	/// アプリが長い処理の途中なら、待たずに戻る（次の wait や msgbox が待つ）。
	/// </summary>
	private static string QaSettle()
	{
		string name = null;
		for (int round = 0; round < 3; round++)
		{
			ManualResetEvent done = new ManualResetEvent(false);
			try
			{
				Top().BeginInvoke((Action)delegate () { name = FocusName(null, null); done.Set(); });
			}
			catch (Exception)
			{
				// 画面が閉じた直後
				Thread.Sleep(100);
				continue;
			}
			if (done.WaitOne(1000) == false)
			{
				return "処理中";
			}
		}
		return name != null ? "フォーカス: " + name : null;
	}

	private static string QaFocus()
	{
		string name = null;
		Ui(Current(), delegate () { name = FocusName(null, null); });
		return name;
	}

	private static string QaToolTip()
	{
		string shown = "なし";
		Form form = Current();
		Thread.Sleep(200);
		Ui(form, delegate ()
		{
			object app = FieldOrNull(form, "appToolTip");
			object tip = app != null ? FieldOrNull(app, "toolTip") : null;
			Form popup = tip != null ? FieldOrNull(tip, "_popup") as Form : null;
			if (popup != null && popup.IsDisposed == false && popup.Visible == true)
			{
				shown = "[" + Convert.ToString(Field(popup, "_caption")) + "] " + Convert.ToString(Field(popup, "_text"));
			}
		});
		return shown;
	}

	private static string QaResources()
	{
		Ui(Top(), delegate () { GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); });
		using (System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess())
		{
			return "USER " + GetGuiResources(me.Handle, 1) + ", GDI " + GetGuiResources(me.Handle, 0) + ", ハンドル " + me.HandleCount
				+ ", Private " + me.PrivateMemorySize64 / 1024 + " KB, 最大 Working " + me.PeakWorkingSet64 / 1024 + " KB, 管理 " + GC.GetTotalMemory(true) / 1024 + " KB";
		}
	}

	/// <summary>画面を開く操作から、画面が出て、初回の表示の処理が終わる（覆いが消える）までの時間。開いた画面を操作の対象にする。</summary>
	private static string QaOpenTime(string how, string formName)
	{
		Form form = Current();
		int colon = how.IndexOf(':');
		string kind = colon < 0 ? "" : how.Substring(0, colon), name = how.Substring(colon + 1);
		Action open;
		if (kind == "fkey")
		{
			Keys key = (Keys)Enum.Parse(typeof(Keys), name, true);
			object binder = Field(form, "funcKeys");
			MethodInfo exec = binder.GetType().GetMethod("Exec", new Type[] { typeof(Keys) });
			open = delegate () { exec.Invoke(binder, new object[] { key }); };
		}
		else if (kind == "click")
		{
			Control button = ControlOf(name);
			open = delegate () { InvokeClick(form, button); };
		}
		else
		{
			throw new ScenarioException("open-time は「fkey:F3」か「click:名前」で書いてください: " + how);
		}

		System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
		form.BeginInvoke((Action)delegate () { try { open(); } catch (Exception ex) { _asyncError = ex; } });
		while (watch.ElapsedMilliseconds < 120000)
		{
			ThrowAsyncError();
			Form top = Top();
			if (top != null && top.GetType().Name == formName)
			{
				bool shown = false;
				Ui(top, delegate ()
				{
					Control mask = FieldOrNull(top, "pnlMask") as Control;
					shown = mask == null || mask.Visible == false;
				});
				if (shown)
				{
					_current = top;
					return watch.ElapsedMilliseconds + "ms";
				}
			}
			Thread.Sleep(5);
		}
		throw new ScenarioException("画面が開きませんでした: " + formName);
	}

	/// <summary>表の全行を、タブ区切りの UTF-8 で書き出す。</summary>
	private static string QaDumpTable(string path, string file)
	{
		System.Data.DataTable table = ReadTable(path);
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
		using (StreamWriter w = new StreamWriter(file, false, new UTF8Encoding(false)))
		{
			w.Write(string.Join("\t", table.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName).ToArray()) + "\n");
			foreach (System.Data.DataRow row in table.Rows)
			{
				w.Write(string.Join("\t", row.ItemArray.Select(cell => Format(cell)).ToArray()) + "\n");
			}
		}
		return "行数: " + table.Rows.Count;
	}

	/// <summary>印刷と同じ処理（RepPrinter.Run）を、スプールしない PreviewPrintController で流し、紙の絵を PNG にする。プリンターには何も送らない。</summary>
	private static string QaPrintImage(string path, string prefix)
	{
		const string printer = "Microsoft Print to PDF";
		object info = ResolvePath(path);
		if (System.Drawing.Printing.PrinterSettings.InstalledPrinters.Cast<string>().Contains(printer) == false)
		{
			throw new ScenarioException(printer + " がありません（用紙の情報だけに使う）。");
		}
		int count = 0;
		string paper = "";
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(prefix)));
		Ui(Current(), delegate ()
		{
			object pages = info.GetType().GetProperty("Pages").GetValue(info, null);
			int total = (int)info.GetType().GetProperty("MaxPage").GetValue(info, null);
			MethodInfo run = info.GetType().Assembly.GetType("ComponentPrint.RepPrinter").GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic);
			using (System.Drawing.Printing.PrintDocument doc = new System.Drawing.Printing.PrintDocument())
			{
				System.Drawing.Printing.PreviewPrintController controller = new System.Drawing.Printing.PreviewPrintController();
				doc.PrinterSettings.PrinterName = printer;
				doc.PrintController = controller;
				run.Invoke(null, new object[] { doc, pages, 1, total, "print-image" });
				foreach (System.Drawing.Printing.PreviewPageInfo page in controller.GetPreviewPageInfo())
				{
					count++;
					paper = page.PhysicalSize.Width + "x" + page.PhysicalSize.Height;
					using (Bitmap bmp = new Bitmap((int)(page.PhysicalSize.Width * 1.5), (int)(page.PhysicalSize.Height * 1.5)))
					using (Graphics g = Graphics.FromImage(bmp))
					{
						g.Clear(Color.White);
						g.DrawImage(page.Image, 0, 0, bmp.Width, bmp.Height);
						bmp.Save(prefix + "-p" + count + ".png", ImageFormat.Png);
					}
				}
			}
		});
		return "ページ数: " + count + "、紙（1/100 インチ）: " + paper;
	}
}
