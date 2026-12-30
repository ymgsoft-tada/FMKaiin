// X07（でたらめな入力）で足した、monkey の keys モード。組み込みは add-qa-commands.js（monkey の命令そのものは、もとのドライバーにある）。
//   monkey <種> <手数> keys   実際のキーの道（vkey と同じ）で、数字・英字・記号・Ctrl の組み合わせ・F キーなどを打つ。
//                             ときどき、文字列の入力・選択・画面のキー・Esc・閉じるもはさむ
//   どのモードでも、err.log が増えた手を monkey の記録に書く（どの手で書かれたかを、後から探せるように）
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal static partial class UiDriver
{
	/// <summary>
	/// keys モードで送るキー。Alt・Shift+F10・アプリケーション キーは使わない（メニューの「貼り付け」や、押してはいけないボタンの選択に
	/// つながるため）。クリップボードに触る組み合わせは、QaKeys が断るので入れない。
	/// </summary>
	private static readonly string[] MonkeyVKeys =
	{
		"D0", "D1", "D2", "D3", "D4", "D5", "D6", "D7", "D8", "D9", "NumPad0", "NumPad5", "NumPad9", "Decimal", "Subtract", "Add", "Multiply", "Divide",
		"A", "B", "E", "K", "M", "Q", "S", "Z", "Shift+A", "Shift+Z",
		"OemMinus", "Oemplus", "Oemcomma", "OemPeriod", "Oem1", "Oem2", "Oem3", "Oem4", "Oem5", "Oem6", "Oem7", "Oem102",
		"Shift+D1", "Shift+D2", "Shift+D3", "Shift+D5", "Shift+D7", "Shift+OemMinus", "Shift+Oem2", "Shift+Oem102",
		"Space", "Back", "Delete", "Home", "End", "Left", "Right", "Up", "Down", "PageUp", "PageDown",
		"Tab", "Tab", "Shift+Tab", "Enter", "Enter", "Escape",
		"F1", "F2", "F3", "F4", "F5", "F6", "F7", "F8", "F9", "F10", "F11", "F12",
		"Ctrl+A", "Ctrl+Z", "Ctrl+Y", "Ctrl+Home", "Ctrl+End", "Ctrl+Left", "Ctrl+Back", "Ctrl+Delete", "Ctrl+Tab", "Ctrl+Enter",
		"Ctrl+Shift+D6", "Ctrl+Shift+D2", "Ctrl+Shift+OemMinus", "Ctrl+D", "Ctrl+F", "Ctrl+S", "Ctrl+P", "Ctrl+F4",
	};

	/// <summary>monkey を始めた時の err.log の大きさ（QaMonkeyErrLog が、増えた手を見つけるのに使う）。</summary>
	private static long _qaMonkeyErrSize;

	/// <summary>monkey の始めに呼ぶ。いまの err.log の大きさを覚える。</summary>
	private static void QaMonkeyErrLogStart()
	{
		_qaMonkeyErrSize = QaMonkeyErrLogSize();
	}

	private static long QaMonkeyErrLogSize()
	{
		string path = Path.Combine(Directory.GetCurrentDirectory(), "err.log");
		return File.Exists(path) ? new FileInfo(path).Length : 0;
	}

	/// <summary>1 手ごとに呼ぶ。この手で err.log が増えていたら、記録の行に足す文を返す（増えていなければ空）。</summary>
	private static string QaMonkeyErrLog(int step, string action)
	{
		long now = QaMonkeyErrLogSize();
		if (now <= _qaMonkeyErrSize)
		{
			return "";
		}
		Form top = Top();
		string note = "\t[err.log が " + (now - _qaMonkeyErrSize) + " バイト増えた。画面: " + (top != null ? top.GetType().Name : "なし") + "]";
		Write("  monkey " + step + " 手目で err.log が増えた: " + action);
		_qaMonkeyErrSize = now;
		return note;
	}

	/// <summary>keys モードの 1 手。dice は 0〜99 の乱数、keys は、いまの画面で使える画面のキー。</summary>
	private static string QaMonkeyKeysStep(Random rnd, Form top, int dice, List<Keys> keys, string type)
	{
		if (dice < 60)
		{
			return MonkeyVKey(rnd, top);
		}
		if (dice < 72)
		{
			return MonkeyType(rnd, top) ?? MonkeyVKey(rnd, top);
		}
		if (dice < 80)
		{
			return MonkeyChoose(rnd, top) ?? MonkeyVKey(rnd, top);
		}
		if (dice < 88)
		{
			return MonkeyRandomKey(rnd, top, keys);
		}
		if (dice < 94)
		{
			try
			{
				QaKeys("Escape", 1, 200);
			}
			catch (ScenarioException ex)
			{
				return "キー入力: Escape(送れない: " + ex.Message + ")（" + type + "）";
			}
			return "キー入力: Escape（" + type + "）";
		}
		return MonkeyClose(top);
	}

	/// <summary>手前の画面で、フォーカスのあるいちばん奥のコントロール。</summary>
	private static Control MonkeyFocused(Form form)
	{
		Control c = null;
		Ui(form, delegate ()
		{
			c = form.ActiveControl;
			while (c is ContainerControl && ((ContainerControl)c).ActiveControl != null && ((ContainerControl)c).ActiveControl != c)
			{
				c = ((ContainerControl)c).ActiveControl;
			}
		});
		return c;
	}

	/// <summary>実際のキーの道で、でたらめなキーを 1〜4 個送る。印刷のボタンや印刷プレビューの上では、Enter・Space を送らない。</summary>
	private static string MonkeyVKey(Random rnd, Form form)
	{
		int n = 1 + rnd.Next(4);
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < n; i++)
		{
			string k = MonkeyVKeys[rnd.Next(MonkeyVKeys.Length)];
			Form top = Top();
			if (top == null || top.GetType().Name == "SMsgBox" || top.GetType().Name == "FormMain2" || FindDialog() != IntPtr.Zero)
			{
				break;
			}
			if (k == "Enter" || k == "Space" || k == "Ctrl+Enter")
			{
				Control f = MonkeyFocused(top);
				string fname = f != null ? f.Name : "";
				if (top.GetType().Name == "FormReportPreview2" || fname.IndexOf("Print", StringComparison.OrdinalIgnoreCase) >= 0)
				{
					sb.Append(k).Append("(送らない) ");
					continue;
				}
			}
			try
			{
				QaKeys(k, 1, 120);
				sb.Append(k).Append(' ');
			}
			catch (ScenarioException ex)
			{
				sb.Append(k).Append("(送れない: ").Append(ex.Message).Append(") ");
				break;
			}
		}
		return "キー入力: " + sb.ToString().Trim() + "（" + form.GetType().Name + "）";
	}
}
