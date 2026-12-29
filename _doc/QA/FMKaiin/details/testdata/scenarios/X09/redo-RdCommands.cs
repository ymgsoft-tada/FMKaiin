// RD（2026-12-29 の回のやり直し）で足した命令。QaCommands.cs の QaRunFiles の最後の return false; を return QaRunRd(cmd, arg, out note); に替えて組み込む。
//   filedialog-chain <パス> <答え>[,<答え>...]
//     保存の画面にパスを入れて確定し、続けて出る確認・知らせ（持ち主が保存の画面のダイアログ）に、書いた順に答える（Yes・No・OK・Cancel）。
//     知らせの本文は UI オートメーションで読む（Windows 11 の確認は、本文が子の窓の文字に無いため）。答えを使い切っても保存の画面が残っていれば、取り消す。
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Automation;

internal static partial class UiDriver
{
	private static bool QaRunRd(string cmd, string arg, out string note)
	{
		note = null;
		if (cmd != "filedialog-chain") { return false; }
		int sp = arg.LastIndexOf(' ');
		if (sp <= 0) { throw new ScenarioException("filedialog-chain は「<パス> <答え>[,<答え>...]」の形で書いてください。"); }
		string path = arg.Substring(0, sp).Trim();
		string[] answers = arg.Substring(sp + 1).Split(',');

		IntPtr dialog = QaWaitFileDialog();
		IntPtr edit = QaFileNameEdit(dialog);
		string full = Path.GetFullPath(path);
		SendMessage(edit, QaWmSetText, IntPtr.Zero, full);
		Thread.Sleep(300);
		PostMessage(dialog, QaWmCommand, (IntPtr)QaIdOk, IntPtr.Zero);

		StringBuilder sb = new StringBuilder();
		foreach (string answer in answers)
		{
			IntPtr confirm = IntPtr.Zero;
			for (int i = 0; i < 60 && confirm == IntPtr.Zero; i++)
			{
				Thread.Sleep(100);
				if (IsWindow(dialog) == false || IsWindowVisible(dialog) == false) { break; }
				confirm = QaOwnDialogs().FirstOrDefault(h => h != dialog && QaGetWindow(h, 4 /* GW_OWNER */) == dialog);
			}
			if (confirm == IntPtr.Zero)
			{
				bool open = IsWindow(dialog) && IsWindowVisible(dialog);
				sb.Append(open ? "（知らせは出ず、保存の画面が残った）" : "（保存の画面が閉じた）");
				break;
			}
			Thread.Sleep(500);
			sb.Append("「" + CaptionOf(confirm) + ": " + RdUiaText(confirm) + "」→ " + answer + " ");
			string label = answer == "Yes" ? "はい" : answer == "No" ? "いいえ" : answer == "Cancel" ? "キャンセル" : "OK";
			int id = answer == "Yes" ? QaIdYes : answer == "No" ? QaIdNo : answer == "Cancel" ? QaIdCancel : QaIdOk;
			IntPtr button = IntPtr.Zero;
			EnumChildWindows(confirm, delegate (IntPtr h, IntPtr l)
			{
				if (button == IntPtr.Zero && ClassOf(h) == "Button" && IsWindowVisible(h) && CaptionOf(h).Contains(label)) { button = h; }
				return true;
			}, IntPtr.Zero);
			if (button != IntPtr.Zero) { PostMessage(button, QaBmClick, IntPtr.Zero, IntPtr.Zero); }
			else { PostMessage(confirm, 0x0400 + 102, (IntPtr)id, IntPtr.Zero); }
			Thread.Sleep(700);
			if (IsWindow(confirm) && IsWindowVisible(confirm)) { PostMessage(confirm, QaWmCommand, (IntPtr)id, IntPtr.Zero); Thread.Sleep(700); }
			if (IsWindow(confirm) && IsWindowVisible(confirm)) { PostMessage(confirm, QaWmClose, IntPtr.Zero, IntPtr.Zero); Thread.Sleep(700); sb.Append("（× で閉じた）"); }
		}
		if (IsWindow(dialog) && IsWindowVisible(dialog))
		{
			Thread.Sleep(500);
			if (IsWindow(dialog) && IsWindowVisible(dialog))
			{
				PostMessage(dialog, QaWmCommand, (IntPtr)QaIdCancel, IntPtr.Zero);
				sb.Append(" → 保存の画面は残ったので取り消した");
			}
		}
		else { sb.Append(" → 保存の画面は閉じた"); }
		QaWaitClosed(dialog, "保存の画面");
		note = sb.ToString().Trim();
		return true;
	}

	/// <summary>ダイアログの中の文字（UI オートメーションの名前）を並べる。ボタンの名前も入る。</summary>
	private static string RdUiaText(IntPtr h)
	{
		try
		{
			AutomationElement root = AutomationElement.FromHandle(h);
			List<string> names = new List<string>();
			foreach (AutomationElement e in root.FindAll(TreeScope.Descendants, Condition.TrueCondition))
			{
				string n = e.Current.Name;
				if (string.IsNullOrEmpty(n) == false && names.Contains(n) == false) { names.Add(n.Replace("\r", " ").Replace("\n", " ")); }
			}
			return string.Join(" / ", names);
		}
		catch (Exception ex)
		{
			return "（読めない: " + ex.GetType().Name + "）";
		}
	}
}
