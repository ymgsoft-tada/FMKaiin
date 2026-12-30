// 検査用のドライバー（QaUiDriver.cs）に足す命令。QaUiDriver.cs と一緒にコンパイルする（組み込みは add-qa-commands.js）。
//
// 命令の一覧と気をつけることは qa-commands.md。もとからある命令（Test/scenarios/README.md）の働きは変えない。
// 利用者のクリップボードには触らない（clip-mark・expect-clip-unchanged は、更新の番号を読むだけ）。
// 保存・開くの画面とファイルの仕掛けの命令は、担当 G4・G5 が足したものをまとめた（QaRunFiles）。
// 担当ごとに足した命令（FhCommands.cs など、このファイルと同じフォルダーの *Commands.cs）は、QaRun の最後から順に呼ぶ。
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
			case "check-text":
				{
					// check-text <表示の文字> <true|false>   名前の無いチェック ボックスを、表示の文字で探して付け外しする（担当 G12 が足した。取込設定の画面のため）
					int sp = arg.LastIndexOf(' ');
					if (sp <= 0) { throw new ScenarioException("check-text は「<表示の文字> <true|false>」の形で書いてください。"); }
					QaCheckText(arg.Substring(0, sp), arg.Substring(sp + 1).ToLowerInvariant() == "true");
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
			case "must":
				// must <比べる命令>   違っても止めずに進み、合否には数える（1 本のシナリオで、後ろの確かめまで流すため）
				if (a.StartsWith("expect-", StringComparison.Ordinal) == false && a != "check-db" && a != "msgbox-none")
				{
					throw new ScenarioException("must は、比べる命令（expect-…・check-db・msgbox-none）にだけ使えます: " + a);
				}
				try
				{
					note = Run(a, b);
					ThrowAsyncError();
				}
				catch (Exception ex)
				{
					Exception inner = Unwrap(ex);
					_ng++;
					note = inner.GetType().Name + ": " + inner.Message + QaMustFailedMark;
				}
				return true;
		}
		// ほかのファイルの命令へ、順に回す（命令の名前は、どのファイルの間でも重ねない）
		return QaRunFiles(cmd, arg, out note)
			|| QaRunRd(cmd, arg, out note)
			|| QaRunFh(cmd, arg, out note)
			|| QaRunRa(cmd, arg, out note)
			|| QaRunRb(cmd, arg, out note)
			|| QaRunRc(cmd, arg, out note)
			|| QaRunRe(cmd, arg, out note)
			|| QaRunRf(cmd, arg, out note)
			|| X01Run(cmd, arg, out note)
			|| QaRunG2(cmd, arg, out note)
			|| QaRunFb(cmd, arg, out note)
			|| QaRunFbSnap(cmd, arg, out note);
	}

	/// <summary>must の命令が違っていたときに、結果の末尾に付ける印。</summary>
	private const string QaMustFailedMark = "（止めずに続けた）";

	/// <summary>いまの命令が must で、比べた結果が違っていたか（結果の行を ok でなく NG と書くために、流す側が見る）。</summary>
	private static bool QaMustFailed(string cmd, string note)
	{
		return cmd == "must" && note != null && note.EndsWith(QaMustFailedMark, StringComparison.Ordinal);
	}

	/// <summary>
	/// must の命令が違っていたときの画像。操作の対象の画面だけを、CaptureAll と同じ名前の形で撮る。
	/// must の違いは 1 本のシナリオに何度も出るので、そのたびに全部の画面を撮ると、画像が増えて見づらくなるため。
	/// 止まる NG（もとのドライバー）は、今までどおり全部を撮る。
	/// </summary>
	private static void QaCaptureMust(string prefix)
	{
		Form form = _current;
		if (form == null || form.IsDisposed == true || form.IsHandleCreated == false || form.Visible == false)
		{
			return;
		}
		FormCollection forms = Application.OpenForms;
		Form[] list = new Form[forms.Count];
		((System.Collections.ICollection)forms).CopyTo(list, 0);
		Capture(form, prefix + "-" + Array.IndexOf(list, form) + "-" + form.GetType().Name);
	}

	// ---- シナリオの印（#errlog-ok・#exit-ok。説明は qa-commands.md）。流す側（add-qa-commands.js が直した所）から呼ぶ ----

	/// <summary>#errlog-ok の文のうち、err.log の書き込みに当てはまったもの。</summary>
	private static readonly HashSet<string> _qaErrLogMatched = new HashSet<string>();

	/// <summary>シナリオの、その印で始まる # の行の、印の後ろの文（印だけの行は空の文字）。読めなければ空の一覧。</summary>
	private static List<string> QaMarks(string scenario, string mark)
	{
		List<string> list = new List<string>();
		try
		{
			foreach (string raw in File.ReadAllLines(scenario, Encoding.UTF8))
			{
				string line = raw.Trim();
				if (line == mark || line.StartsWith(mark + " ", StringComparison.Ordinal) || line.StartsWith(mark + "\t", StringComparison.Ordinal))
				{
					list.Add(line.Substring(mark.Length).Trim());
				}
			}
		}
		catch (Exception)
		{
			// シナリオが読めなければ、印は無いものとする（今までどおりの判定になる）
		}
		return list;
	}

	/// <summary>
	/// err.log に足された書き込み（▼ で始まる 1 件ずつ）を調べる。起動と終了の行（[Error Log System]）だけの書き込みは数えない。
	/// #errlog-ok の文を含む書き込みは、見逃したと分かる行を書いて数えない。ほかの書き込みが 1 つでもあれば true。
	/// </summary>
	private static bool QaErrLogHasError(string added)
	{
		List<string> allowed = QaMarks(_scenario, "#errlog-ok").Where(p => p.Length > 0).ToList();
		List<List<string>> entries = new List<List<string>>();
		foreach (string line in added.Replace("\r\n", "\n").Split('\n'))
		{
			if (entries.Count == 0 || line.StartsWith("▼", StringComparison.Ordinal))
			{
				entries.Add(new List<string>());
			}
			entries[entries.Count - 1].Add(line);
		}
		bool error = false;
		foreach (List<string> entry in entries)
		{
			string head = entry.FirstOrDefault(l => l.Trim().Length > 0 && l.IndexOf("[Error Log System]", StringComparison.Ordinal) < 0);
			if (head == null)
			{
				continue;
			}
			string text = string.Join("\n", entry.ToArray());
			string hit = allowed.FirstOrDefault(p => text.IndexOf(p, StringComparison.Ordinal) >= 0);
			if (hit == null)
			{
				error = true;
				continue;
			}
			_qaErrLogMatched.Add(hit);
			Write("見逃した 0 (err.log) : #errlog-ok「" + hit + "」に当てはまる書き込み: " + head.Trim());
		}
		return error;
	}

	/// <summary>シナリオの終わりに、印どおりだったかを確かめる。違えば NG に数える。</summary>
	private static void QaFinishMarks()
	{
		foreach (string p in QaMarks(_scenario, "#errlog-ok"))
		{
			if (p.Length == 0)
			{
				_ng++;
				Write("NG 0 (#errlog-ok) : 文の無い #errlog-ok は使えません（全部の書き込みを見逃すことになるため）。");
			}
			else if (_qaErrLogMatched.Contains(p) == false)
			{
				_ng++;
				Write("NG 0 (#errlog-ok) : 「" + p + "」に当てはまる書き込みが err.log にありませんでした（期待した失敗が起きていない）。");
			}
		}
		if (QaMarks(_scenario, "#exit-ok").Count > 0)
		{
			// アプリが終わったことは、Main が ExecuteAssembly から戻ったときに知らせる（QaExitOk の後）。少し遅れることがあるので待つ
			for (int i = 0; i < 150 && AppDomain.CurrentDomain.GetData(QaAppExitedKey) == null; i++)
			{
				Thread.Sleep(100);
			}
			if (AppDomain.CurrentDomain.GetData(QaAppExitedKey) == null)
			{
				_ng++;
				Write("NG 0 (#exit-ok) : シナリオの最後の命令まで流しても、アプリが終わりませんでした。");
			}
		}
	}

	/// <summary>アプリが終わったことを、アプリの AppDomain に知らせる鍵。</summary>
	private const string QaAppExitedKey = "qaAppExited";

	/// <summary>
	/// Main が、アプリ（ExecuteAssembly）が戻ったときに呼ぶ。シナリオに #exit-ok があれば、アプリの AppDomain に知らせて true を返す。
	/// そのときの Main は、残りの命令を流し終えるのを待つ（流し終えると Finish がプロセスを終える。終わらなければ、全体の制限時間で止まる）。
	/// </summary>
	private static bool QaExitOk(AppDomain domain, string scenario)
	{
		if (QaMarks(scenario, "#exit-ok").Count == 0)
		{
			return false;
		}
		domain.SetData(QaAppExitedKey, true);
		Console.WriteLine("-- アプリが終了しました（#exit-ok。残りの命令を流し終えるのを待ちます）");
		return true;
	}

	[DllImport("user32.dll")] private static extern bool IsProcessDPIAware();

	/// <summary>
	/// StartAutomation が、結果のファイルを開いた直後に呼ぶ。シナリオに #dpi-aware があれば、この検査が流れた倍率を結果の先頭に書く。
	/// 印のあるシナリオは、qa-run-ui.sh が高 DPI の宣言を付けたドライバーで流すので、倍率は PC の表示の設定で決まる。
	/// 宣言が効いていないとき、または 100% で流れたとき（PC の表示の設定が 100%）は、倍率を上げた確かめにならないので NG に数える。
	/// </summary>
	private static void QaDpiReport()
	{
		if (QaMarks(_scenario, "#dpi-aware").Count == 0)
		{
			return;
		}
		float dpi;
		using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
		{
			dpi = g.DpiX;
		}
		bool aware = IsProcessDPIAware();
		Write("-- 倍率: " + Math.Round(dpi * 100 / 96) + "%（DPI " + dpi + "。高 DPI の宣言" + (aware == true ? "あり" : "なし") + "。#dpi-aware）");
		if (aware == false)
		{
			_ng++;
			Write("NG 0 (#dpi-aware) : 高 DPI の宣言の無いドライバーで流れました（qa-run-ui.sh が印を読めていません）。");
		}
		else if (dpi <= 96)
		{
			_ng++;
			Write("NG 0 (#dpi-aware) : 倍率 100% で流れました（この PC の表示の設定が 100%）。倍率を上げたときの確かめになりません。");
		}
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
				// フォーカスが無いことは、送る前に、こちらのスレッドで調べる（画面のスレッドの中で投げると、呼んだ側で受け止められない）
				QaGuiInfo modInfo = new QaGuiInfo();
				modInfo.cbSize = Marshal.SizeOf(typeof(QaGuiInfo));
				if (GetGUIThreadInfo(thread, ref modInfo) == false || modInfo.hwndFocus == IntPtr.Zero)
				{
					if (i == 0)
					{
						throw new ScenarioException("フォーカスのあるウィンドウがありません。");
					}
					break;
				}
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
		// 調べた後、送る直前にフォーカスが外れたときは、送らない（画面のスレッドの中では投げない）
		if (hwnd == IntPtr.Zero) { return; }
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

	/// <summary>表示の文字が text のチェック ボックス（Checked を持つ欄）を、画面の中から探して付け外しする。無いか、使えないときは NG。</summary>
	private static void QaCheckText(string text, bool on)
	{
		Form form = Current();
		string found = null;
		Ui(form, delegate ()
		{
			Stack<Control> stack = new Stack<Control>();
			stack.Push(form);
			while (stack.Count > 0)
			{
				Control c = stack.Pop();
				foreach (Control child in c.Controls) { stack.Push(child); }
				if (c != form && c.Text == text && c.GetType().GetProperty("Checked") != null)
				{
					if (c.Enabled == false) { found = "disabled"; break; }
					c.Select();
					FindProperty(c.GetType(), "Checked").SetValue(c, on, null);
					found = "ok";
					break;
				}
			}
		});
		if (found == null) { throw new ScenarioException("チェックボックスが無い: " + text); }
		if (found == "disabled") { throw new ScenarioException("チェックボックスが無効: " + text); }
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

	// ======== 保存・開くの画面、ファイルの仕掛け、印刷の画面と仮想のプリンター、ドラッグとクリップボードの確かめ ========
	// 担当 G4（R036-commands.cs）と G5（filedialog-commands.cs）が足した命令を 1 つにまとめ、X09 が印刷とドラッグの確かめを足した。
	// ファイルを書き換える命令（lock・attr・put・copy・deny）は、検査の作業フォルダーの写しにだけ使う。使ったら元へ戻す。

	private const int QaWmSetText = 0x000C, QaWmGetText = 0x000D, QaWmClose = 0x0010, QaWmCommand = 0x0111, QaBmClick = 0x00F5;
	private const int QaIdOk = 1, QaIdCancel = 2, QaIdYes = 6, QaIdNo = 7;

	/// <summary>lock・lock-read でつかんでいるファイル。unlock で放す。</summary>
	private static FileStream _qaLock;
	private static string _qaLockPath;
	/// <summary>tick の、前に測った時からの時間。</summary>
	private static readonly System.Diagnostics.Stopwatch _qaTick = System.Diagnostics.Stopwatch.StartNew();
	/// <summary>clip-mark で覚えた、クリップボードの更新の番号。</summary>
	private static uint _qaClipMark;
	private static bool _qaClipMarked;

	[DllImport("user32.dll", EntryPoint = "SendMessageW", CharSet = CharSet.Unicode)]
	private static extern IntPtr QaSendText(IntPtr hWnd, int msg, IntPtr wParam, StringBuilder lParam);
	[DllImport("user32.dll", EntryPoint = "SendMessageW")]
	private static extern IntPtr QaSendPtr(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
	[DllImport("user32.dll", EntryPoint = "GetWindow")]
	private static extern IntPtr QaGetWindow(IntPtr hWnd, uint cmd);
	[DllImport("user32.dll", EntryPoint = "GetPropW", CharSet = CharSet.Unicode)]
	private static extern IntPtr QaGetProp(IntPtr hWnd, string name);
	[DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
	private static extern int QaGetWindowLong(IntPtr hWnd, int index);
	[DllImport("user32.dll", EntryPoint = "GetClipboardSequenceNumber")]
	private static extern uint QaGetClipboardSequenceNumber();

	/// <summary>保存・開くの画面、ファイルの仕掛け、印刷、ドラッグ、クリップボードの命令を実行する。知らない命令なら false。</summary>
	private static bool QaRunFiles(string cmd, string arg, out string note)
	{
		string a, b;
		Split(arg, out a, out b);
		note = null;
		switch (cmd)
		{
			// ---- 保存・開くの画面 ----
			case "filedialog-show":
			case "filedialog-name":
			case "dialog-show":
				{
					// filedialog-show   出ている保存・開くの画面の題、ファイル名の初めの値、ほかの欄の文字を表示する。画面は閉じない
					IntPtr dialog = QaWaitFileDialog();
					note = "題「" + CaptionOf(dialog) + "」 名前「" + QaWindowText(QaFileNameEdit(dialog)) + "」 " + QaDialogDump(dialog);
					if (note.Length > 900) { note = note.Substring(0, 900); }
					return true;
				}
			case "filedialog-over":
			case "filedialog-ow":
				// filedialog-over <パス> <Yes|No>   同じ名前のファイルがあるパスを入れ、上書きの確認に答える。No なら保存の画面も取り消す
				if (b != "Yes" && b != "No") { throw new ScenarioException(cmd + " は「<パス> <Yes|No>」の形で書いてください。"); }
				note = QaAnswerFileDialog(a, b);
				return true;
			case "filedialog-try":
				// filedialog-try <パス>   パスを入れて確定し、OS が出した知らせ（書けない場所など）の文を表示して OK で閉じ、保存の画面を取り消す
				note = QaAnswerFileDialog(arg, "OK");
				return true;

			// ---- ファイルの仕掛け ----
			case "lock":
				// lock <パス>   ほかのプロセスが読むことも書くこともできない形でつかむ（無ければ空のファイルを作る）
				note = QaLockFile(arg, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
				return true;
			case "lock-read":
				// lock-read <パス>   読むだけで開き、ほかのプロセスには読むことだけを許す（PDF の表示のアプリが開いたままのときと同じ形）
				note = QaLockFile(arg, FileMode.Open, FileAccess.Read, FileShare.Read);
				return true;
			case "unlock":
				if (_qaLock == null) { throw new ScenarioException("lock・lock-read でつかんだファイルがありません。"); }
				_qaLock.Dispose();
				_qaLock = null;
				note = "放した: " + _qaLockPath;
				return true;
			case "attr":
				// attr <パス> <ro|rw>   読み取り専用の印を付ける・外す
				if (b != "ro" && b != "rw") { throw new ScenarioException("attr は「<パス> <ro|rw>」の形で書いてください。"); }
				File.SetAttributes(Path.GetFullPath(a), b == "ro" ? FileAttributes.ReadOnly : FileAttributes.Normal);
				return true;
			case "put":
				// put <パス> <文字>   ファイルを作る（UTF-8・BOM なし）
				Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(a)));
				File.WriteAllText(Path.GetFullPath(a), QaUnescape(b), new UTF8Encoding(false));
				return true;
			case "copy":
				// copy <元> <先>   ファイルを写す（先にあれば置き換える）
				Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(b)));
				File.Copy(Path.GetFullPath(a), Path.GetFullPath(b), true);
				return true;
			case "file-info":
				// file-info <パス>   大きさと、中身の SHA-256 の頭 12 桁。無ければ「無い」
				note = QaFileInfo(arg);
				return true;
			case "deny":
				// deny <フォルダー>   自分に、そのフォルダーへの書き込みを禁じる（allow で戻す）
				QaIcacls(Path.GetFullPath(arg), "/deny \"" + Environment.UserName + ":(OI)(CI)(WD,AD)\"");
				return true;
			case "allow":
				QaIcacls(Path.GetFullPath(arg), "/remove:d \"" + Environment.UserName + "\"");
				return true;

			// ---- 印刷 ----
			case "printdialog-show":
				{
					// printdialog-show   出ている印刷の画面の、プリンターの一覧と、選ばれているもの（* の付いたもの）を表示する
					IntPtr dialog = QaWaitPrintDialog();
					note = "題「" + CaptionOf(dialog) + "」 " + QaPrinterList(dialog);
					return true;
				}
			case "printdialog-select":
				{
					// printdialog-select <プリンターの名前>   印刷の画面の一覧で、そのプリンターを選ぶ。Windows の既定のプリンターは変えない
					IntPtr dialog = QaWaitPrintDialog();
					QaSelectPrinter(dialog, arg);
					Thread.Sleep(500);
					note = QaPrinterList(dialog);
					return true;
				}
			case "printdialog":
				{
					// printdialog cancel   印刷の画面を取り消す（「印刷」は押さない。下の print-pdf の説明）
					if (arg != "cancel") { throw new ScenarioException("printdialog は cancel だけです。仮想のプリンターへの印刷は print-pdf で行います。"); }
					IntPtr dialog = QaWaitPrintDialog();
					PostMessage(dialog, QaWmCommand, (IntPtr)QaIdCancel, IntPtr.Zero);
					QaWaitClosed(dialog, "印刷の画面");
					note = "取り消した";
					return true;
				}
			case "print-pdf": note = QaPrintPdf(a, b); return true;

			// ---- ドラッグ・クリップボード ----
			case "drop-info": note = QaDropInfo(arg); return true;
			case "clip-mark":
				// clip-mark   クリップボードの更新の番号を覚える（中身は読まない）
				_qaClipMark = QaGetClipboardSequenceNumber();
				_qaClipMarked = true;
				note = "番号 " + _qaClipMark;
				return true;
			case "expect-clip-unchanged":
				// expect-clip-unchanged   clip-mark の後に、クリップボードが書き換わっていない（利用者がコピーしても変わるので、chk を付けて使う）
				if (_qaClipMarked == false) { throw new ScenarioException("先に clip-mark を書いてください。"); }
				Expect(_qaClipMark.ToString(), QaGetClipboardSequenceNumber().ToString());
				return true;

			// ---- そのほか ----
			case "tick":
				// tick   前の tick からの時間
				note = _qaTick.ElapsedMilliseconds + "ms";
				_qaTick.Restart();
				return true;
			case "probe":
				note = QaProbe(arg);
				return true;
			case "culture":
				note = Thread.CurrentThread.CurrentCulture.Name + " / " + DateTime.Now.ToString();
				return true;
			case "dump-sql":
				// dump-sql <ファイル> <SQL>   SQL の結果を、タブ区切りの UTF-8 で書き出す
				QaDumpSql(a, b);
				return true;

			// ---- 自分のプロセス（ドライバーとアプリ）を途中で止める（担当 X05 が足した） ----
			// 止めると、結果の記録はそこで切れる。止めた時刻と、見ていたファイルの様子を作業フォルダーの X05-kill.txt に書く
			case "kill-after":
				{
					// kill-after <ミリ秒>   その時間の後に止める（次の命令は続けて流れる）
					int ms = int.Parse(arg);
					QaKillWatch("kill-after " + ms, delegate () { Thread.Sleep(ms); return true; }, null);
					return true;
				}
			case "kill-on-change":
				{
					// kill-on-change <パス>   ファイルの大きさか更新の時刻が変わったら、すぐ止める
					string full = Path.GetFullPath(arg);
					string first = QaFileState(full);
					QaKillWatch("kill-on-change " + arg + " 前 " + first, delegate () { return QaFileState(full) != first; }, full);
					note = "見張る: " + first;
					return true;
				}
			case "kill-on-exists":
				{
					// kill-on-exists <パス>   ファイルかフォルダーができたら、すぐ止める
					string full = Path.GetFullPath(arg);
					QaKillWatch("kill-on-exists " + arg, delegate () { return File.Exists(full) || Directory.Exists(full); }, full);
					return true;
				}
			case "kill-on-size":
				{
					// kill-on-size <パス> <バイト>   ファイルの大きさがその値以上になったら、すぐ止める
					string full = Path.GetFullPath(a);
					long size = long.Parse(b);
					QaKillWatch("kill-on-size " + arg, delegate () { try { return File.Exists(full) && new FileInfo(full).Length >= size; } catch (IOException) { return false; } }, full);
					return true;
				}
		}
		return false;
	}

	private static string QaFileState(string full)
	{
		try
		{
			FileInfo fi = new FileInfo(full);
			if (fi.Exists == false) { return "無い"; }
			return fi.Length + " " + fi.LastWriteTimeUtc.Ticks;
		}
		catch (IOException e) { return "読めない " + e.Message; }
	}

	/// <summary>条件が成り立つまで 1 ミリ秒ごとに見て、成り立ったら記録を書いて、このプロセスを止める（TerminateProcess）。</summary>
	private static void QaKillWatch(string what, Func<bool> cond, string watched)
	{
		string log = Path.GetFullPath("X05-kill.txt");
		Thread t = new Thread(delegate ()
		{
			DateTime limit = DateTime.Now.AddMinutes(10);
			while (DateTime.Now < limit)
			{
				if (cond())
				{
					string state = watched == null ? "" : " / 止めたときの " + watched + ": " + QaFileState(watched);
					File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss.fff") + " " + what + state + "\n", new UTF8Encoding(false));
					System.Diagnostics.Process.GetCurrentProcess().Kill();
				}
				Thread.Sleep(1);
			}
			File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss.fff") + " " + what + " 10 分たっても条件にならず、止めなかった\n", new UTF8Encoding(false));
		});
		t.IsBackground = true;
		t.Priority = ThreadPriority.Highest;
		t.Start();
	}

	private static string QaWindowText(IntPtr hWnd)
	{
		if (hWnd == IntPtr.Zero) { return ""; }
		StringBuilder sb = new StringBuilder(2000);
		QaSendText(hWnd, QaWmGetText, (IntPtr)sb.Capacity, sb);
		return sb.ToString();
	}

	/// <summary>画面の中の、見えている子の文字を並べる（アドレスの欄に、開いているフォルダーが出る）。</summary>
	private static string QaDialogDump(IntPtr dialog)
	{
		StringBuilder sb = new StringBuilder();
		EnumChildWindows(dialog, delegate (IntPtr h, IntPtr l)
		{
			if (IsWindowVisible(h))
			{
				string t = QaWindowText(h).Replace("\r", " ").Replace("\n", " ");
				if (t.Length > 0) { sb.Append("[" + ClassOf(h) + " " + t + "]"); }
			}
			return true;
		}, IntPtr.Zero);
		return sb.ToString();
	}

	/// <summary>このプロセスの、見えている OS 標準のダイアログ（#32770）を全部。</summary>
	private static List<IntPtr> QaOwnDialogs()
	{
		List<IntPtr> list = new List<IntPtr>();
		uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
		EnumWindows(delegate (IntPtr h, IntPtr l)
		{
			uint pid;
			GetWindowThreadProcessId(h, out pid);
			if (pid == me && IsWindowVisible(h) && ClassOf(h) == "#32770") { list.Add(h); }
			return true;
		}, IntPtr.Zero);
		return list;
	}

	private static IntPtr QaWaitFileDialog()
	{
		for (int i = 0; i < 150; i++)
		{
			ThrowAsyncError();
			IntPtr d = FindDialog();
			if (d != IntPtr.Zero && QaFileNameEdit(d) != IntPtr.Zero)
			{
				Thread.Sleep(700);
				return d;
			}
			Thread.Sleep(100);
		}
		throw new ScenarioException("保存・開くの画面が出ませんでした。");
	}

	/// <summary>ファイル名の入力欄（コンボ ボックスの中の Edit。アドレスの欄の Edit とは、親の親が ComboBoxEx32 でないことで分ける）。</summary>
	private static IntPtr QaFileNameEdit(IntPtr dialog)
	{
		IntPtr edit = IntPtr.Zero;
		EnumChildWindows(dialog, delegate (IntPtr h, IntPtr l)
		{
			if (edit == IntPtr.Zero && ClassOf(h) == "Edit" && IsWindowVisible(h) && ClassOf(GetParent(h)) == "ComboBox" && ClassOf(GetParent(GetParent(h))) != "ComboBoxEx32") { edit = h; }
			return true;
		}, IntPtr.Zero);
		return edit;
	}

	private static void QaWaitClosed(IntPtr dialog, string what)
	{
		for (int i = 0; i < 100; i++)
		{
			if (IsWindow(dialog) == false || IsWindowVisible(dialog) == false)
			{
				Thread.Sleep(300);
				return;
			}
			Thread.Sleep(100);
		}
		throw new ScenarioException(what + "が閉じませんでした。");
	}

	/// <summary>
	/// 保存・開くの画面にパスを入れて確定し、その画面が出した確認や知らせ（持ち主がその画面のダイアログ）に答える。
	/// Yes・No のときは、確認が出なければ NG。OK（filedialog-try）のときは、知らせが出なくてもよい。
	/// Yes 以外は、答えた後に保存の画面を取り消す。
	/// </summary>
	private static string QaAnswerFileDialog(string path, string answer)
	{
		IntPtr dialog = QaWaitFileDialog();
		IntPtr edit = QaFileNameEdit(dialog);
		string full = Path.GetFullPath(path);
		Directory.CreateDirectory(Path.GetDirectoryName(full));
		SendMessage(edit, QaWmSetText, IntPtr.Zero, full);
		Thread.Sleep(300);
		PostMessage(dialog, QaWmCommand, (IntPtr)QaIdOk, IntPtr.Zero);

		IntPtr confirm = IntPtr.Zero;
		for (int i = 0; i < 80 && confirm == IntPtr.Zero; i++)
		{
			Thread.Sleep(100);
			if (IsWindow(dialog) == false || IsWindowVisible(dialog) == false) { break; }
			confirm = QaOwnDialogs().FirstOrDefault(h => h != dialog && QaGetWindow(h, 4 /* GW_OWNER */) == dialog);
		}
		if (confirm == IntPtr.Zero)
		{
			bool open = IsWindow(dialog) && IsWindowVisible(dialog);
			if (open) { PostMessage(dialog, QaWmCommand, (IntPtr)QaIdCancel, IntPtr.Zero); }
			if (answer == "OK" && open == false) { Thread.Sleep(300); return "知らせは出ずに、保存の画面が閉じた"; }
			throw new ScenarioException(open ? "確認が出ず、保存の画面も閉じません（取り消した）。" : "上書きの確認が出ずに、保存の画面が閉じました（同じ名前のファイルが無かった、など）。");
		}

		Thread.Sleep(500);
		string text = CaptionOf(confirm) + ": " + QaDialogDump(confirm);
		string label = answer == "Yes" ? "はい" : answer == "No" ? "いいえ" : "OK";
		int id = answer == "Yes" ? QaIdYes : answer == "No" ? QaIdNo : QaIdOk;
		IntPtr button = IntPtr.Zero;
		EnumChildWindows(confirm, delegate (IntPtr h, IntPtr l)
		{
			if (button == IntPtr.Zero && ClassOf(h) == "Button" && IsWindowVisible(h) && CaptionOf(h).Contains(label)) { button = h; }
			return true;
		}, IntPtr.Zero);
		if (button != IntPtr.Zero)
		{
			PostMessage(button, QaBmClick, IntPtr.Zero, IntPtr.Zero);
		}
		else
		{
			// タスク ダイアログの形の確認は、TDM_CLICK_BUTTON で押す
			PostMessage(confirm, 0x0400 + 102, (IntPtr)id, IntPtr.Zero);
		}
		Thread.Sleep(700);
		if (IsWindow(confirm) && IsWindowVisible(confirm)) { PostMessage(confirm, QaWmCommand, (IntPtr)id, IntPtr.Zero); Thread.Sleep(700); }
		if (IsWindow(confirm) && IsWindowVisible(confirm)) { PostMessage(confirm, QaWmClose, IntPtr.Zero, IntPtr.Zero); Thread.Sleep(700); text += "（ボタンで閉じず、× で閉じた）"; }

		if (answer != "Yes")
		{
			bool open = IsWindow(dialog) && IsWindowVisible(dialog);
			text += " → 保存の画面は" + (open ? "残った（取り消した）" : "閉じた");
			if (open) { PostMessage(dialog, QaWmCommand, (IntPtr)QaIdCancel, IntPtr.Zero); }
		}
		QaWaitClosed(dialog, "保存の画面");
		return "確認: " + text;
	}

	private static string QaLockFile(string path, FileMode mode, FileAccess access, FileShare share)
	{
		if (_qaLock != null) { throw new ScenarioException("もう " + _qaLockPath + " をつかんでいます。先に unlock を書いてください。"); }
		string full = Path.GetFullPath(path);
		Directory.CreateDirectory(Path.GetDirectoryName(full));
		_qaLock = new FileStream(full, mode, access, share);
		_qaLockPath = full;
		return "つかんだ（" + access + "、ほかに許すのは " + share + "）: " + full;
	}

	private static string QaFileInfo(string path)
	{
		string full = Path.GetFullPath(path);
		if (File.Exists(full) == false) { return "無い"; }
		using (FileStream s = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
		using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
		{
			string hash = BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").Substring(0, 12).ToLowerInvariant();
			return s.Length + " バイト、SHA-256 " + hash + (new FileInfo(full).IsReadOnly ? "、読み取り専用" : "");
		}
	}

	private static void QaIcacls(string path, string arg)
	{
		System.Diagnostics.ProcessStartInfo info = new System.Diagnostics.ProcessStartInfo("icacls.exe", "\"" + path + "\" " + arg) { UseShellExecute = false, CreateNoWindow = true };
		using (System.Diagnostics.Process p = System.Diagnostics.Process.Start(info))
		{
			p.WaitForExit();
			if (p.ExitCode != 0) { throw new ScenarioException("icacls が失敗しました: " + p.ExitCode); }
		}
	}

	/// <summary>probe <キー>   キーを押して、起きたことを表示する。保存の画面は取り消し、メッセージは OK で閉じる。</summary>
	private static string QaProbe(string key)
	{
		QaKeys(key, 1, 300);
		for (int i = 0; i < 25; i++)
		{
			Thread.Sleep(100);
			IntPtr d = FindDialog();
			if (d != IntPtr.Zero)
			{
				Thread.Sleep(700);
				string name = QaWindowText(QaFileNameEdit(d));
				Run("filedialog", "cancel");
				return "保存の画面が出た（名前「" + name + "」）";
			}
			if (Top().GetType().Name == "SMsgBox")
			{
				string text = "知らせ「" + MsgBoxText(Top()) + "」";
				Run("msgbox", "OK");
				return text;
			}
		}
		return "保存の画面は出ない。" + QaToolTip() + " フォーカス: " + QaFocus() + " 画面: " + Top().GetType().Name;
	}

	private static void QaDumpSql(string file, string sql)
	{
		object db = null;
		foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
		{
			Type t = asm.GetType("App.AppGlobal");
			if (t != null) { db = t.GetProperty("DB", BindingFlags.Public | BindingFlags.Static).GetValue(null, null); break; }
		}
		if (db == null) { throw new ScenarioException("App.AppGlobal.DB が見つかりません。"); }
		System.Data.DataTable dt = (System.Data.DataTable)db.GetType().GetMethod("FillQuery", new Type[] { typeof(string) }).Invoke(db, new object[] { sql });
		StringBuilder sb = new StringBuilder(string.Join("\t", dt.Columns.Cast<System.Data.DataColumn>().Select(c => c.ColumnName).ToArray()) + "\n");
		foreach (System.Data.DataRow r in dt.Rows)
		{
			sb.Append(string.Join("\t", r.ItemArray.Select(v => v is DateTime ? ((DateTime)v).ToString("yyyy/MM/dd") : Convert.ToString(v)).ToArray())).Append("\n");
		}
		Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file)));
		File.WriteAllText(Path.GetFullPath(file), sb.ToString(), new UTF8Encoding(false));
	}

	// ---- 印刷の画面（PrintDlgEx。プリンターの一覧は、中の「全般」のページの SysListView32） ----

	[StructLayout(LayoutKind.Sequential)]
	private struct QaLvItem { public uint mask; public int iItem, iSubItem; public uint state, stateMask; public IntPtr pszText; public int cchTextMax, iImage; public IntPtr lParam; public int iIndent, iGroupId; public uint cColumns; public IntPtr puColumns, piColFmt; public int iGroup; }

	private const int QaLvmGetItemCount = 0x1004, QaLvmSetItemState = 0x102B, QaLvmGetItemState = 0x102C, QaLvmGetItemTextW = 0x1073, QaLvmEnsureVisible = 0x1013;

	private static IntPtr QaPrinterListView(IntPtr dialog)
	{
		IntPtr list = IntPtr.Zero;
		EnumChildWindows(dialog, delegate (IntPtr h, IntPtr l)
		{
			if (list == IntPtr.Zero && ClassOf(h) == "SysListView32" && IsWindowVisible(h)) { list = h; }
			return true;
		}, IntPtr.Zero);
		return list;
	}

	private static IntPtr QaWaitPrintDialog()
	{
		for (int i = 0; i < 150; i++)
		{
			ThrowAsyncError();
			foreach (IntPtr d in QaOwnDialogs())
			{
				if (QaPrinterListView(d) != IntPtr.Zero)
				{
					Thread.Sleep(700);
					return d;
				}
			}
			Thread.Sleep(100);
		}
		throw new ScenarioException("印刷の画面（プリンターの一覧のある画面）が出ませんでした。");
	}

	/// <summary>一覧の項目の文字。ドライバーとアプリは同じプロセスなので、構造体をそのまま渡せる。</summary>
	private static string QaListItemText(IntPtr list, int index)
	{
		IntPtr buffer = Marshal.AllocHGlobal(1024);
		IntPtr item = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(QaLvItem)));
		try
		{
			QaLvItem lv = new QaLvItem { iSubItem = 0, pszText = buffer, cchTextMax = 511 };
			Marshal.StructureToPtr(lv, item, false);
			QaSendPtr(list, QaLvmGetItemTextW, (IntPtr)index, item);
			return Marshal.PtrToStringUni(buffer);
		}
		finally
		{
			Marshal.FreeHGlobal(item);
			Marshal.FreeHGlobal(buffer);
		}
	}

	private static string QaPrinterList(IntPtr dialog)
	{
		IntPtr list = QaPrinterListView(dialog);
		int count = (int)QaSendPtr(list, QaLvmGetItemCount, IntPtr.Zero, IntPtr.Zero);
		StringBuilder sb = new StringBuilder("プリンター " + count + " 件 ");
		for (int i = 0; i < count; i++)
		{
			bool selected = ((int)QaSendPtr(list, QaLvmGetItemState, (IntPtr)i, (IntPtr)2 /* LVIS_SELECTED */) & 2) != 0;
			sb.Append("[" + (selected ? "*" : "") + QaListItemText(list, i) + "]");
		}
		return sb.ToString();
	}

	private static void QaSelectPrinter(IntPtr dialog, string name)
	{
		IntPtr list = QaPrinterListView(dialog);
		int count = (int)QaSendPtr(list, QaLvmGetItemCount, IntPtr.Zero, IntPtr.Zero);
		for (int i = 0; i < count; i++)
		{
			if (QaListItemText(list, i) != name) { continue; }
			IntPtr item = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(QaLvItem)));
			try
			{
				// 選択と、キーボードの位置（LVIS_FOCUSED | LVIS_SELECTED）
				QaLvItem lv = new QaLvItem { state = 3, stateMask = 3 };
				Marshal.StructureToPtr(lv, item, false);
				QaSendPtr(list, QaLvmSetItemState, (IntPtr)i, item);
				QaSendPtr(list, QaLvmEnsureVisible, (IntPtr)i, IntPtr.Zero);
			}
			finally
			{
				Marshal.FreeHGlobal(item);
			}
			return;
		}
		throw new ScenarioException("印刷の画面の一覧に、プリンター「" + name + "」がありません。");
	}

	/// <summary>
	/// print-pdf <道筋> <保存先>   印刷のボタンと同じ処理（RepPrinter.Run）で、仮想のプリンター「Microsoft Print to PDF」へ出し、PDF をファイルに受ける。
	/// 印刷の画面（PrintDialog）は通らない。保存先はジョブに直接渡す（PrinterSettings.PrintToFile）ので、PDF の保存先を聞く画面は出ない。
	/// Windows の既定のプリンターとプリンターの設定は変えない。紙は出ない。
	/// </summary>
	/// <remarks>
	/// 印刷の画面で「Microsoft Print to PDF」を選んで「印刷」を押すと、PDF の保存先を聞く画面が出る。32 ビットのアプリでは、
	/// その画面を、利用者と共用の印刷の仲立ちのプロセス（splwow64.exe）が出すことがあり、裏のデスクトップに出るとは限らないので、使わない。
	/// </remarks>
	private static string QaPrintPdf(string path, string file)
	{
		const string printer = "Microsoft Print to PDF";
		object info = ResolvePath(path);
		if (System.Drawing.Printing.PrinterSettings.InstalledPrinters.Cast<string>().Contains(printer) == false)
		{
			throw new ScenarioException(printer + " がありません。");
		}
		string full = Path.GetFullPath(file);
		if (File.Exists(full)) { throw new ScenarioException("保存先にもうファイルがあります: " + full); }
		Directory.CreateDirectory(Path.GetDirectoryName(full));
		int total = 0;
		object ok = null;
		Ui(Current(), delegate ()
		{
			object pages = info.GetType().GetProperty("Pages").GetValue(info, null);
			total = (int)info.GetType().GetProperty("MaxPage").GetValue(info, null);
			string job = Convert.ToString(info.GetType().GetProperty("DocumentName").GetValue(info, null));
			MethodInfo run = info.GetType().Assembly.GetType("ComponentPrint.RepPrinter").GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic);
			using (System.Drawing.Printing.PrintDocument doc = new System.Drawing.Printing.PrintDocument())
			{
				doc.DocumentName = string.IsNullOrEmpty(job) ? "document" : job;
				doc.PrinterSettings.PrinterName = printer;
				doc.PrinterSettings.PrintToFile = true;
				doc.PrinterSettings.PrintFileName = full;
				doc.PrintController = new System.Drawing.Printing.StandardPrintController();
				ok = run.Invoke(null, new object[] { doc, pages, 1, total, "印刷できませんでした。" });
			}
		});
		// 印刷の仕組みが書き終えるのを待つ（大きさが 2 回続けて同じで、ほかに開いている者がいない）
		long last = -1;
		for (int i = 0; i < 240; i++)
		{
			Thread.Sleep(500);
			if (File.Exists(full) == false) { continue; }
			long size = new FileInfo(full).Length;
			if (size > 0 && size == last)
			{
				try
				{
					using (new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.None)) { }
					return "ページ数: " + total + "、Run の戻り値: " + ok + "、PDF " + size + " バイト";
				}
				catch (IOException)
				{
				}
			}
			last = size;
		}
		throw new ScenarioException("2 分待っても、PDF ができませんでした: " + full);
	}

	// ---- ドラッグ ----

	/// <summary>
	/// drop-info <欄>   欄と、その親をたどって、落とされたものを受け付ける作りかを表示する。
	/// AllowDrop（Windows フォームの受け口）、OLE のドロップの受け口（ウィンドウの印 OleDropTargetInterface）、ファイルを受ける印（WS_EX_ACCEPTFILES）。
	/// </summary>
	private static string QaDropInfo(string name)
	{
		Control ctl = ControlOf(name);
		StringBuilder sb = new StringBuilder();
		Ui(Current(), delegate ()
		{
			List<string> chain = new List<string>();
			for (Type t = ctl.GetType(); t != null && t != typeof(object); t = t.BaseType) { chain.Add(t.Name); }
			sb.Append("型 " + string.Join(" < ", chain.ToArray()) + " / ");
			for (Control c = ctl; c != null; c = c.Parent)
			{
				bool ole = c.IsHandleCreated && QaGetProp(c.Handle, "OleDropTargetInterface") != IntPtr.Zero;
				bool files = c.IsHandleCreated && (QaGetWindowLong(c.Handle, -20 /* GWL_EXSTYLE */) & 0x10 /* WS_EX_ACCEPTFILES */) != 0;
				sb.Append("[" + (c.Name.Length > 0 ? c.Name : c.GetType().Name) + " AllowDrop=" + c.AllowDrop + " OLE=" + ole + " ファイル=" + files + "]");
			}
		});
		return sb.ToString();
	}
}
